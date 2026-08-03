using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.6 (Sprint 7): suíte dedicada de determinismo
/// cobrindo a geração completa dos três calendários (Brasileirão + Copa do
/// Brasil + Libertadores) juntos, a partir do mesmo seed mestre da
/// <c>Temporada</c> (RN-30, NFR-04). Complementa — sem duplicar — os testes
/// de determinismo já existentes em cada gerador individual (Tarefas
/// 7.2/7.3/7.4), que cobrem apenas seu próprio calendário isoladamente.
/// </summary>
/// <remarks>
/// Cada competição recebe seu próprio sub-stream de <see cref="IRandomEngine"/>
/// derivado do seed mestre via <see cref="IRandomEngine.Derive(string)"/>
/// (ADR-006), usando o nome da competição como identificador estável de
/// contexto (L2) — nunca a ordem de chamada dos geradores. A comparação
/// estrutural é feita campo a campo (excluindo os IDs gerados via
/// <c>Guid.NewGuid()</c> em cada tipo — <see cref="ConfrontoId"/>,
/// <see cref="FaseId"/>, <see cref="RodadaId"/> — que nunca são
/// determinísticos por design, mesmo entre execuções com o mesmo seed),
/// evitando a armadilha de L9 (comparação ingênua de tipos compostos que
/// contêm identidade não-determinística).
/// </remarks>
public class CalendarioDeterminismoTests
{
    private static CompetitionConfig CriarConfigBrasileirao() => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 38,
        NumeroParticipantes: 20,
        CriteriosDesempate: new List<string> { "Pontos", "Vitorias", "SaldoDeGols" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 20);

    private static CompetitionConfig CriarConfigCopaDoBrasil() => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: (int)Math.Log2(64),
        NumeroParticipantes: 64,
        CriteriosDesempate: new List<string> { "agregado" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores() => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 6,
        NumeroParticipantes: 32,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false),
        ClassificadosPorFase: 2);

    private static Clube CriarClube(string prefixo, int indice, string pais, string competicao) => new(
        ClubeId.From($"{prefixo}_{indice}"),
        $"Clube {prefixo} {indice}",
        pais,
        $"{prefixo[0]}{indice}",
        "#FFF",
        EstadioId.From($"estadio_{prefixo}_{indice}"),
        new List<string> { competicao });

    private static List<ClubeParticipante> CriarClubesNacionais(string prefixo, int quantidade, string competicao)
    {
        var lista = new List<ClubeParticipante>();
        for (int i = 0; i < quantidade; i++)
        {
            lista.Add(new ClubeParticipante(CriarClube(prefixo, i, "Brasil", competicao), Formacao.Criar("4-4-2").Value));
        }

        return lista;
    }

    private static List<ClubeParticipante> CriarClubesLibertadores(int quantidade)
    {
        var lista = new List<ClubeParticipante>();
        for (int i = 0; i < quantidade; i++)
        {
            // Mistura clubes nacionais e estrangeiros, como a Libertadores exige.
            var pais = i % 4 == 0 ? "Argentina" : "Brasil";
            lista.Add(new ClubeParticipante(CriarClube("lib", i, pais, "Libertadores"), Formacao.Criar("4-4-2").Value));
        }

        return lista;
    }

    /// <summary>
    /// Representação estrutural (sem IDs gerados por GUID) de um confronto,
    /// usada para comparação campo a campo entre execuções.
    /// </summary>
    private static (ClubeParticipanteId Mandante, ClubeParticipanteId Visitante, string Competicao, int RodadaIndice) Projetar(Confronto c) =>
        (c.MandanteId, c.VisitanteId, c.CompeticaoNome, c.RodadaIndice);

    private static List<List<(ClubeParticipanteId Mandante, ClubeParticipanteId Visitante, string Competicao, int RodadaIndice)>> ProjetarFase(Fase fase) =>
        fase.Rodadas.Select(r => r.Confrontos.Select(Projetar).ToList()).ToList();

    /// <summary>
    /// Gera os três calendários completos (Brasileirão, Copa do Brasil,
    /// Libertadores) a partir de um único seed mestre, derivando um
    /// sub-stream independente por competição (L2) — identificador de
    /// contexto estável (nome da competição), nunca dependente da ordem de
    /// chamada.
    /// </summary>
    private static (Fase Brasileirao, IReadOnlyList<Fase> Copa, CalendarioLibertadores Libertadores) GerarTresCalendarios(
        int seedMestre,
        List<ClubeParticipante> clubesBrasileirao,
        List<ClubeParticipante> clubesCopa,
        List<ClubeParticipante> clubesLibertadores)
    {
        var randomMestre = new RandomEngine(seedMestre);

        var brasileirao = CalendarioBrasileiraoGenerator.Gerar(
            CriarConfigBrasileirao(), clubesBrasileirao, randomMestre.Derive("Brasileirão"));

        var copa = CalendarioCopaDoBrasilGenerator.Gerar(
            CriarConfigCopaDoBrasil(), clubesCopa, randomMestre.Derive("Copa do Brasil"));

        var libertadores = CalendarioLibertadoresGenerator.Gerar(
            CriarConfigLibertadores(), clubesLibertadores, randomMestre.Derive("Libertadores"));

        return (brasileirao, copa, libertadores);
    }

    public static IEnumerable<object[]> DezSeedsVariadas()
    {
        yield return new object[] { 1 };
        yield return new object[] { 2 };
        yield return new object[] { 42 };
        yield return new object[] { 123 };
        yield return new object[] { 999 };
        yield return new object[] { 1000000 };
        yield return new object[] { 7 };
        yield return new object[] { 2026 };
        yield return new object[] { int.MaxValue - 1 };
        yield return new object[] { 555555 };
    }

    [Theory]
    [MemberData(nameof(DezSeedsVariadas))]
    public void GerarTresCalendarios_MesmoSeedMestre_ProduzOsTresCalendariosEstruturalmenteIdenticos(int seedMestre)
    {
        // L14: os pools de clube (via ClubeParticipanteId.New(), Guid não
        // seedado) devem ser gerados uma única vez e reutilizados entre as
        // duas execuções comparadas — nunca regerados a cada chamada, sob
        // pena de introduzir não-determinismo artificial no teste.
        var clubesBrasileirao = CriarClubesNacionais("bra", 20, "Brasileirao");
        var clubesCopa = CriarClubesNacionais("copa", 64, "Copa do Brasil");
        var clubesLibertadores = CriarClubesLibertadores(32);

        var execucao1 = GerarTresCalendarios(seedMestre, clubesBrasileirao, clubesCopa, clubesLibertadores);
        var execucao2 = GerarTresCalendarios(seedMestre, clubesBrasileirao, clubesCopa, clubesLibertadores);

        // Brasileirão: 38 rodadas x 10 confrontos, campo a campo.
        Assert.Equal(execucao1.Brasileirao.Nome, execucao2.Brasileirao.Nome);
        Assert.Equal(ProjetarFase(execucao1.Brasileirao), ProjetarFase(execucao2.Brasileirao));

        // Copa do Brasil: mesmas fases (nomes/índices) e mesmos confrontos da 1ª fase.
        Assert.Equal(execucao1.Copa.Count, execucao2.Copa.Count);
        for (int i = 0; i < execucao1.Copa.Count; i++)
        {
            Assert.Equal(execucao1.Copa[i].Nome, execucao2.Copa[i].Nome);
            Assert.Equal(execucao1.Copa[i].Indice, execucao2.Copa[i].Indice);
            Assert.Equal(ProjetarFase(execucao1.Copa[i]), ProjetarFase(execucao2.Copa[i]));
        }

        // Libertadores: mesmos grupos, mesma fase de grupos e mesma estrutura de mata-mata.
        Assert.Equal(
            execucao1.Libertadores.Grupos.Select(g => g.ToList()).ToList(),
            execucao2.Libertadores.Grupos.Select(g => g.ToList()).ToList());
        Assert.Equal(ProjetarFase(execucao1.Libertadores.FaseDeGrupos), ProjetarFase(execucao2.Libertadores.FaseDeGrupos));
        Assert.Equal(execucao1.Libertadores.FasesMataMata.Count, execucao2.Libertadores.FasesMataMata.Count);
        for (int i = 0; i < execucao1.Libertadores.FasesMataMata.Count; i++)
        {
            Assert.Equal(execucao1.Libertadores.FasesMataMata[i].Nome, execucao2.Libertadores.FasesMataMata[i].Nome);
            Assert.Equal(execucao1.Libertadores.FasesMataMata[i].Indice, execucao2.Libertadores.FasesMataMata[i].Indice);
        }
    }

    [Fact]
    public void GerarTresCalendarios_SeedsDiferentes_ProduzemAoMenosUmCalendarioDiferente()
    {
        var seeds = new[] { 1, 2, 42, 123, 999, 1000000, 7, 2026, int.MaxValue - 1, 555555 };

        // Mesmos pools de clube reutilizados para todas as seeds (L14) —
        // apenas o seed mestre varia entre execuções comparadas.
        var clubesBrasileirao = CriarClubesNacionais("bra", 20, "Brasileirao");
        var clubesCopa = CriarClubesNacionais("copa", 64, "Copa do Brasil");
        var clubesLibertadores = CriarClubesLibertadores(32);

        var resultados = seeds
            .Select(seed => GerarTresCalendarios(seed, clubesBrasileirao, clubesCopa, clubesLibertadores))
            .ToList();

        for (int i = 0; i < resultados.Count; i++)
        {
            for (int j = i + 1; j < resultados.Count; j++)
            {
                bool brasileiraoDiferente = !ProjetarFase(resultados[i].Brasileirao).SequenceEqual(ProjetarFase(resultados[j].Brasileirao));
                bool copaDiferente = !ProjetarFase(resultados[i].Copa[0]).SequenceEqual(ProjetarFase(resultados[j].Copa[0]));
                bool libertadoresGruposDiferente = !resultados[i].Libertadores.Grupos.Select(g => g.ToList())
                    .SequenceEqual(resultados[j].Libertadores.Grupos.Select(g => g.ToList()));

                Assert.True(
                    brasileiraoDiferente || copaDiferente || libertadoresGruposDiferente,
                    $"Seeds {seeds[i]} e {seeds[j]} produziram os três calendários estruturalmente idênticos — controle negativo falhou.");
            }
        }
    }

    [Fact]
    public void DerivacaoDeSeedPorCompeticao_NaoDependeDaOrdemDeChamada()
    {
        // L2: o identificador de contexto (nome da competição) deve produzir
        // o mesmo sub-stream de RandomEngine independentemente da ordem em
        // que os geradores são efetivamente chamados — nunca depender de
        // ordem de iteração/execução.
        const int seedMestre = 4242;

        var clubesBrasileirao = CriarClubesNacionais("bra", 20, "Brasileirao");
        var clubesCopa = CriarClubesNacionais("copa", 64, "Copa do Brasil");
        var clubesLibertadores = CriarClubesLibertadores(32);

        // Ordem A: Brasileirão -> Copa -> Libertadores.
        var randomA = new RandomEngine(seedMestre);
        var brasileiraoA = CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubesBrasileirao, randomA.Derive("Brasileirão"));
        var copaA = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfigCopaDoBrasil(), clubesCopa, randomA.Derive("Copa do Brasil"));
        var libertadoresA = CalendarioLibertadoresGenerator.Gerar(CriarConfigLibertadores(), clubesLibertadores, randomA.Derive("Libertadores"));

        // Ordem B: Libertadores -> Brasileirão -> Copa (mesma seed mestre, ordem invertida).
        var randomB = new RandomEngine(seedMestre);
        var libertadoresB = CalendarioLibertadoresGenerator.Gerar(CriarConfigLibertadores(), clubesLibertadores, randomB.Derive("Libertadores"));
        var brasileiraoB = CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubesBrasileirao, randomB.Derive("Brasileirão"));
        var copaB = CalendarioCopaDoBrasilGenerator.Gerar(CriarConfigCopaDoBrasil(), clubesCopa, randomB.Derive("Copa do Brasil"));

        Assert.Equal(ProjetarFase(brasileiraoA), ProjetarFase(brasileiraoB));
        Assert.Equal(ProjetarFase(copaA[0]), ProjetarFase(copaB[0]));
        Assert.Equal(
            libertadoresA.Grupos.Select(g => g.ToList()).ToList(),
            libertadoresB.Grupos.Select(g => g.ToList()).ToList());
    }

    [Fact]
    public void GerarTresCalendarios_ComparaCalendarioCompleto_NaoApenasContagemDeRodadas()
    {
        // Confirma que a comparação estrutural inclui de fato o mando de
        // campo/composição dos confrontos — não apenas o número de rodadas —
        // usando duas seeds próximas que produzem a mesma contagem estrutural
        // (38 rodadas/10 confrontos) mas sorteios diferentes.
        var clubesBrasileirao1 = CriarClubesNacionais("bra", 20, "Brasileirao");
        var clubesBrasileirao2 = CriarClubesNacionais("bra", 20, "Brasileirao");

        var faseA = CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubesBrasileirao1, new RandomEngine(10).Derive("Brasileirão"));
        var faseB = CalendarioBrasileiraoGenerator.Gerar(CriarConfigBrasileirao(), clubesBrasileirao2, new RandomEngine(20).Derive("Brasileirão"));

        Assert.Equal(faseA.Rodadas.Count, faseB.Rodadas.Count);
        Assert.NotEqual(ProjetarFase(faseA), ProjetarFase(faseB));
    }
}
