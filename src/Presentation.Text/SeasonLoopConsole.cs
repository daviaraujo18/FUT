using FutSimulator.App;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.3 — laço interativo do laço de temporada: chama
/// <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/> repetidamente,
/// exibindo um resumo textual após cada passo que efetivamente progrediu
/// algum torneio e apresentando um menu simples (continuar/salvar e
/// continuar/salvar e sair/sair sem salvar) — o primeiro consumidor real de
/// produção que efetivamente pausa entre rodadas (prioridade #1 herdada da
/// Tarefa 8.12/L17, fiada em produção pela Tarefa 10.2).
/// </summary>
/// <remarks>
/// <para>
/// <b>RN-06 (reforçado):</b> nunca referencia <c>MatchState</c> nem nenhum
/// tipo <c>internal</c> de <c>MatchEngine</c> — apenas a API pública de
/// <c>App</c> (<see cref="AppHost"/>, <see cref="SeasonLoopOrquestrador"/>,
/// <see cref="CompositionRoot"/>), <c>Stats</c> (via
/// <see cref="AppHost.EstatisticaAggregator"/>), <c>Debug</c> (via
/// <see cref="EventLogFormatter"/>) e <c>CompetitionSystem</c>
/// (<see cref="SeasonCalendario"/>/<see cref="TorneiosParticipantes"/>). O
/// único tipo de <c>MatchEngine</c> tocado é <see cref="EventoDePartida"/> —
/// já o tipo de saída público consumido por toda a cadeia de estatísticas/
/// debug desde a Sprint 6/9, nunca <c>MatchState</c>.
/// </para>
/// <para>
/// <b>Resumo da rodada (CA1):</b> nenhuma lógica de formatação de evento é
/// reimplementada — os eventos publicados durante o passo (diferença entre o
/// total de <see cref="Stats.EstatisticaAggregator.EventosAcumulados"/> antes
/// e depois da chamada a <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/>)
/// são formatados via <see cref="EventLogFormatter.Formatar"/> (Debug, Sprint 6,
/// corrigido pela Tarefa 10.5/BF9-2), o mesmo formatter usado pelo modo
/// espectador (Tarefa 10.7).
/// </para>
/// <para>
/// <b>Fim de temporada (CA3):</b> quando <see cref="SeasonLoopOrquestrador.ResultadoPassoExecucao.EncerramentoProcessado"/>
/// é <c>true</c>, o laço exibe automaticamente um resumo mínimo a partir do
/// <see cref="ResumoDeTemporada"/> já composto por
/// <see cref="SeasonLoopOrquestrador.ObterResumoDeTemporada"/> (Tarefa 9.9) —
/// sem recalcular nenhum campo. A tela completa de fim de temporada
/// (formatação rica, oferta de nova temporada) é escopo da Tarefa 10.11
/// (<c>ResumoDeTemporadaConsole</c>), ainda não implementada.
/// </para>
/// </remarks>
public sealed class SeasonLoopConsole
{
    private readonly TextWriter _saida;
    private readonly IUserInputStub _userInput;
    private readonly string _caminhoDeSave;
    private readonly IEscalacaoValidator _escalacaoValidator;

    public SeasonLoopConsole(TextWriter saida, IUserInputStub userInput, string caminhoDeSave)
    {
        _saida = saida ?? throw new ArgumentNullException(nameof(saida));
        _userInput = userInput ?? throw new ArgumentNullException(nameof(userInput));
        _caminhoDeSave = caminhoDeSave ?? throw new ArgumentNullException(nameof(caminhoDeSave));
        _escalacaoValidator = new EscalacaoValidator();
    }

    /// <summary>
    /// Executa o laço de temporada até que ela seja completada ou o usuário
    /// escolha sair (com ou sem salvar). Nunca reimplementa a lógica de
    /// progressão do calendário — cada iteração delega integralmente a
    /// <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro é nulo.
    /// </exception>
    public ResultadoExecucaoLoop Executar(
        AppHost appHost,
        Temporada temporada,
        SeasonCalendario calendario,
        TorneiosParticipantes torneios,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        ClubeParticipanteId? usuarioClubeId = null)
    {
        ArgumentNullException.ThrowIfNull(appHost);
        ArgumentNullException.ThrowIfNull(temporada);
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(torneios);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);

        while (!calendario.TemporadaCompleta)
        {
            int totalEventosAntes = appHost.EstatisticaAggregator.EventosAcumulados.Count;

            var passo = appHost.SeasonLoopOrquestrador.ExecutarProximoPasso(
                temporada, calendario, torneios, clubesParticipantes, appHost.SeasonRandomEngine,
                appHost.EventBus, appHost.EstatisticaAggregator, appHost.InspectorDebug);

            // Defensivo: dado o critério de intercalação fixo já documentado
            // em ExecutarProximoPasso, um passo com a temporada ainda
            // incompleta sempre progride ao menos um torneio — mas o laço
            // nunca assume isso silenciosamente (nunca trava em loop infinito
            // caso essa premissa deixe de valer).
            if (!passo.AlgumTorneioProgrediu)
            {
                break;
            }

            if (passo.EncerramentoProcessado)
            {
                ExibirResumoDeFimDeTemporada(appHost.SeasonLoopOrquestrador.ObterResumoDeTemporada(temporada));
                return ResultadoExecucaoLoop.TemporadaCompleta;
            }

            ExibirResumoDaRodada(passo, appHost.EstatisticaAggregator.EventosAcumulados, totalEventosAntes);

            // Tarefa 10.8/10.9: "ver classificacao" e "configurar equipe"
            // reexibem o menu sem progredir a temporada — o laco so avanca
            // para o proximo ExecutarProximoPasso quando o usuario escolhe
            // Continuar/SalvarEContinuar, ou encerra quando escolhe uma das
            // opcoes de saida.
            ComandoMenuLoop comando;
            do
            {
                comando = ObterComandoDoUsuario(usuarioClubeId);

                if (comando == ComandoMenuLoop.VerClassificacao)
                {
                    var configBrasileirao = appHost.WorldData.CompetitionConfigs
                        .Single(c => c.Formato == World.FormatoCompeticao.PontosCorridos);
                    ClassificacaoConsole.Exibir(calendario, configBrasileirao, clubesParticipantes, _saida);
                }
                else if (comando == ComandoMenuLoop.ConfigurarEquipe && usuarioClubeId.HasValue)
                {
                    var clubeDoUsuario = clubesParticipantes[usuarioClubeId.Value];
                    TeamSetupConsole.Executar(clubeDoUsuario, _escalacaoValidator, _userInput, _saida);
                }
                else if (comando == ComandoMenuLoop.VerArtilharia)
                {
                    ArtilhariaConsole.Exibir(appHost.EstatisticaAggregator.EventosAcumulados, _saida);
                }
                else if (comando == ComandoMenuLoop.VerNarrativaDePartida)
                {
                    // Bug 2 (bug_finder v1): oferece a narrativa (Tarefa 10.7)
                    // de uma das partidas de fato encerradas neste passo —
                    // nunca um MatchResult fabricado (RN-06). Quando o passo
                    // não encerrou nenhuma partida (ex.: avanço de fase de
                    // mata-mata sem jogo), apenas informa e reexibe o menu.
                    if (passo.UltimosResultados.Count == 0)
                    {
                        _saida.WriteLine("Nenhuma partida foi concluida neste passo.");
                    }
                    else
                    {
                        _saida.WriteLine("Escolha a partida para acompanhar a narrativa:");
                        for (int i = 0; i < passo.UltimosResultados.Count; i++)
                        {
                            var confronto = passo.UltimosResultados[i].Confronto;
                            _saida.WriteLine($"[{i}] {confronto.MandanteId.Value} x {confronto.VisitanteId.Value}");
                        }

                        var idxPartida = _userInput.EscolherIndice(0, passo.UltimosResultados.Count);
                        var modoSemRenderizacao = NarrativaDePartidaConsole.PerguntarModoSemRenderizacao(_userInput, _saida);
                        NarrativaDePartidaConsole.Exibir(passo.UltimosResultados[idxPartida].Resultado, _saida, modoSemRenderizacao);
                    }
                }
                else if (comando == ComandoMenuLoop.RegistrarComandoDePartida
                    && usuarioClubeId.HasValue
                    && clubesParticipantes[usuarioClubeId.Value].Escalacao is { } escalacaoAtual)
                {
                    // Bug 2 (bug_finder v1): captura de comando de partida
                    // (Tarefa 10.14) — apenas valida e registra a intenção
                    // (nunca aplica a nenhuma partida em execução, RN-06,
                    // mesma decisão de escopo já documentada em
                    // ComandoDePartidaConsole).
                    ComandoDePartidaConsole.OferecerCapturaDeComando(escalacaoAtual, _userInput, _saida);
                }
            }
            while (comando == ComandoMenuLoop.VerClassificacao
                || comando == ComandoMenuLoop.ConfigurarEquipe
                || comando == ComandoMenuLoop.VerArtilharia
                || comando == ComandoMenuLoop.VerNarrativaDePartida
                || comando == ComandoMenuLoop.RegistrarComandoDePartida);

            switch (comando)
            {
                case ComandoMenuLoop.SairSemSalvar:
                    return ResultadoExecucaoLoop.SairSemSalvar;

                case ComandoMenuLoop.SalvarESair:
                    CompositionRoot.Salvar(appHost, temporada, calendario, clubesParticipantes, _caminhoDeSave);
                    return ResultadoExecucaoLoop.SalvarESair;

                case ComandoMenuLoop.SalvarEContinuar:
                    CompositionRoot.Salvar(appHost, temporada, calendario, clubesParticipantes, _caminhoDeSave);
                    break;

                case ComandoMenuLoop.Continuar:
                default:
                    break;
            }
        }

        // Temporada já completa ao entrar no laço (ex.: retomada de um save
        // cujo último passo salvo já havia processado o encerramento) — exibe
        // o resumo já composto, sem reprocessar nada (mesma guarda de
        // ObterResumoDeTemporada, Tarefa 9.9).
        ExibirResumoDeFimDeTemporada(appHost.SeasonLoopOrquestrador.ObterResumoDeTemporada(temporada));
        return ResultadoExecucaoLoop.TemporadaCompleta;
    }

    private void ExibirResumoDaRodada(
        SeasonLoopOrquestrador.ResultadoPassoExecucao passo,
        IReadOnlyList<EventoDePartida> eventosAcumulados,
        int totalEventosAntes)
    {
        _saida.WriteLine("--- Rodada processada ---");
        _saida.WriteLine($"Brasileirao: {(passo.BrasileiraoProgrediu ? "progrediu" : "sem alteracao")}");
        _saida.WriteLine($"Copa do Brasil: {(passo.CopaDoBrasilProgrediu ? "progrediu" : "sem alteracao")}");
        _saida.WriteLine($"Libertadores: {(passo.LibertadoresProgrediu ? "progrediu" : "sem alteracao")}");

        if (eventosAcumulados.Count > totalEventosAntes)
        {
            var novosEventos = eventosAcumulados.Skip(totalEventosAntes);
            _saida.WriteLine(EventLogFormatter.Formatar(novosEventos));
        }
    }

    private void ExibirResumoDeFimDeTemporada(ResumoDeTemporada resumo)
    {
        _saida.WriteLine("=== TEMPORADA ENCERRADA ===");
        _saida.WriteLine($"Campeao Brasileirao: {resumo.CampeaoBrasileirao.Value}");
        _saida.WriteLine($"Campeao Copa do Brasil: {(resumo.CampeaoCopaDoBrasil.HasValue ? resumo.CampeaoCopaDoBrasil.Value.Value.ToString() : "N/A")}");
        _saida.WriteLine($"Campeao Libertadores: {(resumo.CampeaoLibertadores.HasValue ? resumo.CampeaoLibertadores.Value.Value.ToString() : "N/A")}");
    }

    private ComandoMenuLoop ObterComandoDoUsuario(ClubeParticipanteId? usuarioClubeId)
    {
        // Tarefa 10.9: "[5] Configurar equipe" só é ofertado quando o
        // clube do usuário é conhecido (RF-14, ajustável "a qualquer
        // momento do laço interativo"). Tarefa 10.10: "Ver artilharia" é
        // sempre ofertado, independente de usuarioClubeId, e acionável a
        // qualquer momento do laço (inclusive antes do fim da temporada).
        if (usuarioClubeId.HasValue)
        {
            _saida.WriteLine(
                "Escolha uma opcao: [0] Continuar  [1] Salvar e continuar  [2] Salvar e sair  " +
                "[3] Sair sem salvar  [4] Ver classificacao  [5] Configurar equipe  [6] Ver artilharia  " +
                "[7] Ver narrativa de partida  [8] Registrar comando de partida");
            int indiceComEquipe = _userInput.EscolherIndice(0, 9);
            return (ComandoMenuLoop)indiceComEquipe;
        }

        _saida.WriteLine(
            "Escolha uma opcao: [0] Continuar  [1] Salvar e continuar  [2] Salvar e sair  " +
            "[3] Sair sem salvar  [4] Ver classificacao  [5] Ver artilharia  [6] Ver narrativa de partida");
        int indice = _userInput.EscolherIndice(0, 7);
        return indice switch
        {
            5 => ComandoMenuLoop.VerArtilharia,
            6 => ComandoMenuLoop.VerNarrativaDePartida,
            _ => (ComandoMenuLoop)indice,
        };
    }
}

/// <summary>
/// Tarefa 10.3 — opções do menu apresentado pelo <see cref="SeasonLoopConsole"/>
/// após cada rodada resolvida. Os valores casam com o intervalo esperado por
/// <see cref="IUserInputStub.EscolherIndice"/> (<c>[0, 4)</c>).
/// </summary>
public enum ComandoMenuLoop
{
    Continuar = 0,
    SalvarEContinuar = 1,
    SalvarESair = 2,
    SairSemSalvar = 3,
    VerClassificacao = 4,
    ConfigurarEquipe = 5,
    VerArtilharia = 6,

    /// <summary>
    /// Bug 2 (bug_finder v1) — acompanhar a narrativa (Tarefa 10.7) de uma
    /// partida de fato encerrada no passo corrente.
    /// </summary>
    VerNarrativaDePartida = 7,

    /// <summary>
    /// Bug 2 (bug_finder v1) — capturar um comando de partida (substituição/
    /// ajuste tático, Tarefa 10.14) contra a escalação vigente do clube do
    /// usuário. Só ofertado quando <c>usuarioClubeId</c> é conhecido (mesma
    /// guarda de <see cref="ConfigurarEquipe"/>).
    /// </summary>
    RegistrarComandoDePartida = 8
}

/// <summary>
/// Tarefa 10.3 — resultado final de <see cref="SeasonLoopConsole.Executar"/>:
/// como o laço terminou (temporada completa, ou o usuário escolheu sair,
/// com ou sem salvar).
/// </summary>
public enum ResultadoExecucaoLoop
{
    TemporadaCompleta,
    SalvarESair,
    SairSemSalvar
}
