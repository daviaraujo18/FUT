using FutSimulator.App;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.6 (RF-11, RF-01) — tela de seleção de clube e ponto de partida
/// do fluxo de início de temporada (<c>--novo-jogo</c>, Tarefa 10.2): lista
/// os clubes de base do mundo carregado (<see cref="WorldData.Clubes"/>) com
/// índice numerado, captura a escolha via <see cref="IUserInputStub"/>
/// (produção: <see cref="ConsoleUserInput"/>) e encadeia o Draft (Sprint 2,
/// <see cref="IDraftOrchestrator.ExecutarDraft"/>, já com suporte a
/// <c>usuarioClubeId</c>) para o clube escolhido.
/// </summary>
/// <remarks>
/// <b>Nenhuma validação de escolha duplicada (CA1):</b> a validação/retentativa
/// de índice fora do intervalo vive inteiramente em <see cref="IUserInputStub.EscolherIndice"/>
/// (implementação real: <see cref="ConsoleUserInput"/>) — esta tela apenas
/// delega, tanto para a seleção de clube quanto (indiretamente, via
/// <see cref="IDraftOrchestrator.ExecutarDraft"/>) para a escolha de
/// candidatos do Draft.
/// </remarks>
/// <remarks>
/// <b>Ponto de encadeamento (CA2):</b> após o Draft, o encadeamento completo
/// esperado é seleção de clube → Draft → Team Setup do clube do usuário
/// (Tarefa 10.9, ainda não implementada) → laço de rodadas (<c>SeasonLoopConsole</c>,
/// Tarefa 10.3, já existente). <see cref="IniciarFluxoDeTemporada"/> cobre os
/// dois primeiros passos e devolve <see cref="ResultadoInicioDeTemporada"/>
/// com tudo que a Tarefa 10.9 precisará para prosseguir — nenhuma lógica de
/// Team Setup (interativa ou não) é antecipada/reimplementada aqui.
/// </remarks>
public static class SelecaoDeClubeConsole
{
    /// <summary>
    /// Lista os clubes disponíveis com índice numerado e captura a escolha
    /// do usuário. Nenhuma validação de índice é feita aqui além da já
    /// existente em <see cref="IUserInputStub.EscolherIndice"/>.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// Quando <paramref name="clubesDisponiveis"/> está vazio — não há o que
    /// selecionar.
    /// </exception>
    public static Clube SelecionarClube(
        IReadOnlyList<Clube> clubesDisponiveis,
        IUserInputStub userInput,
        TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(clubesDisponiveis);
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        if (clubesDisponiveis.Count == 0)
        {
            throw new ArgumentException(
                "Nenhum clube disponivel para selecao.", nameof(clubesDisponiveis));
        }

        saida.WriteLine("=== Selecao de Clube ===");
        for (int i = 0; i < clubesDisponiveis.Count; i++)
        {
            saida.WriteLine($"[{i}] {clubesDisponiveis[i].Nome}");
        }

        var indice = userInput.EscolherIndice(0, clubesDisponiveis.Count);
        return clubesDisponiveis[indice];
    }

    /// <summary>
    /// Encadeia seleção de clube → Draft (CA2), reaproveitando integralmente
    /// <see cref="SeasonLoopOrquestrador.ExecutarDraft"/> (que apenas
    /// delega para <see cref="IDraftOrchestrator"/>, Sprint 2) — nenhuma
    /// lógica de sorteio/escolha do Draft é reimplementada aqui.
    /// </summary>
    /// <param name="appHost">Host já fiado (<see cref="CompositionRoot.Build"/>).</param>
    /// <param name="seed">
    /// Seed da nova <see cref="Temporada"/> — mesmo critério já usado por
    /// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/> (a mesma
    /// seed que originou <paramref name="appHost"/>.<see cref="AppHost.SeasonRandomEngine"/>).
    /// </param>
    /// <param name="formacaoPadrao">
    /// Formação inicial de todos os clubes participantes (RN — mesma
    /// formação para todos até o Team Setup, Tarefa 10.9, permitir ajuste).
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Propagada quando o Draft falha (mesmo contrato já usado por
    /// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>).
    /// </exception>
    public static ResultadoInicioDeTemporada IniciarFluxoDeTemporada(
        AppHost appHost,
        ulong seed,
        Formacao formacaoPadrao,
        IUserInputStub userInput,
        TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(appHost);
        ArgumentNullException.ThrowIfNull(formacaoPadrao);
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        var clubeEscolhido = SelecionarClube(appHost.WorldData.Clubes, userInput, saida);

        // CA2: os mesmos clubes de base do mundo carregado participam do
        // Draft (mesmo critério já usado por IniciarNovaTemporada) — a
        // Formacao inicial é comum a todos até o Team Setup (Tarefa 10.9).
        var participantes = appHost.WorldData.Clubes
            .Select(clube => new ClubeParticipante(clube, formacaoPadrao))
            .ToList();

        var usuarioParticipante = participantes.Single(p => p.Clube.Id == clubeEscolhido.Id);

        var pool = DraftPool.Criar(participantes, appHost.WorldData.Jogadores);
        var temporada = new Temporada(seed);

        var draftResult = appHost.SeasonLoopOrquestrador.ExecutarDraft(
            participantes,
            temporada,
            pool,
            appHost.SeasonRandomEngine,
            usuarioParticipante.Id,
            userInput);

        if (draftResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao executar o Draft (RF-11): {draftResult.Error.Message}");
        }

        saida.WriteLine($"Clube selecionado: {clubeEscolhido.Nome}. Draft concluido.");

        // Ponto de encadeamento (CA2): a partir daqui, a Tarefa 10.9 (Team
        // Setup interativo do clube do usuario) e depois SeasonLoopConsole
        // (Tarefa 10.3, ja existente) assumem o controle — nenhuma das duas
        // e reimplementada nesta tarefa.
        return new ResultadoInicioDeTemporada(
            temporada,
            usuarioParticipante.Id,
            draftResult.Value);
    }

    /// <summary>
    /// Tarefa 10.9 (RF-14) — encadeia seleção de clube → Draft → Team Setup
    /// interativo do clube do usuário (<see cref="TeamSetupConsole.Executar"/>,
    /// Sprint 3 <see cref="IEscalacaoValidator"/>/<see cref="TeamIdentity.Criar"/>),
    /// fechando o ponto de encadeamento deixado pronto pela Tarefa 10.6
    /// (<see cref="IniciarFluxoDeTemporada"/>). Nenhuma lógica de Draft ou de
    /// validação de escalação/TeamIdentity é reimplementada aqui.
    /// </summary>
    public static ResultadoInicioDeTemporada IniciarFluxoDeTemporadaComTeamSetup(
        AppHost appHost,
        ulong seed,
        Formacao formacaoPadrao,
        IUserInputStub userInput,
        TextWriter saida)
    {
        var resultado = IniciarFluxoDeTemporada(appHost, seed, formacaoPadrao, userInput, saida);

        var clubeDoUsuario = resultado.Draft.Clubes.Single(c => c.Id == resultado.UsuarioClubeId);
        TeamSetupConsole.Executar(clubeDoUsuario, new EscalacaoValidator(), userInput, saida);

        return resultado;
    }
}

/// <summary>
/// Tarefa 10.6 — resultado de <see cref="SelecaoDeClubeConsole.IniciarFluxoDeTemporada"/>:
/// a <see cref="Temporada"/> já em <see cref="SeasonState.EmAndamento"/>
/// (transição feita pelo próprio Draft), o Id do clube do usuário e o
/// <see cref="DraftResult"/> completo (clubes com elenco preenchido + log) —
/// insumo direto para a Tarefa 10.9 (Team Setup) prosseguir.
/// </summary>
public sealed record ResultadoInicioDeTemporada(
    Temporada Temporada,
    ClubeParticipanteId UsuarioClubeId,
    DraftResult Draft);
