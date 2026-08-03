using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.2 (Sprint 7): geração determinística do
/// calendário do Brasileirão (38 rodadas, turno e returno, 20 clubes).
/// </summary>
public class CalendarioBrasileiraoGeneratorTests
{
    private static CompetitionConfig CriarConfig() => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 38,
        NumeroParticipantes: 20,
        CriteriosDesempate: new List<string> { "Pontos", "Vitorias", "SaldoDeGols" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 20);

    private static Clube CriarClube(int indice) => new(
        ClubeId.From($"clube_{indice}"),
        $"Clube {indice}",
        "Brasil",
        $"C{indice}",
        "#FFF",
        EstadioId.From($"estadio_{indice}"),
        new List<string> { "Brasileirao" });

    private static List<ClubeParticipante> Criar20Clubes()
    {
        var lista = new List<ClubeParticipante>();
        for (int i = 0; i < 20; i++)
        {
            lista.Add(new ClubeParticipante(CriarClube(i), Formacao.Criar("4-4-2").Value));
        }

        return lista;
    }

    private static CompetitionConfig CriarConfigComParticipantes(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: (numeroParticipantes - 1) * 2,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "Pontos", "Vitorias", "SaldoDeGols" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: numeroParticipantes);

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
    public void Gerar_Com20Clubes_Produz38RodadasComDezConfrontosCada()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        Assert.Equal(38, fase.Rodadas.Count);
        Assert.All(fase.Rodadas, rodada => Assert.Equal(10, rodada.Confrontos.Count));
    }

    [Fact]
    public void Gerar_Com20Clubes_TotalDeConfrontos_Eh380()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var total = fase.Rodadas.Sum(r => r.Confrontos.Count);

        Assert.Equal(380, total);
    }

    [Fact]
    public void Gerar_CadaParDeClubes_SeEnfrentaExatamenteDuasVezes_UmaEmCadaMando()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = fase.Rodadas.SelectMany(r => r.Confrontos).ToList();

        var idsClubes = clubes.Select(c => c.Id).ToList();

        foreach (var a in idsClubes)
        {
            foreach (var b in idsClubes)
            {
                if (a == b)
                {
                    continue;
                }

                var vezesAMandanteBVisitante = todosConfrontos.Count(c => c.MandanteId == a && c.VisitanteId == b);
                Assert.Equal(1, vezesAMandanteBVisitante);
            }
        }
    }

    [Fact]
    public void Gerar_NenhumClube_JogaContraSiMesmo()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = fase.Rodadas.SelectMany(r => r.Confrontos);

        Assert.All(todosConfrontos, c => Assert.NotEqual(c.MandanteId, c.VisitanteId));
    }

    [Fact]
    public void Gerar_NenhumaRodada_TemClubeRepetido()
    {
        // Rodada já valida isso no construtor (Tarefa 7.1) — este teste apenas
        // confirma que o gerador nunca produz uma rodada inválida (não lança).
        var clubes = Criar20Clubes();
        var exception = Record.Exception(() =>
            CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42)));

        Assert.Null(exception);
    }

    [Fact]
    public void Gerar_MesmoSeedMestre_ProduzMesmoCalendarioByteAByte()
    {
        var clubes = Criar20Clubes();

        var fase1 = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1234));
        var fase2 = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1234));

        var pares1 = fase1.Rodadas
            .Select(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList())
            .ToList();
        var pares2 = fase2.Rodadas
            .Select(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList())
            .ToList();

        Assert.Equal(pares1.Count, pares2.Count);
        for (int i = 0; i < pares1.Count; i++)
        {
            Assert.Equal(pares1[i], pares2[i]);
        }
    }

    [Fact]
    public void Gerar_SeedsDiferentes_ProduzemCalendariosDiferentes()
    {
        var clubes = Criar20Clubes();

        var faseA = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1));
        var faseB = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(2));

        var paresA = faseA.Rodadas
            .SelectMany(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)))
            .ToList();
        var paresB = faseB.Rodadas
            .SelectMany(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)))
            .ToList();

        Assert.NotEqual(paresA, paresB);
    }

    [Fact]
    public void Gerar_ComNumeroDeClubesDiferenteDe20_LancaExcecao()
    {
        var clubes = Criar20Clubes().Take(19).ToList();

        Assert.Throws<ArgumentException>(() =>
            CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_ComNumeroParticipantesDiferenteDe20NaConfig_RespeitaValorDaConfig()
    {
        // Regressão: o gerador deve ler config.NumeroParticipantes em vez de
        // usar uma constante hardcoded (Bug Finder — pós Sprint 7).
        var config = CriarConfigComParticipantes(18);
        var clubes = CriarClubes(18);

        var fase = CalendarioBrasileiraoGenerator.Gerar(config, clubes, new RandomEngine(42));

        Assert.Equal(34, fase.Rodadas.Count); // 2 * (18 - 1)
        Assert.All(fase.Rodadas, rodada => Assert.Equal(9, rodada.Confrontos.Count)); // 18 / 2
        Assert.Equal(306, fase.Rodadas.Sum(r => r.Confrontos.Count)); // 18 * 17
    }

    [Fact]
    public void Gerar_ComNumeroParticipantesMaiorNaConfig_RespeitaValorDaConfig()
    {
        var config = CriarConfigComParticipantes(22);
        var clubes = CriarClubes(22);

        var fase = CalendarioBrasileiraoGenerator.Gerar(config, clubes, new RandomEngine(42));

        Assert.Equal(42, fase.Rodadas.Count); // 2 * (22 - 1)
        Assert.All(fase.Rodadas, rodada => Assert.Equal(11, rodada.Confrontos.Count)); // 22 / 2
        Assert.Equal(462, fase.Rodadas.Sum(r => r.Confrontos.Count)); // 22 * 21
    }

    [Fact]
    public void Gerar_ComContagemDeClubesDivergenteDaConfig_LancaExcecao()
    {
        // Config declara 18 participantes, mas o pool de clubes recebido tem 20:
        // deve ser rejeitado com base no valor da config, não em uma constante fixa.
        var config = CriarConfigComParticipantes(18);
        var clubes = Criar20Clubes();

        Assert.Throws<ArgumentException>(() =>
            CalendarioBrasileiraoGenerator.Gerar(config, clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_TodosOsConfrontos_ReferenciamAFaseGerada()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = fase.Rodadas.SelectMany(r => r.Confrontos);

        Assert.All(todosConfrontos, c => Assert.Equal(fase.Id, c.FaseId));
        Assert.All(todosConfrontos, c => Assert.Equal(CriarConfig().Nome, c.CompeticaoNome));
    }

    [Fact]
    public void Gerar_RodadaIndice_DoConfronto_CorrespondeAIndiceDaRodada()
    {
        var clubes = Criar20Clubes();
        var fase = CalendarioBrasileiraoGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        for (int i = 0; i < fase.Rodadas.Count; i++)
        {
            Assert.All(fase.Rodadas[i].Confrontos, c => Assert.Equal(i, c.RodadaIndice));
            Assert.Equal(i, fase.Rodadas[i].Indice);
        }
    }
}
