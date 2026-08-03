using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Aciona a Match Engine já existente (<see cref="IMatchEngine"/>,
/// <c>KnockoutRulesHandler</c> — Sprint 5) para resolver um
/// <see cref="ConfrontoMataMata"/> cujo placar agregado terminou empatado
/// (<see cref="ConfrontoMataMata.EmpateAgregado"/>), via uma partida de
/// desempate com <see cref="KnockoutRules"/> ativo (prorrogação e/ou
/// pênaltis).
/// </summary>
/// <remarks>
/// Este tipo **não reimplementa** nenhuma lógica de prorrogação/pênaltis —
/// essa lógica já existe e está testada na <c>MatchEngine</c> desde a
/// Sprint 5 (<c>KnockoutRulesHandler</c>, RN-22). O único papel deste
/// orquestrador é: (1) fornecer o <see cref="MatchSetupRequest"/> da partida
/// de desempate com o <see cref="KnockoutRules"/> correto ativado, (2)
/// interpretar o <see cref="MatchResult"/> publicado pela Match Engine
/// (placar final e/ou <see cref="MatchResult.PlacarPenaltis"/>) para
/// determinar o classificado, e (3) registrar esse classificado de volta no
/// <see cref="ConfrontoMataMata"/> via
/// <see cref="ConfrontoMataMata.RegistrarClassificadoPorDesempate"/>. Nunca
/// acessa <c>MatchState</c> ou qualquer tipo <c>internal</c> da
/// <c>MatchEngine</c> (RN-06/RN-09) — consome exclusivamente a fachada
/// pública <see cref="IMatchEngine"/> e os tipos públicos
/// <see cref="MatchResult"/>/<see cref="Score"/>.
/// </remarks>
public sealed class MataMataOrquestrador
{
    private readonly IMatchEngine _matchEngine;

    public MataMataOrquestrador(IMatchEngine matchEngine)
    {
        _matchEngine = matchEngine ?? throw new ArgumentNullException(nameof(matchEngine));
    }

    /// <summary>
    /// Executa a partida de desempate de um <see cref="ConfrontoMataMata"/>
    /// com placar agregado empatado, com <paramref name="knockoutRules"/>
    /// ativo (prorrogação e/ou pênaltis, resolvidos inteiramente pela Match
    /// Engine), determina o classificado a partir do
    /// <see cref="MatchResult"/> publicado, e registra o resultado de volta
    /// em <paramref name="confronto"/>.
    /// </summary>
    /// <param name="confronto">
    /// Confronto de mata-mata cujo <see cref="ConfrontoMataMata.EmpateAgregado"/>
    /// deve ser <c>true</c> — caso contrário, não há desempate a resolver.
    /// </param>
    /// <param name="knockoutRules">
    /// Regras de mata-mata da competição (<c>CompetitionConfig.KnockoutRules</c>),
    /// repassadas sem alteração à Match Engine.
    /// </param>
    /// <param name="requestDesempate">
    /// Configuração da partida de desempate — mandante/visitante devem ser,
    /// em qualquer ordem, exatamente <see cref="ConfrontoMataMata.ClubeAId"/>
    /// e <see cref="ConfrontoMataMata.ClubeBId"/>.
    /// </param>
    /// <param name="formacaoMandante">Formação tática do mandante da partida de desempate.</param>
    /// <param name="formacaoVisitante">Formação tática do visitante da partida de desempate.</param>
    /// <param name="matchRandomEngine">Motor de aleatoriedade da partida (ADR-006).</param>
    /// <param name="eventBus">Barramento de eventos para publicação (ADR-007).</param>
    /// <param name="modoDebug">Repassado sem alteração à Match Engine (RF-28).</param>
    /// <returns>O <see cref="MatchResult"/> publicado pela Match Engine para a partida de desempate.</returns>
    public MatchResult ResolverEmpateAgregado(
        ConfrontoMataMata confronto,
        KnockoutRules knockoutRules,
        MatchSetupRequest requestDesempate,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine matchRandomEngine,
        IEventBus eventBus,
        bool modoDebug = false)
    {
        ArgumentNullException.ThrowIfNull(confronto);
        ArgumentNullException.ThrowIfNull(knockoutRules);
        ArgumentNullException.ThrowIfNull(matchRandomEngine);
        ArgumentNullException.ThrowIfNull(eventBus);

        if (!confronto.EmpateAgregado())
        {
            throw new InvalidOperationException(
                "O placar agregado deste confronto de mata-mata não está empatado — não há necessidade de partida de desempate.");
        }

        ValidarClubesDaPartidaDeDesempate(confronto, requestDesempate);

        var resultado = _matchEngine.ExecutarPartida(
            requestDesempate,
            formacaoMandante,
            formacaoVisitante,
            matchRandomEngine,
            eventBus,
            knockoutRules,
            modoDebug);

        var classificado = DeterminarClassificado(requestDesempate, resultado);
        confronto.RegistrarClassificadoPorDesempate(classificado);

        return resultado;
    }

    private static void ValidarClubesDaPartidaDeDesempate(
        ConfrontoMataMata confronto, MatchSetupRequest requestDesempate)
    {
        bool mandanteValido =
            requestDesempate.MandanteId == confronto.ClubeAId || requestDesempate.MandanteId == confronto.ClubeBId;
        bool visitanteValido =
            requestDesempate.VisitanteId == confronto.ClubeAId || requestDesempate.VisitanteId == confronto.ClubeBId;

        if (!mandanteValido || !visitanteValido || requestDesempate.MandanteId == requestDesempate.VisitanteId)
        {
            throw new ArgumentException(
                "Mandante e visitante da partida de desempate devem ser, em qualquer ordem, " +
                "exatamente os dois clubes do confronto de mata-mata.",
                nameof(requestDesempate));
        }
    }

    /// <summary>
    /// Determina o classificado exclusivamente a partir do
    /// <see cref="MatchResult"/> publicado pela Match Engine — nunca por
    /// lógica de desempate duplicada aqui (RN-22). Quando a partida foi
    /// decidida nos pênaltis (<see cref="MatchResult.PlacarPenaltis"/> não
    /// nulo), o placar de pênaltis prevalece; caso contrário, o classificado
    /// é definido pelo <see cref="MatchResult.PlacarFinal"/> (decidido em
    /// tempo normal ou prorrogação).
    /// </summary>
    private static ClubeParticipanteId DeterminarClassificado(MatchSetupRequest requestDesempate, MatchResult resultado)
    {
        if (resultado.PlacarPenaltis is not null)
        {
            var (golsMandante, golsVisitante) = ParsePlacarPenaltis(resultado.PlacarPenaltis);

            if (golsMandante == golsVisitante)
            {
                throw new InvalidOperationException(
                    $"Placar de pênaltis publicado pela Match Engine terminou empatado ('{resultado.PlacarPenaltis}') — " +
                    "inconsistência estrutural (KnockoutRulesHandler deveria sempre produzir um vencedor).");
            }

            return golsMandante > golsVisitante ? requestDesempate.MandanteId : requestDesempate.VisitanteId;
        }

        if (resultado.PlacarFinal.Mandante == resultado.PlacarFinal.Visitante)
        {
            throw new InvalidOperationException(
                "A partida de desempate encerrou empatada e a Match Engine não publicou disputa de pênaltis " +
                "(MatchResult.PlacarPenaltis nulo) — verifique se KnockoutRules.TemPenaltis está ativo.");
        }

        return resultado.PlacarFinal.Mandante > resultado.PlacarFinal.Visitante
            ? requestDesempate.MandanteId
            : requestDesempate.VisitanteId;
    }

    private static (int GolsMandante, int GolsVisitante) ParsePlacarPenaltis(string placarPenaltis)
    {
        var partes = placarPenaltis.Split('x');

        if (partes.Length != 2
            || !int.TryParse(partes[0], out var golsMandante)
            || !int.TryParse(partes[1], out var golsVisitante))
        {
            throw new InvalidOperationException($"Formato inesperado de placar de pênaltis: '{placarPenaltis}'.");
        }

        return (golsMandante, golsVisitante);
    }
}
