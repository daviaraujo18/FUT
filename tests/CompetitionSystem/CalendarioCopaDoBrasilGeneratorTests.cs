using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.3 (Sprint 7): geração determinística da
/// estrutura de fases eliminatórias da Copa do Brasil.
/// </summary>
public class CalendarioCopaDoBrasilGeneratorTests
{
    private static CompetitionConfig CriarConfig(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: (int)Math.Log2(numeroParticipantes),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "agregado" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static Clube CriarClube(int indice) => new(
        ClubeId.From($"clube_copa_{indice}"),
        $"Clube {indice}",
        "Brasil",
        $"C{indice}",
        "#FFF",
        EstadioId.From($"estadio_copa_{indice}"),
        new List<string> { "Copa do Brasil" });

    private static List<ClubeParticipante> CriarClubes(int quantidade)
    {
        var lista = new List<ClubeParticipante>();
        for (int i = 0; i < quantidade; i++)
        {
            lista.Add(new ClubeParticipante(CriarClube(i), Formacao.Criar("4-4-2").Value));
        }

        return lista;
    }

    [Fact]
    public void Gerar_Com64Clubes_Produz6Fases()
    {
        var clubes = CriarClubes(64);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(64), clubes, new RandomEngine(42));

        Assert.Equal(6, fases.Count);
    }

    [Fact]
    public void Gerar_Com64Clubes_PrimeiraFaseTem32Confrontos()
    {
        var clubes = CriarClubes(64);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(64), clubes, new RandomEngine(42));

        var primeiraFase = fases[0];
        Assert.Single(primeiraFase.Rodadas);
        Assert.Equal(32, primeiraFase.Rodadas[0].Confrontos.Count);
    }

    [Fact]
    public void Gerar_FasesSeguintesAPrimeira_NaoTemRodadasAinda()
    {
        // Fases dependem dos classificados reais da fase anterior (Tarefa
        // 7.14) — só a 1ª fase tem confrontos sorteados nesta tarefa.
        var clubes = CriarClubes(64);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(64), clubes, new RandomEngine(42));

        for (int i = 1; i < fases.Count; i++)
        {
            Assert.Empty(fases[i].Rodadas);
        }
    }

    [Fact]
    public void Gerar_Com8Clubes_Produz3FasesComNomesEsperados()
    {
        var clubes = CriarClubes(8);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(8), clubes, new RandomEngine(1));

        Assert.Equal(3, fases.Count);
        Assert.Equal("Quartas de Final", fases[0].Nome);
        Assert.Equal("Semifinal", fases[1].Nome);
        Assert.Equal("Final", fases[2].Nome);

        Assert.Equal(4, fases[0].Rodadas[0].Confrontos.Count);
    }

    [Fact]
    public void Gerar_TodosOsClubes_ApareceExatamenteUmaVezNaPrimeiraFase()
    {
        var clubes = CriarClubes(16);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(16), clubes, new RandomEngine(7));

        var confrontos = fases[0].Rodadas[0].Confrontos;
        var idsNosConfrontos = confrontos.SelectMany(c => new[] { c.MandanteId, c.VisitanteId }).ToList();

        Assert.Equal(clubes.Count, idsNosConfrontos.Distinct().Count());
        Assert.Equal(clubes.Select(c => c.Id).OrderBy(id => id.Value), idsNosConfrontos.OrderBy(id => id.Value));
    }

    [Fact]
    public void Gerar_NenhumClube_JogaContraSiMesmo()
    {
        var clubes = CriarClubes(16);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(16), clubes, new RandomEngine(7));

        Assert.All(fases[0].Rodadas[0].Confrontos, c => Assert.NotEqual(c.MandanteId, c.VisitanteId));
    }

    [Fact]
    public void Gerar_MesmoSeedMestre_ProduzMesmoSorteioDaPrimeiraFase()
    {
        var clubes = CriarClubes(32);

        var fases1 = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(32), clubes, new RandomEngine(999));
        var fases2 = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(32), clubes, new RandomEngine(999));

        var pares1 = fases1[0].Rodadas[0].Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList();
        var pares2 = fases2[0].Rodadas[0].Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList();

        Assert.Equal(pares1, pares2);
    }

    [Fact]
    public void Gerar_SeedsDiferentes_ProduzemSorteiosDiferentes()
    {
        var clubes = CriarClubes(32);

        var fasesA = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(32), clubes, new RandomEngine(1));
        var fasesB = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(32), clubes, new RandomEngine(2));

        var paresA = fasesA[0].Rodadas[0].Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList();
        var paresB = fasesB[0].Rodadas[0].Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList();

        Assert.NotEqual(paresA, paresB);
    }

    [Fact]
    public void Gerar_NumeroDeParticipantesNaoPotenciaDeDois_LancaExcecao()
    {
        var clubes = CriarClubes(20);

        Assert.Throws<ArgumentException>(() =>
            CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(20), clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_QuantidadeDeClubesDiferenteDoNumeroDeParticipantesDoConfig_LancaExcecao()
    {
        var clubes = CriarClubes(30);

        Assert.Throws<ArgumentException>(() =>
            CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(32), clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_TodasAsFases_ReferenciamOMesmoCompetitionConfig()
    {
        var clubes = CriarClubes(16);
        var config = CriarConfig(16);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(config, clubes, new RandomEngine(42));

        Assert.All(fases, f => Assert.Same(config, f.CompetitionConfig));
    }

    [Fact]
    public void Gerar_IndiceDasFases_EhSequencialAPartirDeZero()
    {
        var clubes = CriarClubes(16);
        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfig(16), clubes, new RandomEngine(42));

        for (int i = 0; i < fases.Count; i++)
        {
            Assert.Equal(i, fases[i].Indice);
        }
    }
}
