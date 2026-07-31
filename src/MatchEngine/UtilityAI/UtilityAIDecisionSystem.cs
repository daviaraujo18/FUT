using System.Collections.Immutable;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

internal sealed class UtilityAIDecisionSystem : IDecisionSystem
{
    private static readonly TipoAcao[] AcoesPosse =
        [TipoAcao.Passe, TipoAcao.Conduzir, TipoAcao.Finalizar, TipoAcao.Cruzar, TipoAcao.Virar];

    private static readonly TipoAcao[] AcoesSemPosse =
        [TipoAcao.OcuparEspaco, TipoAcao.Marcar, TipoAcao.Desarmar,
         TipoAcao.CobrirLinhaPasse, TipoAcao.Recuar, TipoAcao.Cortar, TipoAcao.MoverBola];

    private static readonly TipoAcao[] AcoesGoleiro =
        [TipoAcao.ReporBola, TipoAcao.Recuar, TipoAcao.DefenderFinalizacao,
         TipoAcao.SairGol, TipoAcao.DefenderPenalti, TipoAcao.Passe, TipoAcao.OcuparEspaco];

    private static readonly Dictionary<TipoAcao, string> AtributoChave = new()
    {
        [TipoAcao.Passe] = "Passe",
        [TipoAcao.Finalizar] = "Finalizacao",
        [TipoAcao.Conduzir] = "Drible",
        [TipoAcao.Cruzar] = "Cruzamento",
        [TipoAcao.BaterEscanteio] = "Cruzamento",
        [TipoAcao.BaterFalta] = "Passe+Finalizacao",
        [TipoAcao.Virar] = "Decisao",
        [TipoAcao.MoverBola] = "Velocidade",
        [TipoAcao.OcuparEspaco] = "Posicionamento",
        [TipoAcao.Marcar] = "Posicionamento+Agressividade",
        [TipoAcao.Recuar] = "Decisao",
        [TipoAcao.Desarmar] = "Agressividade+Forca",
        [TipoAcao.Cortar] = "Cabeceio+Forca",
        [TipoAcao.CobrirLinhaPasse] = "Posicionamento+Decisao",
        [TipoAcao.DefenderPenalti] = "Defesa",
        [TipoAcao.DefenderFinalizacao] = "Defesa+Reflexo",
        [TipoAcao.SairGol] = "Velocidade+Decisao",
        [TipoAcao.ReporBola] = "Passe",
    };

    private readonly AtributosTecnicos _tecnicos;
    private readonly AtributosFisicos _fisicos;
    private readonly AtributosMentais _mentais;
    private readonly FuncaoTatica _funcao;
    private readonly TeamIdentity _teamIdentity;
    private readonly int _fadigaAtual;
    private readonly bool _modoDebug;
    private readonly UtilityAIScorer _scorer;

    /// <summary>
    /// Última lista de candidatos filtrados avaliada em <see cref="Decidir"/>,
    /// exposta apenas quando <c>modoDebug</c> está ativo (T5.12 — alimenta
    /// <see cref="MatchResult.DecisoesCompletas"/>). <c>null</c> fora do modo debug.
    /// </summary>
    internal IReadOnlyList<AcaoCandidata>? UltimosCandidatos { get; private set; }

    public UtilityAIDecisionSystem(
        AtributosTecnicos tecnicos,
        AtributosFisicos fisicos,
        AtributosMentais mentais,
        FuncaoTatica funcao,
        TeamIdentity teamIdentity,
        int fadigaAtual,
        bool modoDebug)
    {
        _tecnicos = tecnicos ?? throw new ArgumentNullException(nameof(tecnicos));
        _fisicos = fisicos ?? throw new ArgumentNullException(nameof(fisicos));
        _mentais = mentais ?? throw new ArgumentNullException(nameof(mentais));
        _funcao = funcao;
        _teamIdentity = teamIdentity;
        _fadigaAtual = Math.Clamp(fadigaAtual, 0, 100);
        _modoDebug = modoDebug;
        _scorer = new UtilityAIScorer();
    }

    public DecisaoJogador Decidir(PerceptionContext contexto, IRandomEngine random)
    {
        var scoringContext = new ScoringContext(
            contexto, _tecnicos, _fisicos, _mentais, _funcao, _teamIdentity);

        var candidatos = _scorer.CalcularCandidatos(scoringContext);

        var filtrados = FiltrarAcoesPorContexto(candidatos, contexto, _funcao);

        UltimosCandidatos = _modoDebug ? filtrados : null;

        if (filtrados.Count == 0)
            return CriarDecisaoPadrao(contexto, scoringContext, random);

        var vencedor = SelecionarVencedor(filtrados, random);

        var alvo = ActionTargetResolver.Resolver(vencedor.Acao, scoringContext, random);

        Dictionary<string, object>? metadata = null;
        if (_modoDebug)
        {
            var fatores = _scorer.CalcularFatores(scoringContext, vencedor.Acao);
            metadata = CriarMetadata(vencedor, scoringContext, filtrados, fatores);
        }

        return new DecisaoJogador(vencedor.Acao, alvo.AlvoX, alvo.AlvoY, alvo.Intensidade, metadata);
    }

    private static IReadOnlyList<AcaoCandidata> FiltrarAcoesPorContexto(
        IReadOnlyList<AcaoCandidata> candidatos, PerceptionContext contexto, FuncaoTatica funcao)
    {
        if (funcao == FuncaoTatica.Goleiro)
            return candidatos.Where(c => AcoesGoleiro.Contains(c.Acao)).ToImmutableList();

        if (contexto.BolaEstaPropriaPosse)
            return candidatos.Where(c => AcoesPosse.Contains(c.Acao)).ToImmutableList();
        else
            return candidatos.Where(c => AcoesSemPosse.Contains(c.Acao)).ToImmutableList();
    }

    private static AcaoCandidata SelecionarVencedor(
        IReadOnlyList<AcaoCandidata> candidatos, IRandomEngine random)
    {
        double maxScore = candidatos.Max(c => c.Score);

        var empatados = candidatos.Where(c => Math.Abs(c.Score - maxScore) < 0.0001).ToList();

        if (empatados.Count == 1)
            return empatados[0];

        int idx = random.NextInt(0, empatados.Count);
        return empatados[idx];
    }

    private static Dictionary<string, object> CriarMetadata(
        AcaoCandidata vencedor,
        ScoringContext contexto,
        IReadOnlyList<AcaoCandidata> candidatos,
        (double Atributo, double Contexto, double Funcao, double Fadiga) fatores)
    {
        var candidatosSerializavel = candidatos.Select(c => new Dictionary<string, object>
        {
            ["acao"] = c.Acao.ToString(),
            ["score"] = Math.Round(c.Score, 4)
        }).ToList();

        string atributoChave = ObterAtributoChave(vencedor.Acao);

        return new Dictionary<string, object>
        {
            ["candidatos"] = candidatosSerializavel,
            ["acao_escolhida"] = vencedor.Acao.ToString(),
            ["score_vencedor"] = Math.Round(vencedor.Score, 4),
            ["fatores_dominantes"] = ObterFatorDominante(fatores, atributoChave),
            ["atributo_chave"] = atributoChave
        };
    }

    private static string ObterFatorDominante(
        (double Atributo, double Contexto, double Funcao, double Fadiga) fatores,
        string atributoChave)
    {
        // Fator de maior score entre atributo, contexto e função tática (determinístico).
        // Quando o atributo domina, o valor é o próprio atributo-chave (mais informativo).
        if (fatores.Atributo >= fatores.Contexto && fatores.Atributo >= fatores.Funcao)
            return atributoChave;
        if (fatores.Contexto >= fatores.Funcao)
            return "context";
        return "role";
    }

    private static string ObterAtributoChave(TipoAcao acao)
    {
        return AtributoChave.TryGetValue(acao, out var chave) ? chave : "Indefinido";
    }

    private static DecisaoJogador CriarDecisaoPadrao(
        PerceptionContext contexto, ScoringContext scoringContext, IRandomEngine random)
    {
        if (contexto.BolaEstaPropriaPosse)
            return ActionTargetResolver.Resolver(TipoAcao.Virar, scoringContext, random);
        return ActionTargetResolver.Resolver(TipoAcao.OcuparEspaco, scoringContext, random);
    }
}
