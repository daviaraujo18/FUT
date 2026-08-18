using System;
using System.Collections.Generic;
using System.Linq;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes de determinismo básico da Match Engine (RN-30, ADR-008).
/// Verifica que a MESMA MatchSetupRequest + MESMA matchSeed produz o
/// MESMO MatchResult (placar, quantidade de eventos, sequência de
/// TipoEvento e autores), e que seeds diferentes produzem resultados
/// diferentes (alta probabilidade).
///
/// Usa exclusivamente a fachada pública <see cref="IMatchEngine"/> —
/// nenhum tipo interno do MatchEngine é acessado aqui.
/// </summary>
public class DeterminismoTests
{
    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(string nomeFormacao = "4-4-2", ulong seed = 12345UL, int randomSeed = 42)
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
            MandanteId: ClubeParticipanteId.New(),
            VisitanteId: ClubeParticipanteId.New(),
            EscalacaoMandante: escMand.Value,
            EscalacaoVisitante: escVis.Value,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: seed,
            PartidaIndex: 0);

        var random = new RandomEngine(randomSeed);

        return (request, formMandante, formVisitante, random);
    }

    // ---------------------------------------------------------------
    // Determinismo: mesma seed produz o mesmo MatchResult
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_MesmaSeed_ProduzMesmoPlacar()
    {
        const ulong matchSeed = 555555UL;

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        Assert.Equal(result1.PlacarFinal, result2.PlacarFinal);
    }

    [Fact]
    public void ExecutarPartida_MesmaSeed_ProduzMesmaQuantidadeDeEventos()
    {
        const ulong matchSeed = 555555UL;

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);
        Assert.Equal(result1.TotalTicksExecutados, result2.TotalTicksExecutados);
    }

    [Fact]
    public void ExecutarPartida_MesmaSeed_ProduzMesmaSequenciaDeTiposDeEvento()
    {
        const ulong matchSeed = 777777UL;

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);

        var sequencia1 = result1.Eventos.Select(e => e.Tipo).ToList();
        var sequencia2 = result2.Eventos.Select(e => e.Tipo).ToList();

        Assert.Equal(sequencia1, sequencia2);
    }

    [Fact]
    public void ExecutarPartida_MesmaSeed_ProduzMesmaSequenciaDeAutores()
    {
        const ulong matchSeed = 888888UL;

        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: matchSeed);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: matchSeed);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);

        var autores1 = result1.Eventos.Select(e => e.AutorId).ToList();
        var autores2 = result2.Eventos.Select(e => e.AutorId).ToList();

        Assert.Equal(autores1, autores2);
    }

    [Fact]
    public void ExecutarPartida_MesmaSeed_EventosCompletosSaoIguais()
    {
        // Verificação mais forte: eventos idênticos campo a campo, em ordem.
        const ulong matchSeed = 424242UL;

        // A MESMA MatchSetupRequest é reutilizada nas duas execuções: desde
        // o BF9-5 os eventos carregam ClubeId (identidade do clube), que
        // deriva da request (ClubeParticipanteId.New()), NÃO da matchSeed —
        // duas requests distintas com ids aleatórios produzem, por
        // construção, eventos com ClubeId diferentes, mesmo com a mesma
        // seed. O determinismo exige a mesma request + mesma seed (RN-30).
        var (request, formM, formV, _) = CriarSetupPartida(seed: matchSeed);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request, formM, formV, new RandomEngine(42), new EventBusSpy());
        var result2 = engine.ExecutarPartida(request, formM, formV, new RandomEngine(42), new EventBusSpy());

        Assert.Equal(result1.Eventos.Count, result2.Eventos.Count);

        for (int i = 0; i < result1.Eventos.Count; i++)
        {
            var e1 = result1.Eventos[i];
            var e2 = result2.Eventos[i];

            // Comparação campo a campo, exceto Metadata: o dicionário não
            // implementa igualdade por valor (referência), então duas
            // execuções distintas nunca produzirão a mesma instância —
            // mesmo com conteúdo idêntico. As demais propriedades cobrem
            // o determinismo de forma suficiente.
            Assert.Equal(e1.TimestampTick, e2.TimestampTick);
            Assert.Equal(e1.Tipo, e2.Tipo);
            Assert.Equal(e1.AutorId, e2.AutorId);
            Assert.Equal(e1.AlvoId, e2.AlvoId);
            Assert.Equal(e1.ClubeId, e2.ClubeId);
            Assert.Equal(e1.PosX, e2.PosX);
            Assert.Equal(e1.PosY, e2.PosY);
            Assert.Equal(e1.Descricao, e2.Descricao);
        }
    }

    [Fact]
    public void ExecutarPartida_MesmaSeed_ExecutadaTresVezes_ProduzResultadosIguais()
    {
        // Reforça o determinismo com 3 execuções independentes.
        const ulong matchSeed = 13579UL;

        IMatchEngine engine = new MatchEngineService();

        var resultados = new List<MatchResult>();
        for (int i = 0; i < 3; i++)
        {
            var (request, formM, formV, random) = CriarSetupPartida(seed: matchSeed);
            resultados.Add(engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy()));
        }

        for (int i = 1; i < resultados.Count; i++)
        {
            Assert.Equal(resultados[0].PlacarFinal, resultados[i].PlacarFinal);
            Assert.Equal(resultados[0].Eventos.Count, resultados[i].Eventos.Count);
            Assert.Equal(
                resultados[0].Eventos.Select(e => e.Tipo).ToList(),
                resultados[i].Eventos.Select(e => e.Tipo).ToList());
        }
    }

    // ---------------------------------------------------------------
    // Seeds diferentes produzem resultados diferentes (alta probabilidade)
    // ---------------------------------------------------------------

    [Fact]
    public void ExecutarPartida_SeedsDiferentes_ProduzemEventosDiferentes()
    {
        var (request1, formM1, formV1, random1) = CriarSetupPartida(seed: 111UL, randomSeed: 1);
        var (request2, formM2, formV2, random2) = CriarSetupPartida(seed: 222UL, randomSeed: 2);

        IMatchEngine engine = new MatchEngineService();

        var result1 = engine.ExecutarPartida(request1, formM1, formV1, random1, new EventBusSpy());
        var result2 = engine.ExecutarPartida(request2, formM2, formV2, random2, new EventBusSpy());

        var sequencia1 = result1.Eventos.Select(e => e.Tipo).ToList();
        var sequencia2 = result2.Eventos.Select(e => e.Tipo).ToList();

        // Com seeds diferentes, a probabilidade de placar E sequência de
        // eventos serem idênticos é ínfima — pelo menos um deve diferir.
        bool mesmoPlacar = result1.PlacarFinal == result2.PlacarFinal;
        bool mesmaSequencia = sequencia1.SequenceEqual(sequencia2);

        Assert.False(mesmoPlacar && mesmaSequencia,
            "Seeds diferentes produziram placar e sequência de eventos idênticos — " +
            "improvável sob determinismo correto (verificar acoplamento indevido de aleatoriedade).");
    }

    [Fact]
    public void ExecutarPartida_MultiplasSeedsDiferentes_GeramVariedadeDeResultados()
    {
        // Reforça a checagem anterior com várias seeds — pelo menos um par
        // deve produzir resultados distintos. Gols são raros no placeholder
        // (ação aleatória, sem Utility AI), então comparamos a assinatura
        // completa dos eventos (sequência de tipos + total de eventos) em
        // vez de depender apenas do placar, que tende a ser 0x0 na maioria
        // das execuções curtas.
        IMatchEngine engine = new MatchEngineService();

        var assinaturas = new List<string>();
        for (int i = 0; i < 5; i++)
        {
            ulong seed = 1000UL + (ulong)i;
            var (request, formM, formV, random) = CriarSetupPartida(seed: seed, randomSeed: 1000 + i);
            var result = engine.ExecutarPartida(request, formM, formV, random, new EventBusSpy());

            var assinatura = string.Join(
                "|",
                result.Eventos.Select(e => $"{e.Tipo}:{e.AutorId}:{e.PosX:F2}:{e.PosY:F2}"));
            assinaturas.Add(assinatura);
        }

        bool todasIguais = assinaturas.All(a => a == assinaturas[0]);
        Assert.False(todasIguais,
            "Todas as seeds produziram exatamente a mesma sequência de eventos — " +
            "indica falta de variabilidade real na derivação da aleatoriedade por seed.");
    }
}
