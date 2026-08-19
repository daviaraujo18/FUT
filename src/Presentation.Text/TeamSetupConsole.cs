using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.9 (RF-14, RF-15) — tela de Team Setup do clube do usuário:
/// captura, via <see cref="IUserInputStub"/> (produção:
/// <see cref="ConsoleUserInput"/>), a escalação (titulares/reservas/capitão/
/// cobradores, a partir do próprio <see cref="ClubeParticipante.Elenco"/>) e
/// os 8 componentes de <see cref="TeamIdentity"/> (visão tática, pressão,
/// linha defensiva, amplitude, ritmo, construção, transição, funções
/// individuais).
/// </summary>
/// <remarks>
/// <b>Nenhuma lógica de validação reimplementada (CA1):</b> a estrutura da
/// escalação é validada por <see cref="Escalacao.Criar"/> (Sprint 3) e a
/// compatibilidade posicional contra a <see cref="Formacao"/> do clube por
/// <see cref="IEscalacaoValidator.ValidarEscalacao"/> (Sprint 3) — esta tela
/// apenas coleta os índices do usuário e delega. Qualquer <c>Failure</c> de
/// qualquer uma das duas etapas é exibido ao usuário e a captura da
/// escalação inteira é reiniciada — nunca uma exceção não tratada. A
/// <see cref="TeamIdentity"/> é construída via <see cref="TeamIdentity.Criar"/>
/// (Sprint 3), que já normaliza (clamp 0-100) qualquer valor informado, logo
/// não tem caminho de falha a tratar aqui.
/// </remarks>
/// <remarks>
/// <b>Persistência (CA3):</b> ao final, os mesmos setters já usados por
/// <see cref="FutSimulator.App.SeasonLoopOrquestrador.ExecutarTeamSetup"/>
/// (Sprint 8) são reaproveitados — <see cref="ClubeParticipante.Escalacao"/>
/// e <see cref="ClubeParticipante.TeamIdentity"/> — nenhum caminho de
/// persistência novo é criado.
/// </remarks>
public static class TeamSetupConsole
{
    /// <summary>
    /// Executa o fluxo completo de Team Setup interativo para
    /// <paramref name="clube"/>, persistindo a escalação/TeamIdentity
    /// resultantes diretamente no próprio <see cref="ClubeParticipante"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro é nulo.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Quando o elenco do clube está vazio — não há o que escalar.
    /// </exception>
    public static void Executar(
        ClubeParticipante clube,
        IEscalacaoValidator escalacaoValidator,
        IUserInputStub userInput,
        TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(clube);
        ArgumentNullException.ThrowIfNull(escalacaoValidator);
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        if (clube.Elenco.Count == 0)
        {
            throw new InvalidOperationException(
                $"O clube '{clube.Clube.Nome}' não possui elenco preenchido — Team Setup não pode ser executado.");
        }

        saida.WriteLine($"=== Team Setup: {clube.Clube.Nome} ({clube.Formacao.Nome}) ===");

        var escalacao = CapturarEscalacaoValida(clube, escalacaoValidator, userInput, saida);
        var teamIdentity = CapturarTeamIdentity(userInput, saida);

        // CA3: mesmos setters reaproveitados de SeasonLoopOrquestrador.ExecutarTeamSetup.
        clube.Escalacao = escalacao;
        clube.TeamIdentity = teamIdentity;

        saida.WriteLine("Escalacao e identidade tatica salvas com sucesso.");
    }

    private static Escalacao CapturarEscalacaoValida(
        ClubeParticipante clube,
        IEscalacaoValidator escalacaoValidator,
        IUserInputStub userInput,
        TextWriter saida)
    {
        var elenco = clube.Elenco;

        while (true)
        {
            ExibirElenco(elenco, saida);

            var titulares = CapturarJogadores(elenco, 11, "titular", userInput, saida);
            var reservas = CapturarJogadores(elenco, 9, "reserva", userInput, saida);
            var combinados = titulares.Concat(reservas).ToArray();

            saida.WriteLine("Escolha o capitao (indice dentro dos titulares, 0-10):");
            var capitaoIdx = userInput.EscolherIndice(0, 11);
            var capitao = titulares[capitaoIdx];

            var cobradorPenalti = CapturarCobradorOpcional("cobrador de penaltis", combinados, userInput, saida);
            var cobradorFaltas = CapturarCobradorOpcional("cobrador de faltas", combinados, userInput, saida);
            var cobradorEscanteios = CapturarCobradorOpcional("cobrador de escanteios", combinados, userInput, saida);

            var criarResult = Escalacao.Criar(
                titulares, reservas, capitao, cobradorPenalti, cobradorFaltas, cobradorEscanteios);

            if (criarResult.IsFailure)
            {
                saida.WriteLine($"Escalacao invalida ({criarResult.Error.Code}): {criarResult.Error.Message} Tente novamente.");
                continue;
            }

            var validarResult = escalacaoValidator.ValidarEscalacao(criarResult.Value, clube.Formacao, elenco);
            if (validarResult.IsFailure)
            {
                saida.WriteLine($"Escalacao invalida ({validarResult.Error.Code}): {validarResult.Error.Message} Tente novamente.");
                continue;
            }

            return criarResult.Value;
        }
    }

    private static void ExibirElenco(IReadOnlyList<Jogador> elenco, TextWriter saida)
    {
        saida.WriteLine("--- Elenco ---");
        for (int i = 0; i < elenco.Count; i++)
        {
            saida.WriteLine($"[{i}] {elenco[i].Nome} ({elenco[i].PosicaoPrincipal})");
        }
    }

    private static JogadorId[] CapturarJogadores(
        IReadOnlyList<Jogador> elenco,
        int quantidade,
        string rotulo,
        IUserInputStub userInput,
        TextWriter saida)
    {
        var ids = new JogadorId[quantidade];
        for (int i = 0; i < quantidade; i++)
        {
            saida.WriteLine($"Escolha o {rotulo} {i + 1}/{quantidade} (indice do elenco):");
            var idx = userInput.EscolherIndice(0, elenco.Count);
            ids[i] = elenco[idx].Id;
        }

        return ids;
    }

    private static JogadorId? CapturarCobradorOpcional(
        string rotulo,
        JogadorId[] combinados,
        IUserInputStub userInput,
        TextWriter saida)
    {
        saida.WriteLine($"Escolha o {rotulo} (0 = nenhum, 1-{combinados.Length} = indice na escalacao):");
        var idx = userInput.EscolherIndice(0, combinados.Length + 1);
        return idx == 0 ? null : combinados[idx - 1];
    }

    private static TeamIdentity CapturarTeamIdentity(IUserInputStub userInput, TextWriter saida)
    {
        saida.WriteLine("--- Identidade Tatica (TeamIdentity) ---");

        var visaoTatica = CapturarEnum<VisaoTatica>("Visao tatica", userInput, saida);
        var pressao = CapturarValorPercentual("Pressao", userInput, saida);
        var linhaDefensiva = CapturarValorPercentual("Linha defensiva", userInput, saida);
        var amplitude = CapturarValorPercentual("Amplitude", userInput, saida);
        var ritmo = CapturarValorPercentual("Ritmo", userInput, saida);
        var construcao = CapturarEnum<Construcao>("Construcao", userInput, saida);
        var transicao = CapturarEnum<Transicao>("Transicao", userInput, saida);
        var funcoesIndividuais = CapturarFuncoesIndividuaisOpcional(userInput, saida);

        return TeamIdentity.Criar(
            visaoTatica,
            pressao,
            linhaDefensiva,
            amplitude,
            ritmo,
            construcao,
            transicao,
            funcoesIndividuais);
    }

    /// <summary>
    /// Lista os valores nomeados de <typeparamref name="TEnum"/> com índice e
    /// captura a escolha do usuário — mesmo padrão reaproveitado por
    /// <see cref="ComandoDePartidaConsole.CapturarAjusteTatico"/> (Bug 3,
    /// <c>bug_report_iteration_10_bug_finder_v1.md</c>) para os componentes
    /// enumerados de <c>TeamIdentity</c> (<c>VisaoTatica</c>/<c>Construcao</c>/
    /// <c>Transicao</c>), em vez de pedir um índice numérico cru sem nenhuma
    /// pista dos valores válidos.
    /// </summary>
    internal static TEnum CapturarEnum<TEnum>(string rotulo, IUserInputStub userInput, TextWriter saida)
        where TEnum : struct, Enum
    {
        var valores = Enum.GetValues<TEnum>();
        saida.WriteLine($"{rotulo}:");
        for (int i = 0; i < valores.Length; i++)
        {
            saida.WriteLine($"[{i}] {valores[i]}");
        }

        var idx = userInput.EscolherIndice(0, valores.Length);
        return valores[idx];
    }

    private static int CapturarValorPercentual(string rotulo, IUserInputStub userInput, TextWriter saida)
    {
        saida.WriteLine($"{rotulo} (0-100):");
        return userInput.EscolherIndice(0, 101);
    }

    private static IReadOnlyDictionary<int, FuncaoIndividual>? CapturarFuncoesIndividuaisOpcional(
        IUserInputStub userInput,
        TextWriter saida)
    {
        saida.WriteLine("Customizar funcoes individuais por slot titular? [0] Nao [1] Sim");
        var customizar = userInput.EscolherIndice(0, 2) == 1;
        if (!customizar)
        {
            return null;
        }

        var funcoes = Enum.GetValues<FuncaoIndividual>();
        var dicionario = new Dictionary<int, FuncaoIndividual>();
        for (int slot = 0; slot < 11; slot++)
        {
            saida.WriteLine($"Funcao individual do titular no slot {slot}:");
            for (int i = 0; i < funcoes.Length; i++)
            {
                saida.WriteLine($"[{i}] {funcoes[i]}");
            }

            var idx = userInput.EscolherIndice(0, funcoes.Length);
            dicionario[slot] = funcoes[idx];
        }

        return dicionario;
    }
}
