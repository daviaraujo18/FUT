using FutSimulator.App;
using FutSimulator.Core;
using FutSimulator.DataLoader;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.3 — laço interativo real do <c>Presentation.Text</c>
/// (<see cref="SeasonLoopConsole"/>): primeiro consumidor de produção que
/// efetivamente pausa entre rodadas (RF-07/RF-23/NFR-08), reaproveitando
/// <see cref="SeasonLoopOrquestrador.ExecutarProximoPasso"/> (Tarefa 10.1) e
/// <see cref="CompositionRoot.Salvar"/>/<see cref="CompositionRoot.CarregarERetomar"/>
/// (Tarefa 10.2) — nenhuma lógica de progressão/persistência reimplementada
/// aqui, apenas o laço de menu.
/// </summary>
public class SeasonLoopConsoleTests
{
    private static readonly string FixturesDir =
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures");

    private static WorldDataPaths ValidPaths => new(
        Path.Combine(FixturesDir, "clubes.json"),
        Path.Combine(FixturesDir, "jogadores.json"),
        Path.Combine(FixturesDir, "estadios.json"),
        Path.Combine(FixturesDir, "competition_configs.json"));

    // ──────────────────────────────
    // Fixture — mesmo padrão de tests/App/CompositionRootSaveLoadTests.cs
    // (Tarefa 10.2): 4 clubes por torneio, três CompetitionConfig derivadas
    // das configs REAIS do WorldData carregado do disco (via `with`, apenas
    // reduzindo NumeroParticipantes/NumeroRodadas) — nunca configs
    // "inventadas" à parte, mesma justificativa já documentada lá.
    // ──────────────────────────────

    private static Clube CriarClube(string id, string nome) => new(
        ClubeId.From(id), nome, "Brasil", "XXX", "#FFF",
        EstadioId.From($"estadio_{id}"), new List<string> { "Brasileirao" });

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem) => new(
        JogadorId.From(id), nome, 25, "Brasil", posicao, new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        clubeOrigem);

    private static ClubeParticipante CriarParticipanteConfigurado(string clubeId, string nome, string formacaoNome = "4-4-2")
    {
        var clube = CriarClube(clubeId, nome);
        var formacao = Formacao.Criar(formacaoNome).Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        var elenco = slots.Select((s, i) => CriarJogador($"{clubeId}_j{i:D2}", $"Jogador {clubeId} {i}", s.Posicao, clube.Id)).ToList();
        participante.PreencherElenco(elenco);

        var ids = elenco.Select(j => j.Id).ToArray();
        participante.Escalacao = Escalacao.Criar(ids.Take(11).ToArray(), ids.Skip(11).Take(9).ToArray(), ids[0]).Value;
        participante.TeamIdentity = TeamIdentity.Default;

        return participante;
    }

    private static (TorneiosParticipantes torneios, Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
        CriarFixtureTresTorneios(WorldData worldData)
    {
        var configBrasileiraoReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.PontosCorridos);
        var configCopaDoBrasilReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.MataMataPuro);
        var configLibertadoresReal = worldData.CompetitionConfigs.Single(c => c.Formato == FormatoCompeticao.GruposMaisMatamate);

        var clubesBrasileirao = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"br{i}", $"Brasileirao FC {i}")).ToList();
        var clubesCopa = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"cb{i}", $"Copa FC {i}")).ToList();
        var clubesLibertadores = Enumerable.Range(0, 4).Select(i => CriarParticipanteConfigurado($"lib{i}", $"Libertadores FC {i}")).ToList();

        var configBrasileirao = configBrasileiraoReal with { NumeroParticipantes = 4 };
        var configCopaDoBrasil = configCopaDoBrasilReal with { NumeroParticipantes = 4 };
        var configLibertadores = configLibertadoresReal with { NumeroParticipantes = 4, NumeroRodadas = 6, ClassificadosPorFase = 2 };

        var torneios = new TorneiosParticipantes(
            configBrasileirao, clubesBrasileirao,
            configCopaDoBrasil, clubesCopa,
            configLibertadores, clubesLibertadores);

        var todosOsClubes = clubesBrasileirao.Concat(clubesCopa).Concat(clubesLibertadores)
            .ToDictionary(c => c.Id, c => c);

        return (torneios, todosOsClubes);
    }

    private static (AppHost appHost, Temporada temporada, SeasonCalendario calendario, TorneiosParticipantes torneios,
        Dictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes) CriarSessaoPronta(int seed)
    {
        var appHost = CompositionRoot.Build(ValidPaths, seed);
        var (torneios, clubesParticipantes) = CriarFixtureTresTorneios(appHost.WorldData);
        var temporada = new Temporada((ulong)seed);
        Assert.True(temporada.AvancarParaEmAndamento().IsSuccess);
        var calendario = appHost.SeasonLoopOrquestrador.GerarCalendario(temporada, torneios, appHost.SeasonRandomEngine);

        return (appHost, temporada, calendario, torneios, clubesParticipantes);
    }

    /// <summary>
    /// Fila de comandos de usuário fake (mesmo padrão de stub de input do
    /// Draft, <see cref="IUserInputStub"/>): devolve os valores enfileirados,
    /// em ordem, e passa a repetir o último (por padrão "Continuar" = 0)
    /// indefinidamente quando a fila se esgota — suficiente para percorrer
    /// uma temporada inteira sem travar quando nenhum comando de saída é
    /// enfileirado.
    /// </summary>
    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _fila;
        private readonly int _valorPadrao;

        public FilaDeComandosFake(IEnumerable<int> comandos, int valorPadrao = 0)
        {
            _fila = new Queue<int>(comandos);
            _valorPadrao = valorPadrao;
        }

        public int EscolherIndice(int indiceMin, int indiceMax)
        {
            int valor = _fila.Count > 0 ? _fila.Dequeue() : _valorPadrao;
            Assert.InRange(valor, indiceMin, indiceMax - 1);
            return valor;
        }
    }

    // ──────────────────────────────
    // CA — laço simulado com fila de comandos fake percorre uma temporada
    // headless reduzida até o fim sem travar.
    // ──────────────────────────────

    [Fact]
    public void Executar_ComFilaDeComandosContinuar_PercorreTemporadaAteOFimSemTravar()
    {
        var (appHost, temporada, calendario, torneios, clubesParticipantes) = CriarSessaoPronta(seed: 7001);

        using var saida = new StringWriter();
        var console = new SeasonLoopConsole(saida, new FilaDeComandosFake(Array.Empty<int>()), caminhoDeSave: "ignorado.json");

        var resultado = console.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

        Assert.Equal(ResultadoExecucaoLoop.TemporadaCompleta, resultado);
        Assert.Equal(SeasonState.Encerrada, temporada.Estado);
        Assert.True(calendario.TemporadaCompleta);
        Assert.Contains("TEMPORADA ENCERRADA", saida.ToString());
        Assert.Contains("Rodada processada", saida.ToString());
    }

    // ──────────────────────────────
    // CA — "salvar e sair" grava um save válido, recarregável pela Tarefa
    // 10.2 (CompositionRoot.CarregarERetomar), e encerra o processo sem
    // exceção.
    // ──────────────────────────────

    [Fact]
    public void Executar_ComandoSalvarESair_GravaSaveValidoRecarregavelEEncerraSemExcecao()
    {
        var (appHost, temporada, calendario, torneios, clubesParticipantes) = CriarSessaoPronta(seed: 7002);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_loopconsole_{Guid.NewGuid():N}.json");
        try
        {
            using var saida = new StringWriter();
            // Primeiro passo resolvido -> comando 2 (SalvarESair) no primeiro menu exibido.
            var console = new SeasonLoopConsole(saida, new FilaDeComandosFake(new[] { 2 }), caminho);

            var excecao = Record.Exception(() =>
                console.Executar(appHost, temporada, calendario, torneios, clubesParticipantes));

            Assert.Null(excecao);
            Assert.True(File.Exists(caminho));

            var temporadaCarregada = CompositionRoot.CarregarERetomar(ValidPaths, caminho);
            Assert.Equal(SeasonState.EmAndamento, temporadaCarregada.Temporada.Estado);
            Assert.False(temporadaCarregada.Calendario.TemporadaCompleta);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    [Fact]
    public void Executar_ComandoSalvarESair_RetornaResultadoSalvarESair()
    {
        var (appHost, temporada, calendario, torneios, clubesParticipantes) = CriarSessaoPronta(seed: 7003);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_loopconsole_resultado_{Guid.NewGuid():N}.json");
        try
        {
            using var saida = new StringWriter();
            var console = new SeasonLoopConsole(saida, new FilaDeComandosFake(new[] { 2 }), caminho);

            var resultado = console.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

            Assert.Equal(ResultadoExecucaoLoop.SalvarESair, resultado);
            Assert.NotEqual(SeasonState.Encerrada, temporada.Estado);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // CA — "sair sem salvar" encerra sem gravar nada em disco.
    // ──────────────────────────────

    [Fact]
    public void Executar_ComandoSairSemSalvar_EncerraSemGravarNadaEmDisco()
    {
        var (appHost, temporada, calendario, torneios, clubesParticipantes) = CriarSessaoPronta(seed: 7004);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_loopconsole_naosalvo_{Guid.NewGuid():N}.json");
        Assert.False(File.Exists(caminho));

        using var saida = new StringWriter();
        // Primeiro passo resolvido -> comando 3 (SairSemSalvar) no primeiro menu exibido.
        var console = new SeasonLoopConsole(saida, new FilaDeComandosFake(new[] { 3 }), caminho);

        var resultado = console.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

        Assert.Equal(ResultadoExecucaoLoop.SairSemSalvar, resultado);
        Assert.False(File.Exists(caminho));
        Assert.NotEqual(SeasonState.Encerrada, temporada.Estado);
    }

    // ──────────────────────────────
    // CA — "salvar e continuar" grava o save mas mantém o laço em execução
    // até a temporada de fato completar.
    // ──────────────────────────────

    [Fact]
    public void Executar_ComandoSalvarEContinuar_GravaSaveEContinuaAteOFim()
    {
        var (appHost, temporada, calendario, torneios, clubesParticipantes) = CriarSessaoPronta(seed: 7005);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_loopconsole_salvarecontinuar_{Guid.NewGuid():N}.json");
        try
        {
            using var saida = new StringWriter();
            // Primeiro passo -> 1 (SalvarEContinuar); demais passos -> 0 (Continuar, valor padrão).
            var console = new SeasonLoopConsole(saida, new FilaDeComandosFake(new[] { 1 }), caminho);

            var resultado = console.Executar(appHost, temporada, calendario, torneios, clubesParticipantes);

            Assert.Equal(ResultadoExecucaoLoop.TemporadaCompleta, resultado);
            Assert.True(File.Exists(caminho));
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }
}
