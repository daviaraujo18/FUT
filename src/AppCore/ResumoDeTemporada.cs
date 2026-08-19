using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.App;

/// <summary>
/// Output único de fim de temporada (Tarefa 9.9, RF-08): ponto de consulta
/// imutável que reúne os campeões dos três torneios, a classificação final do
/// Brasileirão, artilheiro/assistente/cartões (ranking de jogadores), os
/// <see cref="SeasonRecords"/> fechados, as estatísticas coletivas por clube
/// e o relatório de debug da temporada — sem reimplementar nenhuma lógica já
/// existente: cada campo é composto (delegado) a partir dos tipos/orquestradores
/// das Tarefas 8.5, 9.1, 9.2, 9.3 e 9.7.
/// </summary>
/// <remarks>
/// <para>
/// <b>Composição pura, nunca reimplementação:</b>
/// <c>Compor</c> apenas orquestra chamadas a lógica já existente:
/// <see cref="SeasonLoopOrquestrador.ObterCampeaoBrasileirao"/> (Tarefa 8.5),
/// <see cref="SeasonCalendario.CampeaoCopaDoBrasil"/>/
/// <see cref="SeasonCalendario.CampeaoLibertadores"/>,
/// <see cref="CriterioDesempateResolver.Ordenar"/> sobre
/// <see cref="SeasonCalendario.ClassificacaoBrasileirao"/> (Sprint 7 — a mesma
/// ordenação usada para apurar o campeão, o que garante por construção que o
/// campeão do Brasileirão é o 1º colocado da classificação final),
/// <see cref="SeasonRankingJogadores.Derivar"/> (Tarefa 9.2),
/// <see cref="SeasonCalendario.Records"/> (Tarefa 9.1) e
/// <see cref="EstatisticaClubeTemporada.Derivar"/> (Tarefa 9.3) — todas as
/// estatísticas derivadas exclusivamente do log de <c>EventoDePartida</c>
/// (RN-09).
/// </para>
/// <para>
/// <b>"Destaque do torneio" (RF-08, <c>implementation_plan.md</c>):</b>
/// decisão de escopo documentada desta tarefa — o destaque da temporada é o
/// <b>artilheiro da temporada</b> (critério simples, sem sistema de pontuação
/// composto não especificado em nenhum RF/RN). Ver
/// <see cref="DestaqueDaTemporada"/>.
/// </para>
/// <para>
/// Produzido pelo <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/>
/// ao encerrar a temporada e consultado via
/// <see cref="SeasonLoopOrquestrador.ObterResumoDeTemporada"/> — que só pode
/// ser chamado após <c>Temporada.Estado = Encerrada</c> (guarda explícita).
/// </para>
/// </remarks>
public sealed record ResumoDeTemporada
{
    /// <summary>
    /// Campeão do Brasileirão (Tarefa 8.5): o 1º colocado da classificação
    /// final, apurado por <see cref="SeasonLoopOrquestrador.ObterCampeaoBrasileirao"/>.
    /// </summary>
    public ClubeParticipanteId CampeaoBrasileirao { get; }

    /// <summary>
    /// Campeão da Copa do Brasil (Tarefa 8.5). Não-nulo em uma temporada
    /// encerrada com a fase final do mata-mata resolvida — o tipo espelha
    /// <see cref="SeasonCalendario.CampeaoCopaDoBrasil"/>, que é anulável.
    /// </summary>
    public ClubeParticipanteId? CampeaoCopaDoBrasil { get; }

    /// <summary>
    /// Campeão da Libertadores (Tarefa 8.5). Não-nulo em uma temporada
    /// encerrada com a fase final do mata-mata resolvida — o tipo espelha
    /// <see cref="SeasonCalendario.CampeaoLibertadores"/>, que é anulável.
    /// </summary>
    public ClubeParticipanteId? CampeaoLibertadores { get; }

    /// <summary>
    /// Classificação final do Brasileirão (Sprint 7), ordenada do 1º ao
    /// último colocado pelos MESMOS critérios de desempate declarados em
    /// <see cref="CompetitionConfig.CriteriosDesempate"/> (RN-20, via
    /// <see cref="CriterioDesempateResolver.Ordenar"/>) — nunca pela ordem de
    /// dicionário de <see cref="ClassificacaoFase.Classificacoes"/>, que não é
    /// garantida (RN-30). Por usar a mesma ordenação de
    /// <see cref="SeasonLoopOrquestrador.ObterCampeaoBrasileirao"/>, o campeão
    /// é, por construção, o 1º colocado desta lista.
    /// </summary>
    public IReadOnlyList<Classificacao> ClassificacaoFinalBrasileirao { get; }

    /// <summary>
    /// Artilheiro da temporada (Tarefa 9.2): 1º colocado do ranking de
    /// artilharia derivado do log completo de <c>EventoDePartida</c> (RN-09).
    /// <c>null</c> apenas se o log estiver vazio (não ocorre em temporada
    /// encerrada pelo loop).
    /// </summary>
    public EstatisticaJogador? Artilheiro { get; }

    /// <summary>
    /// Líder de assistências da temporada (Tarefa 9.2). Limitação conhecida
    /// desde a Sprint 6: <c>EstatisticaJogador.Assistencias</c> permanece
    /// estruturalmente zerada (vínculo Passe→Gol ausente no log) — o líder
    /// existe e é exposto, mas com zero assistências. <c>null</c> apenas se o
    /// log estiver vazio.
    /// </summary>
    public EstatisticaJogador? Assistente { get; }

    /// <summary>
    /// Destaque da temporada (RF-08 — "destaque do torneio", definido
    /// explicitamente nesta tarefa): <b>o artilheiro da temporada</b>.
    /// Critério simples e documentado, evitando um sistema de pontuação
    /// composto não especificado em nenhum RF/RN. Sempre igual a
    /// <see cref="Artilheiro"/>.
    /// </summary>
    public EstatisticaJogador? DestaqueDaTemporada { get; }

    /// <summary>
    /// Rankings completos de jogadores da temporada (Tarefa 9.2): artilharia,
    /// assistências, cartões amarelos, cartões vermelhos e minutos jogados —
    /// derivados do log (RN-09), com desempate determinístico por
    /// <c>JogadorId</c> (RN-30).
    /// </summary>
    public SeasonRankingJogadores RankingJogadores { get; }

    /// <summary>
    /// Recordes de temporada fechados (Tarefa 9.1): maior goleada, maiores
    /// sequências de vitórias/invencibilidade e artilheiro parcial — o estado
    /// final acumulado pelo loop via <see cref="SeasonCalendario.Records"/>.
    /// </summary>
    public SeasonRecords Records { get; }

    /// <summary>
    /// Estatísticas coletivas por clube da temporada inteira (Tarefa 9.3):
    /// gols pró/contra, saldo, finalizações, escanteios, faltas, posse média
    /// e aproveitamento no Brasileirão — derivadas do log (RN-09),
    /// ordenadas por <c>ClubeId</c> para apresentação determinística (RN-30).
    /// </summary>
    public IReadOnlyList<EstatisticaClubeTemporada> EstatisticasClubes { get; }

    /// <summary>
    /// Relatório de debug da temporada (Tarefa 9.7): uma entrada por partida
    /// com o log formatado e, quando disponível, as decisões da Utility AI —
    /// o mesmo relatório gerado pelo loop no encerramento
    /// (<see cref="SeasonLoopOrquestrador.RelatorioDebug"/>), sem recálculo.
    /// </summary>
    public IReadOnlyList<RelatorioPartidaDebug> RelatorioDebug { get; }

    private ResumoDeTemporada(
        ClubeParticipanteId campeaoBrasileirao,
        ClubeParticipanteId? campeaoCopaDoBrasil,
        ClubeParticipanteId? campeaoLibertadores,
        IReadOnlyList<Classificacao> classificacaoFinalBrasileirao,
        EstatisticaJogador? artilheiro,
        EstatisticaJogador? assistente,
        EstatisticaJogador? destaqueDaTemporada,
        SeasonRankingJogadores rankingJogadores,
        SeasonRecords records,
        IReadOnlyList<EstatisticaClubeTemporada> estatisticasClubes,
        IReadOnlyList<RelatorioPartidaDebug> relatorioDebug)
    {
        CampeaoBrasileirao = campeaoBrasileirao;
        CampeaoCopaDoBrasil = campeaoCopaDoBrasil;
        CampeaoLibertadores = campeaoLibertadores;
        ClassificacaoFinalBrasileirao = classificacaoFinalBrasileirao;
        Artilheiro = artilheiro;
        Assistente = assistente;
        DestaqueDaTemporada = destaqueDaTemporada;
        RankingJogadores = rankingJogadores;
        Records = records;
        EstatisticasClubes = estatisticasClubes;
        RelatorioDebug = relatorioDebug;
    }

    /// <summary>
    /// Compõe o <see cref="ResumoDeTemporada"/> a partir do estado final da
    /// temporada encerrada, delegando cada campo à lógica já existente —
    /// nenhuma agregação/regra de negócio é reimplementada aqui (RF-08).
    /// </summary>
    /// <param name="calendario">
    /// Calendário da temporada encerrada (<see cref="SeasonCalendario"/>),
    /// com os três torneios resolvidos — fonte de campeões, classificação e
    /// <see cref="SeasonCalendario.Records"/>.
    /// </param>
    /// <param name="configBrasileirao">
    /// Configuração do Brasileirão (<c>TorneiosParticipantes.ConfigBrasileirao</c>),
    /// usada apenas para apurar o campeão e ordenar a classificação final com
    /// os critérios declarados (RN-20).
    /// </param>
    /// <param name="eventosDaTemporada">
    /// Log completo de <c>EventoDePartida</c> da temporada inteira (snapshot
    /// de <c>Stats.EstatisticaAggregator.EventosAcumulados</c>, Tarefa 9.4) —
    /// única fonte das estatísticas individuais e coletivas (RN-09).
    /// </param>
    /// <param name="relatorioDebug">
    /// Relatório de debug da temporada já gerado pelo loop no encerramento
    /// (Tarefa 9.7) — reutilizado sem recálculo.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro é nulo.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada por <see cref="SeasonLoopOrquestrador.ObterCampeaoBrasileirao"/>
    /// quando o Brasileirão ainda não terminou todas as rodadas — isto é,
    /// quando a temporada não está de fato encerrada.
    /// </exception>
    public static ResumoDeTemporada Compor(
        SeasonCalendario calendario,
        CompetitionConfig configBrasileirao,
        IReadOnlyList<EventoDePartida> eventosDaTemporada,
        IReadOnlyList<RelatorioPartidaDebug> relatorioDebug)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(configBrasileirao);
        ArgumentNullException.ThrowIfNull(eventosDaTemporada);
        ArgumentNullException.ThrowIfNull(relatorioDebug);

        // Campeão do Brasileirão (Tarefa 8.5) — apuração 100% delegada.
        var campeaoBrasileirao = SeasonLoopOrquestrador.ObterCampeaoBrasileirao(calendario, configBrasileirao);

        // Classificação final do Brasileirão (Sprint 7) ordenada pelos MESMOS
        // critérios usados para apurar o campeão (RN-20) — consistência
        // campeão = 1º colocado garantida por construção, nunca por reordenação
        // própria.
        var classificacaoFinal = CriterioDesempateResolver.Ordenar(
            calendario.ClassificacaoBrasileirao.Classificacoes.Values,
            configBrasileirao.CriteriosDesempate);

        // Rankings individuais (Tarefa 9.2) derivados exclusivamente do log
        // (RN-09).
        var ranking = SeasonRankingJogadores.Derivar(eventosDaTemporada);

        EstatisticaJogador? artilheiro = ranking.Artilharia.Count > 0
            ? ranking.Artilharia[0]
            : null;
        EstatisticaJogador? assistente = ranking.Assistencias.Count > 0
            ? ranking.Assistencias[0]
            : null;

        // Estatísticas coletivas por clube (Tarefa 9.3) derivadas do log,
        // ordenadas por ClubeId para apresentação determinística (RN-30).
        var estatisticasClubes = EstatisticaClubeTemporada.Derivar(
                eventosDaTemporada, calendario.ClassificacaoBrasileirao.Classificacoes)
            .OrderBy(kv => kv.Key.Value)
            .Select(kv => kv.Value)
            .ToList();

        return new ResumoDeTemporada(
            campeaoBrasileirao,
            calendario.CampeaoCopaDoBrasil,
            calendario.CampeaoLibertadores,
            classificacaoFinal,
            artilheiro,
            assistente,
            // "Destaque do torneio" (RF-08): decisão de escopo desta tarefa —
            // o destaque da temporada é o artilheiro da temporada.
            destaqueDaTemporada: artilheiro,
            ranking,
            calendario.Records,
            estatisticasClubes,
            relatorioDebug);
    }
}
