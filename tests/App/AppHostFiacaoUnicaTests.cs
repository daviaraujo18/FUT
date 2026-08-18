using FutSimulator.App;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Correção pós-Bug Finder BF9-13 — regressão: <see cref="CompositionRoot.Build(WorldData, int)"/>
/// deve ser a ÚNICA fonte de <see cref="IEventBus"/>/<see cref="Stats.EstatisticaAggregator"/>/
/// <see cref="Debug.DebugInspector"/> do <see cref="AppHost"/> resultante, e o
/// <see cref="SeasonLoopOrquestrador"/> exposto por ele (inclusive através de
/// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>, RF-01) deve SEMPRE
/// reutilizar essas mesmas instâncias — nunca criar um conjunto próprio
/// desconectado do host, que deixaria <c>AppHost.EstatisticaAggregator</c>/
/// <c>EventBus</c>/<c>InspectorDebug</c> sempre vazios no fluxo real (achado
/// original: rodada 3 do Bug Finder, 2026-08-15).
/// </summary>
public class AppHostFiacaoUnicaTests
{
    private static Clube CriarClube(string id, string nome)
    {
        return new Clube(ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
            EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem);
    }

    private static CompetitionConfig CriarConfigBrasileirao(int numeroParticipantes) => new(
        Nome: "Brasileirão",
        Formato: FormatoCompeticao.PontosCorridos,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigCopaDoBrasil(int numeroParticipantes) => new(
        Nome: "Copa do Brasil",
        Formato: FormatoCompeticao.MataMataPuro,
        NumeroRodadas: 1,
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: 0);

    private static CompetitionConfig CriarConfigLibertadores(int numeroParticipantes, int tamanhoGrupo, int classificadosPorFase) => new(
        Nome: "Libertadores",
        Formato: FormatoCompeticao.GruposMaisMatamate,
        NumeroRodadas: 2 * (tamanhoGrupo - 1),
        NumeroParticipantes: numeroParticipantes,
        CriteriosDesempate: new List<string> { "vitorias", "saldoDeGols", "golsPro" },
        KnockoutRules: new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: false, MinutosProrrogacao: 1),
        ClassificadosPorFase: classificadosPorFase);

    private static (IReadOnlyList<Clube> ClubesBase, IReadOnlyList<Jogador> Jogadores) CriarMundoParaDraft(int numeroDeClubes)
    {
        var clubes = Enumerable.Range(0, numeroDeClubes)
            .Select(i => CriarClube($"c{i:D3}", $"Clube {i}"))
            .ToList();

        var jogadores = new List<Jogador>();
        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                jogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubes[i % clubes.Count].Id));
                jogadorIdx++;
            }
        }

        return (clubes, jogadores);
    }

    private static TorneiosParticipantes MontarTorneios(IReadOnlyList<ClubeParticipante> clubesComElenco)
    {
        return new TorneiosParticipantes(
            CriarConfigBrasileirao(4), clubesComElenco.Take(4).ToList(),
            CriarConfigCopaDoBrasil(4), clubesComElenco.Skip(4).Take(4).ToList(),
            CriarConfigLibertadores(4, tamanhoGrupo: 4, classificadosPorFase: 2), clubesComElenco.Skip(8).Take(4).ToList());
    }

    /// <summary>
    /// CA1 do BF9-13 — <see cref="AppHost"/> monta um <see cref="SeasonLoopOrquestrador"/>
    /// que, ao rodar uma temporada via <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>,
    /// deixa <c>AppHost.EventBus</c>/<c>EstatisticaAggregator</c>/<c>InspectorDebug</c>
    /// refletindo dados reais da execução — nunca um acumulador vazio/desconectado.
    /// </summary>
    [Fact]
    public void AppHost_AposIniciarNovaTemporadaPeloSeasonLoopOrquestradorDoHost_ExpoeEstatisticasReais()
    {
        var (clubesBase, jogadores) = CriarMundoParaDraft(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        var appHost = CompositionRoot.Build(FixturesDeTeste.ValidPaths, seed: 999);

        // Sanity check: antes de qualquer execução, o EventBus do host já é o
        // mesmo do orquestrador (nenhum conjunto paralelo).
        Assert.Same(appHost.EventBus, appHost.SeasonLoopOrquestrador.EventBus);
        Assert.Same(appHost.EstatisticaAggregator, appHost.SeasonLoopOrquestrador.EstatisticaAggregator);
        Assert.Same(appHost.InspectorDebug, appHost.SeasonLoopOrquestrador.InspectorDebug);
        Assert.Empty(appHost.EstatisticaAggregator.EventosAcumulados);

        var resultado = appHost.SeasonLoopOrquestrador.IniciarNovaTemporada(
            2024, clubesBase, formacao, jogadores, MontarTorneios);

        Assert.Equal(SeasonState.Encerrada, resultado.Temporada.Estado);
        Assert.True(resultado.Calendario.TemporadaCompleta);

        // BF9-13: o conjunto exposto por AppHost é SEMPRE o conjunto corrente
        // do SeasonLoopOrquestrador — mesmo após IniciarNovaTemporada
        // substituí-lo por instâncias frescas (RF-01/CA2), continuam a ser a
        // MESMA instância (nunca um par paralelo desconectado).
        Assert.Same(appHost.EventBus, appHost.SeasonLoopOrquestrador.EventBus);
        Assert.Same(appHost.EstatisticaAggregator, appHost.SeasonLoopOrquestrador.EstatisticaAggregator);
        Assert.Same(appHost.InspectorDebug, appHost.SeasonLoopOrquestrador.InspectorDebug);
        Assert.Same(appHost.EventBus, resultado.EventBus);
        Assert.Same(appHost.EstatisticaAggregator, resultado.EstatisticaAggregator);
        Assert.Same(appHost.InspectorDebug, resultado.InspectorDebug);

        // Dados reais da execução, não um acumulador vazio.
        Assert.NotEmpty(appHost.EstatisticaAggregator.EventosAcumulados);
        Assert.NotEmpty(resultado.Resumo.RankingJogadores.Artilharia);
        Assert.NotNull(resultado.Resumo.CampeaoCopaDoBrasil);
        Assert.NotNull(resultado.Resumo.CampeaoLibertadores);
    }

    /// <summary>
    /// Mesma garantia da Tarefa 8.1 (Build assinando o agregador desde o
    /// início da temporada), agora explicitando que o agregador acessível via
    /// <c>AppHost.EstatisticaAggregator</c> é o MESMO que
    /// <c>SeasonLoopOrquestrador.ExecutarTemporadaCompleta</c> (fluxo direto,
    /// sem passar por <c>IniciarNovaTemporada</c>) alimenta quando chamado
    /// com o bus do próprio host.
    /// </summary>
    [Fact]
    public void AppHost_EventBusEAgregadorSaoAMesmaInstanciaDesdeOBuild_SemConjuntoParalelo()
    {
        var appHost = CompositionRoot.Build(FixturesDeTeste.ValidPaths, seed: 42);

        Assert.Same(appHost.EventBus, appHost.SeasonLoopOrquestrador.EventBus);
        Assert.Same(appHost.EstatisticaAggregator, appHost.SeasonLoopOrquestrador.EstatisticaAggregator);
        Assert.Same(appHost.InspectorDebug, appHost.SeasonLoopOrquestrador.InspectorDebug);
    }

    /// <summary>
    /// Correção pós-code-review da Sprint 9 (achado 🔴, parte 2 — armadilha
    /// de assinante órfão): documenta e comprova o cenário adversarial
    /// explicitamente sinalizado no achado — um consumidor que capture
    /// <c>AppHost.EventBus</c>/<c>SeasonLoopOrquestrador.EventBus</c> ANTES
    /// de uma rejogabilidade (<see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>)
    /// e assine um handler diretamente naquela instância fica "preso" ao bus
    /// órfão da temporada anterior — nenhum evento da nova temporada chega a
    /// esse handler, silenciosamente (nenhuma exceção, nenhum aviso em
    /// tempo de execução). Este é o comportamento ESPERADO e documentado
    /// (ver <see cref="SeasonLoopOrquestrador.EventBus"/>), não um bug: a
    /// propriedade é REATRIBUÍDA a cada nova temporada (CA2 — nenhum
    /// vazamento de estado), então qualquer assinante de vida longa deve
    /// reler <c>EventBus</c> e re-assinar após cada
    /// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/>. Consumidor
    /// da Sprint 10 (<c>Presentation.Text</c>): leia esta regressão antes de
    /// assinar o bus uma única vez no boot da aplicação.
    /// </summary>
    [Fact]
    public void EventBus_HandlerAssinadoAntesDeIniciarNovaTemporada_NaoRecebeEventosDaNovaTemporada()
    {
        var (clubesBase, jogadores) = CriarMundoParaDraft(12);
        var formacao = Formacao.Criar("4-4-2").Value;

        var appHost = CompositionRoot.Build(FixturesDeTeste.ValidPaths, seed: 777);

        var busAntigo = appHost.EventBus;
        int eventosRecebidosPeloAssinanteAntigo = 0;
        busAntigo.Subscribe<EventoDePartida>(_ => eventosRecebidosPeloAssinanteAntigo++);

        appHost.SeasonLoopOrquestrador.IniciarNovaTemporada(
            2024, clubesBase, formacao, jogadores, MontarTorneios);

        // O bus corrente do host mudou (instância nova, RF-01/CA2) — o
        // assinante antigo aponta para uma instância diferente da atual.
        Assert.NotSame(busAntigo, appHost.EventBus);

        // A nova temporada gerou eventos reais (log não vazio), mas NENHUM
        // chegou ao assinante que ficou preso ao bus órfão da temporada
        // anterior — armadilha documentada, não um bug silencioso oculto.
        Assert.NotEmpty(appHost.EstatisticaAggregator.EventosAcumulados);
        Assert.Equal(0, eventosRecebidosPeloAssinanteAntigo);

        // Mitigação esperada: um assinante que releia AppHost.EventBus DEPOIS
        // da rejogabilidade (em vez de reaproveitar a referência antiga)
        // aponta para a mesma instância corrente do orquestrador — nunca
        // órfã em relação ao estado observável agora.
        Assert.Same(appHost.EventBus, appHost.SeasonLoopOrquestrador.EventBus);
    }
}

/// <summary>
/// Caminhos de fixture reais compartilhados pelos testes de <c>CompositionRoot</c>
/// (mesmo padrão de <see cref="CompositionRootTests"/>, extraído para reuso).
/// </summary>
internal static class FixturesDeTeste
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    public static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));
}
