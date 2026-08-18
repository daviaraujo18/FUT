using FutSimulator.App;
using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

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

    public SeasonLoopConsole(TextWriter saida, IUserInputStub userInput, string caminhoDeSave)
    {
        _saida = saida ?? throw new ArgumentNullException(nameof(saida));
        _userInput = userInput ?? throw new ArgumentNullException(nameof(userInput));
        _caminhoDeSave = caminhoDeSave ?? throw new ArgumentNullException(nameof(caminhoDeSave));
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
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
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

            var comando = ObterComandoDoUsuario();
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

    private ComandoMenuLoop ObterComandoDoUsuario()
    {
        _saida.WriteLine("Escolha uma opcao: [0] Continuar  [1] Salvar e continuar  [2] Salvar e sair  [3] Sair sem salvar");
        int indice = _userInput.EscolherIndice(0, 4);
        return (ComandoMenuLoop)indice;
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
    SairSemSalvar = 3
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
