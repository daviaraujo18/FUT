using FutSimulator.Season;

namespace FutSimulator.App;

/// <summary>
/// Resultado completo de uma temporada retomada via
/// <see cref="CompositionRoot.CarregarERetomar"/> (Tarefa 10.2, RF-24/RF-25):
/// encapsula o <see cref="App.AppHost"/> já fiado (mesma fiação real de
/// produção de <see cref="CompositionRoot.Build(FutSimulator.DataLoader.WorldDataPaths, int)"/>,
/// com <see cref="AppHost.EventBus"/>/<see cref="AppHost.EstatisticaAggregator"/>/
/// <see cref="AppHost.InspectorDebug"/> — via <see cref="AppHost.SeasonLoopOrquestrador"/> —
/// já reidratados com o log acumulado do save, L19/BF9-13), a
/// <see cref="Season.Temporada"/> e o <see cref="SeasonCalendario"/>
/// reconstruídos do save, e os demais insumos necessários para continuar a
/// execução via <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/>
/// exatamente de onde a temporada parou.
/// </summary>
/// <remarks>
/// <see cref="ClubesParticipantes"/> mapeia <see cref="ClubeParticipanteId"/>
/// (preservado do save, RF-25 — reconstrução exata) → <see cref="ClubeParticipante"/>.
/// <see cref="Torneios"/> reconstrói as três <see cref="World.CompetitionConfig"/>
/// (Brasileirão/Copa do Brasil/Libertadores, identificadas pelo
/// <see cref="World.FormatoCompeticao"/> de cada uma — nunca por nome
/// hardcoded, já que o nome de exibição de cada competição é dado externo
/// do mundo carregado) a partir dos dados do mundo — usado apenas pelos
/// pontos do loop que ainda leem <c>ConfigCopaDoBrasil</c>/<c>ConfigLibertadores</c>
/// (desempate de fase, apuração de classificados de grupo); os pools de
/// clubes por torneio (<see cref="TorneiosParticipantes.ClubesBrasileirao"/>
/// etc.) não são recalculados aqui — usados apenas na geração inicial do
/// calendário (<see cref="SeasonLoopOrquestrador.GerarCalendario"/>), que
/// nunca é chamada de novo numa retomada.
/// </remarks>
public sealed record TemporadaCarregada(
    AppHost AppHost,
    Temporada Temporada,
    SeasonCalendario Calendario,
    TorneiosParticipantes Torneios,
    IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> ClubesParticipantes);
