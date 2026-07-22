using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftPoolTests
{
    private static Clube CriarClube(string id, string nome = "Clube", string pais = "Brasil")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            pais,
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
        return new ClubeParticipante(clube, new Formacao("4-4-2"));
    }

    // ──────────────────────────────
    // Testes de montagem do pool
    // ──────────────────────────────

    [Fact]
    public void CriarPool_ComClubesParticipantes_IncluiApenasJogadoresDessesClubes()
    {
        var clubeA = CriarClube("cA", "Clube A");
        var clubeB = CriarClube("cB", "Clube B");
        var clubeC = CriarClube("cC", "Clube C");

        var jogadorA = CriarJogador("jA", "Jogador A", Posicao.Goleiro, clubeA.Id);
        var jogadorB = CriarJogador("jB", "Jogador B", Posicao.Zagueiro, clubeB.Id);
        var jogadorC = CriarJogador("jC", "Jogador C", Posicao.Meia, clubeC.Id);

        var participantes = new List<ClubeParticipante>
        {
            CriarParticipante(clubeA),
            CriarParticipante(clubeB),
        };

        var todosJogadores = new List<Jogador> { jogadorA, jogadorB, jogadorC };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        Assert.Contains(pool.Jogadores, j => j.Id == jogadorA.Id);
        Assert.Contains(pool.Jogadores, j => j.Id == jogadorB.Id);
        Assert.DoesNotContain(pool.Jogadores, j => j.Id == jogadorC.Id);
    }

    [Fact]
    public void CriarPool_ListaPlana_SemRepeticao()
    {
        var clube = CriarClube("cU", "Unico");
        var jogador = CriarJogador("jU", "Jogador Unico", Posicao.Goleiro, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { jogador, jogador }; // mesmo jogador duas vezes

        var pool = DraftPool.Criar(participantes, todosJogadores);

        Assert.Single(pool.Jogadores);
        Assert.Equal(jogador.Id, pool.Jogadores[0].Id);
    }

    [Fact]
    public void CriarPool_PreservaClubeOrigem()
    {
        var clube = CriarClube("cX", "Clube X");
        var jogador = CriarJogador("jX", "Jogador X", Posicao.VolanteDefensivo, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { jogador };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        var jogadorNoPool = pool.Jogadores.Single();
        Assert.Equal(clube.Id, jogadorNoPool.ClubeOrigem);
    }

    [Fact]
    public void CriarPool_JogadorSemClube_Excluido()
    {
        var clube = CriarClube("cV", "Clube V");
        var clubeIdVazio = ClubeId.From(Guid.Empty.ToString());

        var jogadorComClube = CriarJogador("jV1", "Com Clube", Posicao.Goleiro, clube.Id);
        var jogadorSemClube = CriarJogador("jV2", "Sem Clube", Posicao.Zagueiro, clubeIdVazio);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { jogadorComClube, jogadorSemClube };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        Assert.Contains(pool.Jogadores, j => j.Id == jogadorComClube.Id);
        Assert.DoesNotContain(pool.Jogadores, j => j.Id == jogadorSemClube.Id);
    }

    [Fact]
    public void CriarPool_ComMultiplosJogadoresPorClube_PoolContemTodos()
    {
        var clube = CriarClube("cM", "Multiplo");
        var jogadores = Enumerable.Range(1, 5)
            .Select(i => CriarJogador($"jM{i}", $"Jogador {i}", Posicao.Meia, clube.Id))
            .ToList();

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };

        var pool = DraftPool.Criar(participantes, jogadores);

        Assert.Equal(5, pool.Jogadores.Count);
    }

    // ──────────────────────────────
    // Testes de imutabilidade
    // ──────────────────────────────

    [Fact]
    public void CriarPool_PoolImutavel_NaoPodeSerAlterado()
    {
        var clube = CriarClube("cI", "Imutavel");
        var jogador = CriarJogador("jI", "Jogador I", Posicao.PontaDireita, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { jogador };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        // IReadOnlyList não expõe Add/Remove, mas verifica que é congelado
        Assert.IsAssignableFrom<IReadOnlyList<Jogador>>(pool.Jogadores);

        var exception = Record.Exception(() =>
        {
            if (pool.Jogadores is IList<Jogador> writableList)
                writableList.Add(jogador);
        });

        // A lista deve ser somente leitura — qualquer tentativa de escrita lança NotSupportedException
        if (pool.Jogadores is IList<Jogador> list)
            Assert.Throws<NotSupportedException>(() => list.Add(jogador));
    }

    // ──────────────────────────────
    // Testes de agrupamento por posição
    // ──────────────────────────────

    [Fact]
    public void AgruparPorPosicao_AgrupaCorretamente()
    {
        var clube = CriarClube("cG", "Grupo");
        var goleiro = CriarJogador("jG1", "Goleiro", Posicao.Goleiro, clube.Id);
        var zagueiro = CriarJogador("jG2", "Zagueiro", Posicao.Zagueiro, clube.Id);
        var meia = CriarJogador("jG3", "Meia", Posicao.Meia, clube.Id);
        var outroMeia = CriarJogador("jG4", "Outro Meia", Posicao.Meia, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { goleiro, zagueiro, meia, outroMeia };

        var pool = DraftPool.Criar(participantes, todosJogadores);
        var porPosicao = pool.AgruparPorPosicao();

        Assert.Equal(3, porPosicao.Count);
        Assert.Single(porPosicao[Posicao.Goleiro]);
        Assert.Single(porPosicao[Posicao.Zagueiro]);
        Assert.Equal(2, porPosicao[Posicao.Meia].Count);
    }

    [Fact]
    public void ObterPorPosicao_RetornaJogadoresDaPosicao()
    {
        var clube = CriarClube("cO", "Obter");
        var goleiro = CriarJogador("jO1", "Goleiro", Posicao.Goleiro, clube.Id);
        var zagueiro = CriarJogador("jO2", "Zagueiro", Posicao.Zagueiro, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { goleiro, zagueiro };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        var goleiros = pool.ObterPorPosicao(Posicao.Goleiro);
        var zagueiros = pool.ObterPorPosicao(Posicao.Zagueiro);
        var laterais = pool.ObterPorPosicao(Posicao.LateralDireito);

        Assert.Single(goleiros);
        Assert.Equal(goleiro.Id, goleiros[0].Id);
        Assert.Single(zagueiros);
        Assert.Equal(zagueiro.Id, zagueiros[0].Id);
        Assert.Empty(laterais);
    }

    [Fact]
    public void AgruparPorPosicao_DicionarioImutavel_NaoPodeSerAlterado()
    {
        var clube = CriarClube("cD", "Dict");
        var jogador = CriarJogador("jD", "Jogador D", Posicao.CentroAvante, clube.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clube) };
        var todosJogadores = new List<Jogador> { jogador };

        var pool = DraftPool.Criar(participantes, todosJogadores);
        var porPosicao = pool.AgruparPorPosicao();

        // O dicionário retornado é um IReadOnlyDictionary — não deve permitir escrita
        Assert.Throws<NotSupportedException>(() =>
        {
            if (porPosicao is IDictionary<Posicao, IReadOnlyList<Jogador>> dict)
                dict.Add(Posicao.Goleiro, Array.Empty<Jogador>());
        });
    }

    // ──────────────────────────────
    // Testes de validação de argumentos
    // ──────────────────────────────

    [Fact]
    public void CriarPool_ClubesParticipantesNulos_LancaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(
            () => DraftPool.Criar(null!, new List<Jogador>())
        );
        Assert.Contains("clubesParticipantes", ex.Message);
    }

    [Fact]
    public void CriarPool_TodosJogadoresNulos_LancaArgumentNullException()
    {
        var participantes = new List<ClubeParticipante>
        {
            CriarParticipante(CriarClube("cN", "Clube N")),
        };

        var ex = Assert.Throws<ArgumentNullException>(
            () => DraftPool.Criar(participantes, null!)
        );
        Assert.Contains("todosJogadores", ex.Message);
    }

    [Fact]
    public void CriarPool_SemClubesParticipantes_LancaArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => DraftPool.Criar(new List<ClubeParticipante>(), new List<Jogador>())
        );
        Assert.Contains("clubesParticipantes", ex.Message);
    }

    // ──────────────────────────────
    // Teste de integridade: pool vazio quando não há jogadores dos clubes
    // ──────────────────────────────

    [Fact]
    public void CriarPool_NenhumJogadorDosClubesParticipantes_PoolVazio()
    {
        var clubeParticipante = CriarClube("cP", "Participante");
        var clubeNaoParticipante = CriarClube("cNP", "Nao Participante");

        var jogador = CriarJogador("jNP", "Jogador NP", Posicao.Meia, clubeNaoParticipante.Id);

        var participantes = new List<ClubeParticipante> { CriarParticipante(clubeParticipante) };
        var todosJogadores = new List<Jogador> { jogador };

        var pool = DraftPool.Criar(participantes, todosJogadores);

        Assert.Empty(pool.Jogadores);
    }

    // ──────────────────────────────
    // Testes de integração com dados reais (via fixtures)
    // ──────────────────────────────

    [Fact]
    public void CriarPool_ComDadosDasFixtures_IncluiApenasParticipantes()
    {
        // Usa dados similares aos das fixtures: 22 clubes + jogadores de todos eles
        var clubes = new List<Clube>
        {
            CriarClube("c001", "Flamengo"),
            CriarClube("c002", "Palmeiras"),
            CriarClube("c003", "Santos"),
            CriarClube("c021", "River Plate", "Argentina"),
            CriarClube("c022", "Boca Juniors", "Argentina"),
            CriarClube("c099", "NaoParticipante"),
        };

        var jogadores = new List<Jogador>();
        foreach (var clube in clubes)
        {
            jogadores.Add(CriarJogador(
                $"j_{clube.Id}_1",
                $"Jogador {clube.Nome} 1",
                Posicao.Goleiro,
                clube.Id
            ));
            jogadores.Add(CriarJogador(
                $"j_{clube.Id}_2",
                $"Jogador {clube.Nome} 2",
                Posicao.Zagueiro,
                clube.Id
            ));
        }

        // Participam: Flamengo, Palmeiras, Santos, River Plate, Boca Juniors
        var participantes = new List<ClubeParticipante>
        {
            CriarParticipante(clubes[0]), // Flamengo
            CriarParticipante(clubes[1]), // Palmeiras
            CriarParticipante(clubes[2]), // Santos
            CriarParticipante(clubes[3]), // River Plate
            CriarParticipante(clubes[4]), // Boca Juniors
        };

        var pool = DraftPool.Criar(participantes, jogadores);

        // 5 clubes participantes × 2 jogadores cada = 10 jogadores
        Assert.Equal(10, pool.Jogadores.Count);

        // Jogadores do clube não participante (c099) não devem estar no pool
        Assert.DoesNotContain(pool.Jogadores, j => j.ClubeOrigem == clubes[5].Id);
    }
}
