using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftElencoTests
{
    // ──────────────────────────────
    // Helpers (copied from DraftOrchestratorTests)
    // ──────────────────────────────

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

    private static Jogador CriarJogadorComSecundarias(
        string id, string nome, Posicao posicao,
        IReadOnlyList<Posicao> posicoesSecundarias, ClubeId clubeOrigem)
    {
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            posicoesSecundarias.ToList(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            clubeOrigem
        );
    }

    private static ClubeParticipante CriarParticipante(Clube clube, string formacao = "4-4-2")
    {
        return new ClubeParticipante(clube, Formacao.Criar(formacao).Value);
    }

    /// <summary>
    /// Cria um cenário completo de Draft com N clubes e pool grande o suficiente
    /// (80 jogadores por posicao) para suportar o número de clubes informado.
    /// </summary>
    private static (IReadOnlyList<Clube> clubes, IReadOnlyList<ClubeParticipante> participantes, DraftPool pool)
        CriarCenarioDraft(int numeroDeClubes, string formacao = "4-4-2")
    {
        if (numeroDeClubes < 1)
            throw new ArgumentException("Deve haver pelo menos 1 clube.");

        var clubes = new List<Clube>();
        var participantes = new List<ClubeParticipante>();
        var todosJogadores = new List<Jogador>();

        for (int i = 0; i < numeroDeClubes; i++)
        {
            var clube = CriarClube($"c{i:D3}", $"Clube {i}");
            clubes.Add(clube);
            participantes.Add(CriarParticipante(clube, formacao));
        }

        int jogadorIdx = 0;
        foreach (Posicao pos in Enum.GetValues<Posicao>())
        {
            for (int i = 0; i < 80; i++)
            {
                var clubeOrigem = clubes[i % clubes.Count].Id;
                todosJogadores.Add(CriarJogador(
                    $"j{jogadorIdx:D5}", $"Jogador {jogadorIdx}", pos, clubeOrigem));
                jogadorIdx++;
            }
        }

        var pool = DraftPool.Criar(participantes, todosJogadores);
        return (clubes, participantes, pool);
    }

    private static IDraftSorter CriarSorter() => new DraftSorter();
    private static IDraftChoiceHandler CriarChoiceHandler() => new DraftChoiceHandler();

    // ────────────────────────────────────────────────────────
    // Test 1: Cada clube tem 20 jogadores — 5 clubes
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_CadaClubeTem20Jogadores_5Clubes()
    {
        // Arrange
        var (_, participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(42);
        var engine = new RandomEngine(42);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Clubes.Count);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 2: Cada clube tem 20 jogadores — 10 clubes
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_CadaClubeTem20Jogadores_10Clubes()
    {
        // Arrange — 10 clubes, 80 jogadores por posição (800 total)
        // 10 clubes × 20 jogadores = 200 jogadores consumidos
        // Pool de 800 é suficiente
        var (_, participantes, pool) = CriarCenarioDraft(10);
        var temporada = new Temporada(123);
        var engine = new RandomEngine(123);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(10, result.Value.Clubes.Count);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);
        }

        // Verifica total: 10 clubes × 20 = 200 jogadores
        var todosJogadores = result.Value.Clubes
            .SelectMany(c => c.Elenco)
            .ToList();
        Assert.Equal(200, todosJogadores.Count);
    }

    // ────────────────────────────────────────────────────────
    // Test 3: Nenhum jogador repetido — zero duplicação
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_NenhumJogadorRepetido_ZeroDuplicacao()
    {
        // Arrange
        var (_, participantes, pool) = CriarCenarioDraft(5);
        var temporada = new Temporada(777);
        var engine = new RandomEngine(777);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        var todosJogadores = result.Value.Clubes
            .SelectMany(c => c.Elenco)
            .ToList();

        // 5 clubes × 20 jogadores = 100
        Assert.Equal(100, todosJogadores.Count);
        Assert.Equal(todosJogadores.Count, todosJogadores.Select(j => j.Id).Distinct().Count());
    }

    // ────────────────────────────────────────────────────────
    // Test 4: Elenco compatível com formação 4-4-2
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_CompativelComFormacao_4_4_2()
    {
        // Arrange
        var formacao = "4-4-2";
        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar(formacao).Value);
        Assert.True(slotsResult.IsSuccess);
        var slotsEsperados = slotsResult.Value;
        var (_, participantes, pool) = CriarCenarioDraft(3, formacao);
        var temporada = new Temporada(555);
        var engine = new RandomEngine(555);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);

            // Verifica que a posição de cada jogador corresponde ao slot
            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(
                    slotsEsperados[i].Posicao,
                    clube.Elenco[i].PosicaoPrincipal);
            }
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 5: Elenco compatível com formação 4-3-3
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_CompativelComFormacao_4_3_3()
    {
        // Arrange
        var formacao = "4-3-3";
        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar(formacao).Value);
        Assert.True(slotsResult.IsSuccess);
        var slotsEsperados = slotsResult.Value;
        var (_, participantes, pool) = CriarCenarioDraft(3, formacao);
        var temporada = new Temporada(444);
        var engine = new RandomEngine(444);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);

            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(
                    slotsEsperados[i].Posicao,
                    clube.Elenco[i].PosicaoPrincipal);
            }
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 6: Elenco compatível com formação 3-5-2
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_CompativelComFormacao_3_5_2()
    {
        // Arrange
        var formacao = "3-5-2";
        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar(formacao).Value);
        Assert.True(slotsResult.IsSuccess);
        var slotsEsperados = slotsResult.Value;
        var (_, participantes, pool) = CriarCenarioDraft(3, formacao);
        var temporada = new Temporada(333);
        var engine = new RandomEngine(333);
        var orchestrator = new DraftOrchestrator(CriarSorter(), CriarChoiceHandler());

        // Act
        var result = orchestrator.ExecutarDraft(participantes, temporada, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        foreach (var clube in result.Value.Clubes)
        {
            Assert.Equal(20, clube.Elenco.Count);

            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(
                    slotsEsperados[i].Posicao,
                    clube.Elenco[i].PosicaoPrincipal);
            }
        }
    }

    // ────────────────────────────────────────────────────────
    // Test 7: Posicoes secundarias respeitadas na validacao
    // ────────────────────────────────────────────────────────

    [Fact]
    public void Elenco_PosicoesSecundariasRespeitadas()
    {
        // Cria jogadores onde alguns preenchem slots via posicao secundaria
        // e verifica que o FormacaoValidator aceita.
        var formacao = Formacao.Criar("4-4-2").Value;
        var slotsResult = FormacaoHelper.ObterSlots(formacao);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;
        var clubeOrigem = ClubeId.From("cOrigin");

        var elenco = new List<Jogador>();
        int idx = 0;

        foreach (var slotPos in slots)
        {
            string id = $"j{idx:D3}";
            string nome = $"Jog {idx}";

            // Para certos slots, cria jogador com posicao primaria diferente
            // mas secundaria compativel com o slot
            if (slotPos.Posicao == Posicao.LateralDireito &&
                (idx == 1 || idx == 13)) // slots LD titulares/reservas
            {
                // Jogador e Zagueiro mas tem LateralDireito como secundaria
                elenco.Add(CriarJogadorComSecundarias(
                    id, nome, Posicao.Zagueiro,
                    new List<Posicao> { Posicao.LateralDireito },
                    clubeOrigem));
            }
            else if (slotPos.Posicao == Posicao.MeiaAtacante &&
                     (idx == 17)) // slot MA reserva
            {
                // Jogador e Meia mas tem MeiaAtacante como secundaria
                elenco.Add(CriarJogadorComSecundarias(
                    id, nome, Posicao.Meia,
                    new List<Posicao> { Posicao.MeiaAtacante },
                    clubeOrigem));
            }
            else
            {
                elenco.Add(CriarJogador(
                    id, nome, slotPos.Posicao, clubeOrigem));
            }

            idx++;
        }

        // Act — valida compatibilidade diretamente
        var validator = new FormacaoValidator();
        var result = validator.ValidarElencoCompativel(formacao, elenco);

        // Assert
        Assert.True(result.IsSuccess,
            "Elenco com posicoes secundarias compativeis deveria passar na validacao.");

        // Contra-prova: se criarmos um elenco onde a posicao secundaria NAO e compativel,
        // a validacao deve falhar
        var elencoInvalido = new List<Jogador>();
        int idxInv = 0;
        foreach (var slotPos in slots)
        {
            string idInv = $"jInv{idxInv:D3}";

            // Coloca um goleiro em todo slot que nao seja goleiro
            if (slotPos.Posicao != Posicao.Goleiro)
            {
                elencoInvalido.Add(CriarJogadorComSecundarias(
                    idInv, $"Inv {idxInv}", Posicao.Goleiro,
                    new List<Posicao>(), // sem secundarias compativeis
                    clubeOrigem));
            }
            else
            {
                elencoInvalido.Add(CriarJogador(
                    idInv, $"Inv {idxInv}", Posicao.Goleiro, clubeOrigem));
            }
            idxInv++;
        }

        var resultInvalido = validator.ValidarElencoCompativel(formacao, elencoInvalido);
        Assert.True(resultInvalido.IsFailure,
            "Elenco com posicoes incompatíveis deveria falhar na validacao.");
    }
}
