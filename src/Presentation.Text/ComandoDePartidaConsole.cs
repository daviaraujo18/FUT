using FutSimulator.Draft;
using FutSimulator.Season;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.14 (RF-17 estrutural) — captura, via console, a intenção do
/// usuário de registrar um <see cref="SubstituicaoCommand"/> ou
/// <see cref="AjusteTaticoCommand"/> durante/entre a exibição de uma partida
/// (Tarefa 10.7/10.12).
/// </summary>
/// <remarks>
/// <para>
/// <b>DECISÃO DE ESCOPO (nunca finge efeito real, RN-06):</b> esta tela apenas
/// captura e valida o comando (via <see cref="SubstituicaoCommand.Criar"/>/
/// <see cref="AjusteTaticoCommand.Criar"/>, Tarefa 10.13) — ela nunca recebe
/// nem muta um <see cref="FutSimulator.MatchEngine.MatchResult"/>, nenhuma
/// partida em execução, nem qualquer tipo <c>internal</c> de <c>MatchEngine</c>.
/// Ao final de uma captura bem-sucedida, o comando validado é apenas
/// retornado ao chamador (para log/descarte) junto com a mensagem explícita
/// de que ele só será aplicado quando o wiring tick-a-tick da Sprint 11
/// estiver disponível — nunca uma mensagem que sugira efeito imediato.
/// </para>
/// <para>
/// <b>Nenhuma partida em exibição é exigida (CA3):</b> a captura depende
/// apenas da <see cref="Escalacao"/> vigente do clube do usuário (mesmo
/// contrato de validação de <see cref="SubstituicaoCommand.Criar"/>) — não
/// existe nenhum caminho que dependa de um <c>MatchResult</c> em andamento,
/// logo não há exceção possível por "fora de uma partida em exibição".
/// </para>
/// </remarks>
public static class ComandoDePartidaConsole
{
    /// <summary>
    /// Oferece ao usuário a opção de registrar um comando de partida
    /// (substituição ou ajuste tático) contra a <paramref name="escalacaoAtual"/>
    /// vigente. Retorna <c>null</c> quando o usuário opta por não registrar
    /// nenhum comando desta vez.
    /// </summary>
    public static IMatchCommand? OferecerCapturaDeComando(
        Escalacao escalacaoAtual,
        IUserInputStub userInput,
        TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        saida.WriteLine("=== Comando de partida (preparacao Sprint 11) ===");
        saida.WriteLine("[0] Nao registrar nenhum comando agora");
        saida.WriteLine("[1] Substituicao");
        saida.WriteLine("[2] Ajuste tatico");

        var escolha = userInput.EscolherIndice(0, 3);

        if (escolha == 0)
        {
            return null;
        }

        IMatchCommand comando = escolha == 1
            ? CapturarSubstituicao(escalacaoAtual, userInput, saida)
            : CapturarAjusteTatico(userInput, saida);

        ExibirMensagemDeRegistro(saida);
        return comando;
    }

    private static SubstituicaoCommand CapturarSubstituicao(
        Escalacao escalacaoAtual,
        IUserInputStub userInput,
        TextWriter saida)
    {
        while (true)
        {
            saida.WriteLine("--- Substituicao ---");

            saida.WriteLine("Jogador que sai (indice entre os titulares):");
            ExibirLista(escalacaoAtual.Titulares, saida);
            var idxSai = userInput.EscolherIndice(0, escalacaoAtual.Titulares.Length);
            var jogadorQueSai = escalacaoAtual.Titulares[idxSai];

            saida.WriteLine("Jogador que entra (indice entre os reservas):");
            ExibirLista(escalacaoAtual.Reservas, saida);
            var idxEntra = userInput.EscolherIndice(0, escalacaoAtual.Reservas.Length);
            var jogadorQueEntra = escalacaoAtual.Reservas[idxEntra];

            saida.WriteLine($"Minuto da substituicao ({SubstituicaoCommand.MinutoMinimo}-{SubstituicaoCommand.MinutoMaximo}):");
            var minuto = userInput.EscolherIndice(SubstituicaoCommand.MinutoMinimo, SubstituicaoCommand.MinutoMaximo + 1);

            var resultado = SubstituicaoCommand.Criar(escalacaoAtual, jogadorQueSai, jogadorQueEntra, minuto);
            if (resultado.IsFailure)
            {
                saida.WriteLine($"Comando invalido ({resultado.Error.Code}): {resultado.Error.Message} Tente novamente.");
                continue;
            }

            return resultado.Value;
        }
    }

    private static AjusteTaticoCommand CapturarAjusteTatico(IUserInputStub userInput, TextWriter saida)
    {
        while (true)
        {
            saida.WriteLine("--- Ajuste tatico ---");

            var componentes = Enum.GetValues<ComponenteTatico>();
            saida.WriteLine("Componente a ajustar:");
            for (int i = 0; i < componentes.Length; i++)
            {
                saida.WriteLine($"[{i}] {componentes[i]}");
            }

            var idxComponente = userInput.EscolherIndice(0, componentes.Length);
            var componente = componentes[idxComponente];

            // Bug 3 (bug_finder v1): para os componentes enumerados de
            // TeamIdentity, lista os valores nomeados com indice (mesmo
            // padrao de TeamSetupConsole.CapturarEnum<TEnum>, Tarefa 10.9)
            // em vez de pedir um inteiro cru — o usuario nunca precisa
            // adivinhar o valor subjacente do enum. Componentes numericos
            // continuam usando EscolherIndice(0, 101) cru (0-100, mesmo
            // dominio validado por AjusteTaticoCommand.Criar).
            int novoValor = componente switch
            {
                ComponenteTatico.VisaoTatica =>
                    (int)TeamSetupConsole.CapturarEnum<VisaoTatica>("Novo valor para VisaoTatica", userInput, saida),
                ComponenteTatico.Construcao =>
                    (int)TeamSetupConsole.CapturarEnum<Construcao>("Novo valor para Construcao", userInput, saida),
                ComponenteTatico.Transicao =>
                    (int)TeamSetupConsole.CapturarEnum<Transicao>("Novo valor para Transicao", userInput, saida),
                _ => CapturarValorNumerico(componente, userInput, saida),
            };

            var resultado = AjusteTaticoCommand.Criar(componente, novoValor);
            if (resultado.IsFailure)
            {
                saida.WriteLine($"Comando invalido ({resultado.Error.Code}): {resultado.Error.Message} Tente novamente.");
                continue;
            }

            return resultado.Value;
        }
    }

    private static int CapturarValorNumerico(ComponenteTatico componente, IUserInputStub userInput, TextWriter saida)
    {
        saida.WriteLine($"Novo valor para {componente} (0-100):");
        return userInput.EscolherIndice(0, 101);
    }

    private static void ExibirLista(IReadOnlyList<FutSimulator.Core.JogadorId> jogadores, TextWriter saida)
    {
        for (int i = 0; i < jogadores.Count; i++)
        {
            saida.WriteLine($"[{i}] {jogadores[i]}");
        }
    }

    private static void ExibirMensagemDeRegistro(TextWriter saida)
    {
        saida.WriteLine(
            "Comando registrado - sera aplicado quando o modo assistido em tempo real estiver disponivel (Sprint 11).");
    }
}
