using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftPoolTrackerTests
{
    private static Clube CriarClube(string id, string nome = "Clube")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            "Brasil",
            "XXX",
            "#FFF",
            EstadioId.From($"estadio_{id}"),
            new List<string> { "Brasileirao" }
        );
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem
        );
    }

    private static ClubeParticipante CriarParticipante(Clube clube)
    {
        return new ClubeParticipante(clube, Formacao.Criar("4-4-2").Value);
    }

    private static DraftPool CriarPoolComJogadores(Clube clube, int quantidade)
    {
        var jogadores = Enumerable.Range(0, quantidade)
            .Select(i => CriarJogador(
                $"tracker_{i}", $"Jogador {i}", Posicao.Goleiro, clube.Id))
            .ToList();

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        return DraftPool.Criar(participantes, jogadores);
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void CriarTracker_PoolNulo_LancaArgumentNull()
    {
        var ex = Assert.Throws<ArgumentNullException>(
            () => new DraftPoolTracker(null!)
        );
        Assert.Contains("pool", ex.Message);
    }

    [Fact]
    public void Selecionar_JogadorDisponivel_MarcaComSelecionado()
    {
        var clube = CriarClube("cTracker", "Tracker");
        var pool = CriarPoolComJogadores(clube, 5);
        var tracker = new DraftPoolTracker(pool);

        var jogador = pool.Jogadores[0];
        var result = tracker.Selecionar(jogador.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal(jogador.Id, result.Value.Id);
        Assert.False(tracker.EstaDisponivel(jogador.Id));
    }

    [Fact]
    public void Selecionar_JogadorJaSelecionado_RetornaFailure()
    {
        var clube = CriarClube("cTracker2", "Tracker");
        var pool = CriarPoolComJogadores(clube, 5);
        var tracker = new DraftPoolTracker(pool);

        var jogador = pool.Jogadores[0];
        tracker.Selecionar(jogador.Id);
        var result = tracker.Selecionar(jogador.Id);

        Assert.True(result.IsFailure);
        Assert.Equal("JOGADOR_JA_SELECIONADO", result.Error.Code);
    }

    [Fact]
    public void Selecionar_JogadorInexistenteNoPool_RetornaFailure()
    {
        var clube = CriarClube("cTracker3", "Tracker");
        var pool = CriarPoolComJogadores(clube, 3);
        var tracker = new DraftPoolTracker(pool);

        var idInexistente = JogadorId.From("nao_existe");
        var result = tracker.Selecionar(idInexistente);

        Assert.True(result.IsFailure);
        Assert.Equal("JOGADOR_NAO_ENCONTRADO", result.Error.Code);
    }

    [Fact]
    public void Disponiveis_ContagemCorreta()
    {
        var clube = CriarClube("cTracker4", "Tracker");
        var pool = CriarPoolComJogadores(clube, 10);
        var tracker = new DraftPoolTracker(pool);

        Assert.Equal(10, tracker.Disponiveis);

        tracker.Selecionar(pool.Jogadores[0].Id);
        Assert.Equal(9, tracker.Disponiveis);

        tracker.Selecionar(pool.Jogadores[1].Id);
        Assert.Equal(8, tracker.Disponiveis);
    }

    [Fact]
    public void EstaDisponivel_JogadorNaoSelecionado_RetornaTrue()
    {
        var clube = CriarClube("cTracker5", "Tracker");
        var pool = CriarPoolComJogadores(clube, 3);
        var tracker = new DraftPoolTracker(pool);

        Assert.True(tracker.EstaDisponivel(pool.Jogadores[0].Id));
        Assert.True(tracker.EstaDisponivel(pool.Jogadores[1].Id));
        Assert.True(tracker.EstaDisponivel(pool.Jogadores[2].Id));
    }

    [Fact]
    public void EstaDisponivel_JogadorSelecionado_RetornaFalse()
    {
        var clube = CriarClube("cTracker6", "Tracker");
        var pool = CriarPoolComJogadores(clube, 3);
        var tracker = new DraftPoolTracker(pool);

        tracker.Selecionar(pool.Jogadores[0].Id);

        Assert.False(tracker.EstaDisponivel(pool.Jogadores[0].Id));
        Assert.True(tracker.EstaDisponivel(pool.Jogadores[1].Id));
    }
}
