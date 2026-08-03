using System;
using System.Collections.Generic;
using System.Linq;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Suite de replay determinístico (Tarefa 6.6, ADR-008, NFR-04, RN-30).
///
/// Dado o mesmo <c>matchSeed</c> + configuração + entradas, executa a MESMA
/// partida duas vezes e valida que o log de <see cref="EventoDePartida"/> é
/// idêntico campo a campo entre as execuções — não apenas o placar final.
///
/// Cobre:
/// - N (mínimo 20) partidas de tempo normal, seeds variados, duas execuções cada.
/// - Cenários de mata-mata (prorrogação + pênaltis), reutilizando o padrão do
///   <c>KnockoutRulesHandlerTests</c> (Sprint 5, T5.9) via a fachada pública
///   <see cref="IMatchEngine"/>.
/// - Controle negativo: seeds diferentes produzem logs diferentes, para evitar
///   falso positivo de uma suíte que "sempre passa".
///
/// Comparação de eventos: campo a campo, EXCLUINDO <c>Metadata</c> (L9 —
/// <c>record struct</c> com <c>Dictionary&lt;string, object&gt;</c> não tem
/// igualdade por valor real; duas execuções independentes nunca produzem a
/// mesma instância de dicionário, mesmo com conteúdo idêntico). Nunca usar
/// <c>Assert.Equal</c> direto no <see cref="EventoDePartida"/> completo.
///
/// Usa exclusivamente a fachada pública <see cref="IMatchEngine"/> — nenhum
/// tipo interno do MatchEngine (MatchState etc.) é acessado aqui.
/// </summary>
public class DeterminismoReplayTests
{
    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(
            string nomeFormacao = "4-4-2",
            ulong seed = 12345UL,
            int randomSeed = 42,
            ClubeParticipanteId? mandanteId = null,
            ClubeParticipanteId? visitanteId = null)
    {
        var formMResult = Formacao.Criar(nomeFormacao);
        var formVResult = Formacao.Criar(nomeFormacao);
        Assert.True(formMResult.IsSuccess);
        Assert.True(formVResult.IsSuccess);

        var formMandante = formMResult.Value;
        var formVisitante = formVResult.Value;

        var titularesMandante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesMandante[i] = JogadorId.From($"mand_t_{i}");

        var reservasMandante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasMandante[i] = JogadorId.From($"mand_r_{i}");

        var titularesVisitante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesVisitante[i] = JogadorId.From($"vis_t_{i}");

        var reservasVisitante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasVisitante[i] = JogadorId.From($"vis_r_{i}");

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante, titularesMandante[0]);
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante, titularesVisitante[0]);

        Assert.True(escMand.IsSuccess);
        Assert.True(escVis.IsSuccess);

        var request = new MatchSetupRequest(
            MandanteId: mandanteId ?? ClubeParticipanteId.New(),
            VisitanteId: visitanteId ?? ClubeParticipanteId.New(),
            EscalacaoMandante: escMand.Value,
            EscalacaoVisitante: escVis.Value,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: seed,
            PartidaIndex: 0);

        var random = new RandomEngine(randomSeed);

        return (request, formMandante, formVisitante, random);
    }

    /// <summary>
    /// Compara dois logs de eventos campo a campo, EXCLUINDO <c>Metadata</c>
    /// (L9 — <c>Dictionary</c> não tem igualdade por valor). Falha com uma
    /// mensagem que aponta o índice e o campo divergente, para facilitar
    /// diagnóstico.
    /// </summary>
    private static void AssertLogsIdenticos(IReadOnlyList<EventoDePartida> log1, IReadOnlyList<EventoDePartida> log2, string contexto)
    {
        Assert.True(log1.Count == log2.Count,
            $"[{contexto}] Quantidade de eventos diverge: {log1.Count} vs {log2.Count}.");

        for (int i = 0; i < log1.Count; i++)
        {
            var e1 = log1[i];
            var e2 = log2[i];

            Assert.True(e1.MatchId == e2.MatchId, $"[{contexto}] MatchId diverge no índice {i}: {e1.MatchId} vs {e2.MatchId}.");
            Assert.True(e1.TimestampTick == e2.TimestampTick, $"[{contexto}] TimestampTick diverge no índice {i}: {e1.TimestampTick} vs {e2.TimestampTick}.");
            Assert.True(e1.Tipo == e2.Tipo, $"[{contexto}] Tipo diverge no índice {i}: {e1.Tipo} vs {e2.Tipo}.");
            Assert.True(e1.AutorId == e2.AutorId, $"[{contexto}] AutorId diverge no índice {i}.");
            Assert.True(e1.AlvoId == e2.AlvoId, $"[{contexto}] AlvoId diverge no índice {i}.");
            Assert.True(e1.ClubeId == e2.ClubeId, $"[{contexto}] ClubeId diverge no índice {i}.");
            Assert.True(e1.PosX == e2.PosX, $"[{contexto}] PosX diverge no índice {i}: {e1.PosX} vs {e2.PosX}.");
            Assert.True(e1.PosY == e2.PosY, $"[{contexto}] PosY diverge no índice {i}: {e1.PosY} vs {e2.PosY}.");
            Assert.True(e1.Descricao == e2.Descricao, $"[{contexto}] Descricao diverge no índice {i}: '{e1.Descricao}' vs '{e2.Descricao}'.");

            // Metadata (L9) é comparada por conteúdo (chaves + valores), nunca
            // por Equals/referência do Dictionary em si.
            AssertMetadataEquivalente(e1.Metadata, e2.Metadata, contexto, i);
        }
    }

    private static void AssertMetadataEquivalente(
        Dictionary<string, object>? m1, Dictionary<string, object>? m2, string contexto, int indice)
    {
        if (m1 is null && m2 is null)
            return;

        Assert.True(m1 is not null && m2 is not null,
            $"[{contexto}] Metadata nulo em apenas um dos lados no índice {indice}.");

        Assert.True(m1!.Count == m2!.Count,
            $"[{contexto}] Metadata com quantidade de chaves diferente no índice {indice}: {m1.Count} vs {m2.Count}.");

        foreach (var (chave, valor) in m1)
        {
            Assert.True(m2.TryGetValue(chave, out var valor2),
                $"[{contexto}] Metadata do índice {indice} não contém a chave '{chave}' no segundo log.");
            Assert.True(Equals(valor, valor2),
                $"[{contexto}] Metadata['{chave}'] diverge no índice {indice}: '{valor}' vs '{valor2}'.");
        }
    }

    // ---------------------------------------------------------------
    // N (>= 20) partidas completas de tempo normal, seeds variados,
    // duas execuções cada — log completo idêntico.
    // ---------------------------------------------------------------

    public static IEnumerable<object[]> SeedsVariadas()
    {
        // 20 seeds variadas (mistura de valores pequenos, grandes e sequenciais)
        // para não depender de um único padrão de derivação de aleatoriedade.
        var seeds = new (ulong matchSeed, int randomSeed)[]
        {
            (1UL, 1), (2UL, 2), (3UL, 3), (10UL, 10), (100UL, 100),
            (999UL, 999), (1234UL, 4321), (5555UL, 11), (7777UL, 22), (9999UL, 33),
            (10001UL, 44), (20002UL, 55), (30003UL, 66), (44444UL, 77), (55555UL, 88),
            (66666UL, 99), (77777UL, 111), (88888UL, 222), (98765UL, 333), (123456UL, 444),
        };

        Assert.True(seeds.Length >= 20, "Suite exige no mínimo 20 seeds variadas (critério de aceite T6.6).");

        foreach (var (matchSeed, randomSeed) in seeds)
            yield return new object[] { matchSeed, randomSeed };
    }

    [Theory]
    [MemberData(nameof(SeedsVariadas))]
    public void ExecutarPartida_MesmaSeed_ExecutadaDuasVezes_LogCompletoIdentico(ulong matchSeed, int randomSeed)
    {
        // IDs de clube gerados uma única vez e reutilizados nas duas execuções:
        // ClubeParticipanteId.New() usa Guid.NewGuid() (não-determinístico), então
        // gerar IDs novos em cada chamada de CriarSetupPartida introduziria uma
        // divergência artificial no ClubeId dos eventos, mascarando o determinismo
        // real da Match Engine sob teste.
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed, mandanteId: mandanteId, visitanteId: visitanteId);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed, mandanteId: mandanteId, visitanteId: visitanteId);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        Assert.Equal(result1.PlacarFinal, result2.PlacarFinal);
        Assert.Equal(result1.TotalTicksExecutados, result2.TotalTicksExecutados);
        Assert.Equal(result1.MotivoEncerramento, result2.MotivoEncerramento);

        AssertLogsIdenticos(result1.Eventos, result2.Eventos, $"seed={matchSeed}/randomSeed={randomSeed}");
    }

    // ---------------------------------------------------------------
    // Cenários de mata-mata (prorrogação + pênaltis) — Sprint 5, T5.9.
    // Times idênticos (mesmos atributos default) tendem a empatar em 0x0,
    // o que garante a ativação determinística de prorrogação/pênaltis via
    // KnockoutRules sem depender de sorte estatística rara.
    // ---------------------------------------------------------------

    private static readonly KnockoutRules RegrasMataMataCompletas = new(
        TemProrrogacao: true,
        TemPenaltis: true,
        GolForaDesempata: false,
        MinutosProrrogacao: 30);

    public static IEnumerable<object[]> SeedsMataMata()
    {
        var seeds = new (ulong matchSeed, int randomSeed)[]
        {
            (2001UL, 2001), (2002UL, 2002), (2003UL, 2003), (2004UL, 2004), (2005UL, 2005),
        };

        foreach (var (matchSeed, randomSeed) in seeds)
            yield return new object[] { matchSeed, randomSeed };
    }

    [Theory]
    [MemberData(nameof(SeedsMataMata))]
    public void ExecutarPartida_MataMata_MesmaSeed_ExecutadaDuasVezes_LogCompletoIdentico(ulong matchSeed, int randomSeed)
    {
        // Mesma justificativa da variante de tempo normal: IDs de clube fixos
        // entre as duas execuções, para não mascarar o determinismo real com
        // GUIDs novos a cada chamada de CriarSetupPartida.
        var mandanteId = ClubeParticipanteId.New();
        var visitanteId = ClubeParticipanteId.New();

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed, mandanteId: mandanteId, visitanteId: visitanteId);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed, mandanteId: mandanteId, visitanteId: visitanteId);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(
            request1, formM1, formV1, random1, new EventBusSpy(), RegrasMataMataCompletas);
        var result2 = engine.ExecutarPartida(
            request2, formM2, formV2, random2, new EventBusSpy(), RegrasMataMataCompletas);

        Assert.Equal(result1.PlacarFinal, result2.PlacarFinal);
        Assert.Equal(result1.MotivoEncerramento, result2.MotivoEncerramento);
        Assert.Equal(result1.PlacarPenaltis, result2.PlacarPenaltis);

        AssertLogsIdenticos(result1.Eventos, result2.Eventos, $"mata-mata seed={matchSeed}/randomSeed={randomSeed}");
    }

    [Fact]
    public void ExecutarPartida_MataMata_AoMenosUmaSeedAtivaProrrogacaoOuPenaltis()
    {
        // Confirma que o cenário de mata-mata realmente exercita os fluxos de
        // prorrogação/pênaltis (evita suíte "verde" que nunca ativa o caminho
        // que deveria estar sob teste).
        IMatchEngine engine = new MatchEngineService();

        bool ativouProrrogacaoOuPenaltis = false;

        foreach (var seedArgs in SeedsMataMata())
        {
            var matchSeed = (ulong)seedArgs[0];
            var randomSeed = (int)seedArgs[1];

            var (request, formM, formV, random) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed);
            var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy(), RegrasMataMataCompletas);

            bool temEventoDeMataMata = result.Eventos.Any(e =>
                e.Tipo == TipoEvento.InicioProrrogacao || e.Tipo == TipoEvento.InicioPenaltis);

            if (temEventoDeMataMata)
            {
                ativouProrrogacaoOuPenaltis = true;
                break;
            }
        }

        Assert.True(ativouProrrogacaoOuPenaltis,
            "Nenhuma das seeds de mata-mata ativou prorrogação ou pênaltis — " +
            "a suíte não estaria exercitando de fato os fluxos exigidos pela Tarefa 6.6 (Sprint 5, T5.9).");
    }

    // ---------------------------------------------------------------
    // Controle negativo: seeds diferentes produzem logs diferentes.
    // Evita falso positivo de uma suíte que sempre passa.
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_SeedsDiferentes_ProduzemLogsDiferentes()
    {
        IMatchEngine engine = new MatchEngineService();

        var assinaturas = new List<string>();

        foreach (var seedArgs in SeedsVariadas())
        {
            var matchSeed = (ulong)seedArgs[0];
            var randomSeed = (int)seedArgs[1];

            var (request, formM, formV, random) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed);
            var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy());

            var assinatura = string.Join(
                "|",
                result.Eventos.Select(e => $"{e.TimestampTick}:{e.Tipo}:{e.AutorId}:{e.PosX:F4}:{e.PosY:F4}"));
            assinaturas.Add(assinatura);
        }

        // Com 20 seeds distintas, exigir que TODAS as assinaturas sejam
        // únicas seria estatisticamente frágil demais (poderia haver
        // colisões legítimas em trechos curtos); a proteção contra falso
        // positivo real é confirmar que nem todas são iguais.
        bool todasIguais = assinaturas.All(a => a == assinaturas[0]);

        Assert.False(todasIguais,
            "Todas as seeds produziram exatamente o mesmo log de eventos — " +
            "indica falta de variabilidade real na derivação da aleatoriedade por seed " +
            "(possível falso positivo: a suíte sempre passaria mesmo com determinismo quebrado).");

        // Reforço: a maioria das assinaturas deve ser distinta entre si.
        int distintas = assinaturas.Distinct().Count();
        Assert.True(distintas > 1,
            $"Esperava mais de uma assinatura distinta entre 20 seeds diferentes, obteve {distintas}.");
    }

    [Fact]
    public void ExecutarPartida_MataMata_SeedsDiferentes_ProduzemLogsDiferentes()
    {
        IMatchEngine engine = new MatchEngineService();

        var assinaturas = new List<string>();

        foreach (var seedArgs in SeedsMataMata())
        {
            var matchSeed = (ulong)seedArgs[0];
            var randomSeed = (int)seedArgs[1];

            var (request, formM, formV, random) = CriarSetupPartida(seed: matchSeed, randomSeed: randomSeed);
            var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy(), RegrasMataMataCompletas);

            var assinatura = string.Join(
                "|",
                result.Eventos.Select(e => $"{e.TimestampTick}:{e.Tipo}:{e.AutorId}:{e.PosX:F4}:{e.PosY:F4}"))
                + $"##{result.PlacarPenaltis}";
            assinaturas.Add(assinatura);
        }

        bool todasIguais = assinaturas.All(a => a == assinaturas[0]);

        Assert.False(todasIguais,
            "Todas as seeds de mata-mata produziram exatamente o mesmo log/placar de pênaltis — " +
            "indica falta de variabilidade real (possível falso positivo).");
    }
}
