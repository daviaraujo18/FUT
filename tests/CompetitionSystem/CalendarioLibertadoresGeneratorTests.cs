using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.4 (Sprint 7): geração determinística do
/// calendário da Libertadores (fase de grupos + estrutura de mata-mata).
/// </summary>
public class CalendarioLibertadoresGeneratorTests
{
    // 32 participantes, 8 grupos de 4, turno e returno (6 rodadas),
    // 2 classificados por grupo -> 16 classificados para o mata-mata
    // (fixture real usada em tests/Fixtures/competition_configs.json).
    private static CompetitionConfig CriarConfig(
        int numeroParticipantes = 32,
        int numeroRodadas = 6,
        int classificadosPorFase = 2) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: numeroRodadas,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: classificadosPorFase);

    private static Clube CriarClube(int indice) => new(
        ClubeId.From($"clube_lib_{indice}"),
        $"Clube {indice}",
        indice % 4 == 0 ? "Argentina" : "Brasil",
        $"C{indice}",
        "#FFF",
        EstadioId.From($"estadio_lib_{indice}"),
        new List<string> { "Libertadores" });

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
    public void Gerar_Com32Clubes_Produz8GruposDe4Clubes()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        Assert.Equal(8, calendario.Grupos.Count);
        Assert.All(calendario.Grupos, grupo => Assert.Equal(4, grupo.Count));
    }

    [Fact]
    public void Gerar_Com32Clubes_FaseDeGruposTem6RodadasComDezesseisConfrontosCada()
    {
        // 8 grupos x 2 confrontos simultâneos por grupo (4 clubes/grupo) = 16.
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        Assert.Equal(6, calendario.FaseDeGrupos.Rodadas.Count);
        Assert.All(calendario.FaseDeGrupos.Rodadas, rodada => Assert.Equal(16, rodada.Confrontos.Count));
    }

    [Fact]
    public void Gerar_Com32Clubes_TodosOsClubesParticipamDosGrupos()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var idsNosGrupos = calendario.Grupos.SelectMany(g => g).ToList();

        Assert.Equal(clubes.Count, idsNosGrupos.Distinct().Count());
        Assert.Equal(clubes.Select(c => c.Id).OrderBy(id => id.Value), idsNosGrupos.OrderBy(id => id.Value));
    }

    [Fact]
    public void Gerar_DentroDeCadaGrupo_CadaParDeClubes_SeEnfrentaExatamenteDuasVezes_UmaEmCadaMando()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = calendario.FaseDeGrupos.Rodadas.SelectMany(r => r.Confrontos).ToList();

        foreach (var grupo in calendario.Grupos)
        {
            foreach (var a in grupo)
            {
                foreach (var b in grupo)
                {
                    if (a == b)
                    {
                        continue;
                    }

                    var vezes = todosConfrontos.Count(c => c.MandanteId == a && c.VisitanteId == b);
                    Assert.Equal(1, vezes);
                }
            }
        }
    }

    [Fact]
    public void Gerar_NenhumConfronto_MisturaClubesDeGruposDiferentes()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = calendario.FaseDeGrupos.Rodadas.SelectMany(r => r.Confrontos).ToList();

        foreach (var confronto in todosConfrontos)
        {
            var grupoDoMandante = calendario.Grupos.Single(g => g.Contains(confronto.MandanteId));
            Assert.Contains(confronto.VisitanteId, grupoDoMandante);
        }
    }

    [Fact]
    public void Gerar_NenhumClube_JogaContraSiMesmo()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        var todosConfrontos = calendario.FaseDeGrupos.Rodadas.SelectMany(r => r.Confrontos);

        Assert.All(todosConfrontos, c => Assert.NotEqual(c.MandanteId, c.VisitanteId));
    }

    [Fact]
    public void Gerar_FaseDeMataMata_EhGeradaEstruturalmenteAposGrupos_SemConfrontos()
    {
        // 8 grupos x 2 classificados = 16 classificados -> 4 fases (oitavas,
        // quartas, semi, final), nenhuma com rodadas ainda (dependem dos
        // classificados reais da fase de grupos, Tarefa 7.14).
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        Assert.Equal(4, calendario.FasesMataMata.Count);
        Assert.All(calendario.FasesMataMata, fase => Assert.Empty(fase.Rodadas));
        Assert.Equal("1ª Fase", calendario.FasesMataMata[0].Nome);
        Assert.Equal("Quartas de Final", calendario.FasesMataMata[1].Nome);
        Assert.Equal("Semifinal", calendario.FasesMataMata[2].Nome);
        Assert.Equal("Final", calendario.FasesMataMata[3].Nome);
    }

    [Fact]
    public void Gerar_FasesDeMataMata_IndicesContinuamAposFaseDeGrupos()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        Assert.Equal(0, calendario.FaseDeGrupos.Indice);
        for (int i = 0; i < calendario.FasesMataMata.Count; i++)
        {
            Assert.Equal(i + 1, calendario.FasesMataMata[i].Indice);
        }
    }

    [Fact]
    public void Gerar_TodasAsFases_ReferenciamOMesmoCompetitionConfig()
    {
        var clubes = CriarClubes(32);
        var config = CriarConfig();
        var calendario = CalendarioLibertadoresGenerator.Gerar(config, clubes, new RandomEngine(42));

        Assert.Same(config, calendario.FaseDeGrupos.CompetitionConfig);
        Assert.All(calendario.FasesMataMata, fase => Assert.Same(config, fase.CompetitionConfig));
    }

    [Fact]
    public void Gerar_MesmoSeedMestre_ProduzMesmoSorteioDeGruposByteAByte()
    {
        var clubes = CriarClubes(32);

        var calendario1 = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1234));
        var calendario2 = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1234));

        for (int i = 0; i < calendario1.Grupos.Count; i++)
        {
            Assert.Equal(calendario1.Grupos[i], calendario2.Grupos[i]);
        }

        var pares1 = calendario1.FaseDeGrupos.Rodadas
            .Select(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList())
            .ToList();
        var pares2 = calendario2.FaseDeGrupos.Rodadas
            .Select(r => r.Confrontos.Select(c => (c.MandanteId, c.VisitanteId)).ToList())
            .ToList();

        Assert.Equal(pares1, pares2);
    }

    [Fact]
    public void Gerar_SeedsDiferentes_ProduzemSorteiosDeGruposDiferentes()
    {
        var clubes = CriarClubes(32);

        var calendarioA = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(1));
        var calendarioB = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(2));

        Assert.NotEqual(calendarioA.Grupos.Select(g => g.ToList()).ToList(), calendarioB.Grupos.Select(g => g.ToList()).ToList());
    }

    [Fact]
    public void Gerar_ComQuantidadeDeClubesDiferenteDoConfig_LancaExcecao()
    {
        var clubes = CriarClubes(30);

        Assert.Throws<ArgumentException>(() =>
            CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_ComNumeroDeRodadasImpar_LancaExcecao()
    {
        var clubes = CriarClubes(32);

        Assert.Throws<ArgumentException>(() =>
            CalendarioLibertadoresGenerator.Gerar(CriarConfig(numeroRodadas: 5), clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_ComNumeroDeParticipantesNaoDivisivelPeloTamanhoDoGrupo_LancaExcecao()
    {
        // NumeroRodadas=6 -> tamanhoGrupo=4; 30 não é divisível por 4.
        var clubes = CriarClubes(30);
        var config = CriarConfig(numeroParticipantes: 30);

        Assert.Throws<ArgumentException>(() =>
            CalendarioLibertadoresGenerator.Gerar(config, clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_ComTotalDeClassificadosNaoPotenciaDeDois_LancaExcecao()
    {
        // 8 grupos x 3 classificados = 24 classificados, não é potência de 2.
        var clubes = CriarClubes(32);
        var config = CriarConfig(classificadosPorFase: 3);

        Assert.Throws<ArgumentException>(() =>
            CalendarioLibertadoresGenerator.Gerar(config, clubes, new RandomEngine(42)));
    }

    [Fact]
    public void Gerar_RodadaIndice_DoConfronto_CorrespondeAIndiceDaRodada()
    {
        var clubes = CriarClubes(32);
        var calendario = CalendarioLibertadoresGenerator.Gerar(CriarConfig(), clubes, new RandomEngine(42));

        for (int i = 0; i < calendario.FaseDeGrupos.Rodadas.Count; i++)
        {
            Assert.All(calendario.FaseDeGrupos.Rodadas[i].Confrontos, c => Assert.Equal(i, c.RodadaIndice));
            Assert.Equal(i, calendario.FaseDeGrupos.Rodadas[i].Indice);
        }
    }

    [Fact]
    public void Gerar_ComMenosDeDoisClassificadosTotais_NaoGeraFasesDeMataMata()
    {
        // 32 participantes, tamanhoGrupo=4 -> 8 grupos; classificadosPorFase=0
        // (nenhum classificado configurado) -> nenhuma fase de mata-mata.
        var clubes = CriarClubes(32);
        var config = CriarConfig(classificadosPorFase: 0);

        var calendario = CalendarioLibertadoresGenerator.Gerar(config, clubes, new RandomEngine(42));

        Assert.Empty(calendario.FasesMataMata);
    }
}
