using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.5 (Sprint 7): restrição estrutural de RN-21
/// — clube estrangeiro só participa da Libertadores, nunca de Brasileirão ou
/// Copa do Brasil.
/// </summary>
public class RestricaoNacionalidadeValidatorTests
{
    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes = 20) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 2 * (numeroParticipantes - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "Pontos", "Vitorias", "SaldoDeGols" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: numeroParticipantes);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: (int)Math.Log2(numeroParticipantes),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "agregado" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores(int numeroParticipantes = 32) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 6,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 2);

    private static Clube CriarClube(int indice, string pais, string competicao) => new(
        ClubeId.From($"clube_rn21_{indice}"),
        $"Clube {indice}",
        pais,
        $"C{indice}",
        "#FFF",
        EstadioId.From($"estadio_rn21_{indice}"),
        new List<string> { competicao });

    private static List<ClubeParticipante> CriarClubes(int quantidade, string competicao, int? indiceEstrangeiro = null, string paisEstrangeiro = "Argentina")
    {
        var lista = new List<ClubeParticipante>();
        for (int i = 0; i < quantidade; i++)
        {
            var pais = (indiceEstrangeiro.HasValue && i == indiceEstrangeiro.Value) ? paisEstrangeiro : "Brasil";
            lista.Add(new ClubeParticipante(CriarClube(i, pais, competicao), Formacao.Criar("4-4-2").Value));
        }

        return lista;
    }

    [Fact]
    public void Brasileirao_ComClubeEstrangeiroNoPool_LancaExcecaoExplicita()
    {
        var clubes = CriarClubes(20, "Brasileirao", indiceEstrangeiro: 5);

        var ex = Assert.Throws<ArgumentException>(() =>
            CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubes, new RandomEngine(1)));

        Assert.Contains("RN-21", ex.Message);
        Assert.Contains("Clube 5", ex.Message);
    }

    [Fact]
    public void Brasileirao_ComTodosOsClubesNacionais_NaoLancaExcecao()
    {
        var clubes = CriarClubes(20, "Brasileirao");

        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubes, new RandomEngine(1));

        Assert.NotNull(fase);
    }

    [Fact]
    public void CopaDoBrasil_ComClubeEstrangeiroNoPool_LancaExcecaoExplicita()
    {
        var clubes = CriarClubes(8, "Copa do Brasil", indiceEstrangeiro: 3);

        var ex = Assert.Throws<ArgumentException>(() =>
            CalendarioCopaDoBrasilGenerator.Gerar(CriarConfigCopaDoBrasil(8), clubes, new RandomEngine(1)));

        Assert.Contains("RN-21", ex.Message);
        Assert.Contains("Clube 3", ex.Message);
    }

    [Fact]
    public void CopaDoBrasil_ComTodosOsClubesNacionais_NaoLancaExcecao()
    {
        var clubes = CriarClubes(8, "Copa do Brasil");

        var fases = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfigCopaDoBrasil(8), clubes, new RandomEngine(1));

        Assert.NotEmpty(fases);
    }

    [Fact]
    public void Libertadores_ComClubeEstrangeiroNoPool_AceitaSemErro()
    {
        var clubes = CriarClubes(32, "Libertadores", indiceEstrangeiro: 0);

        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfigLibertadores(), clubes, new RandomEngine(1));

        Assert.NotNull(calendario);
    }

    [Fact]
    public void Brasileirao_ComMultiplosClubesEstrangeiros_MensagemListaTodos()
    {
        var clubes = CriarClubes(20, "Brasileirao");
        clubes[2] = new ClubeParticipante(CriarClube(2, "Argentina", "Brasileirao"), Formacao.Criar("4-4-2").Value);
        clubes[7] = new ClubeParticipante(CriarClube(7, "Uruguai", "Brasileirao"), Formacao.Criar("4-4-2").Value);

        var ex = Assert.Throws<ArgumentException>(() =>
            CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubes, new RandomEngine(1)));

        Assert.Contains("Clube 2", ex.Message);
        Assert.Contains("Clube 7", ex.Message);
    }
}
