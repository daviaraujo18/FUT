using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftSorterTests
{
    // ──────────────────────────────
    // Helpers
    // ──────────────────────────────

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
        return new ClubeParticipante(clube, Formacao.Criar("4-4-2").Value);
    }

    private static DraftPool CriarPool(Clube clubeDono, int goleiros, int zagueiros, int laterais, int meias, int atacantes)
    {
        var clubeId = clubeDono.Id;
        var jogadores = new List<Jogador>();

        for (int i = 0; i < goleiros; i++)
            jogadores.Add(CriarJogador($"gol_{i}", $"Goleiro {i}", Posicao.Goleiro, clubeId));

        for (int i = 0; i < zagueiros; i++)
            jogadores.Add(CriarJogador($"zag_{i}", $"Zagueiro {i}", Posicao.Zagueiro, clubeId));

        for (int i = 0; i < laterais; i++)
        {
            jogadores.Add(CriarJogador($"ld_{i}", $"Lateral D {i}", Posicao.LateralDireito, clubeId));
            jogadores.Add(CriarJogador($"le_{i}", $"Lateral E {i}", Posicao.LateralEsquerdo, clubeId));
        }

        for (int i = 0; i < meias; i++)
        {
            jogadores.Add(CriarJogador($"mei_{i}", $"Meia {i}", Posicao.Meia, clubeId));
            jogadores.Add(CriarJogador($"mat_{i}", $"Meia Atacante {i}", Posicao.MeiaAtacante, clubeId));
        }

        for (int i = 0; i < atacantes; i++)
        {
            jogadores.Add(CriarJogador($"pd_{i}", $"Ponta D {i}", Posicao.PontaDireita, clubeId));
            jogadores.Add(CriarJogador($"pe_{i}", $"Ponta E {i}", Posicao.PontaEsquerda, clubeId));
            jogadores.Add(CriarJogador($"ca_{i}", $"CentroAv {i}", Posicao.CentroAvante, clubeId));
        }

        var participantes = new List<ClubeParticipante>
        {
            new ClubeParticipante(clubeDono, Formacao.Criar("4-4-2").Value)
        };

        return DraftPool.Criar(participantes, jogadores);
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void SortearSlots_ComPoolSuficiente_Retorna5CandidatosPorSlot()
    {
        // Arrange
        var clube = CriarClube("cSorteio", "Sorteio Teste");
        var participante = CriarParticipante(clube);

        // 11 slots → precisa de 5 candidatos distintos por slot
        // Zagueiro tem 2 slots → 10 zagueiros; Meia tem 3 slots → 15 meias; CA tem 2 slots → 10 CA
        var pool = CriarPool(clube,
            goleiros: 5, zagueiros: 10, laterais: 5, meias: 15, atacantes: 10);

        var sorter = new DraftSorter();
        var engine = new RandomEngine(12345);

        var slots = new List<SlotPosicional>
        {
            new(Posicao.Goleiro, TipoSlot.Titular, 0),
            new(Posicao.Zagueiro, TipoSlot.Titular, 1),
            new(Posicao.Zagueiro, TipoSlot.Titular, 2),
            new(Posicao.LateralDireito, TipoSlot.Titular, 3),
            new(Posicao.LateralEsquerdo, TipoSlot.Titular, 4),
            new(Posicao.Meia, TipoSlot.Titular, 5),
            new(Posicao.Meia, TipoSlot.Titular, 6),
            new(Posicao.Meia, TipoSlot.Titular, 7),
            new(Posicao.MeiaAtacante, TipoSlot.Titular, 8),
            new(Posicao.CentroAvante, TipoSlot.Titular, 9),
            new(Posicao.CentroAvante, TipoSlot.Titular, 10),
        };

        // Act
        var result = sorter.SortearSlots(participante, slots, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(slots.Count, result.Value.Count);

        foreach (var slot in result.Value)
        {
            Assert.Equal(5, slot.Candidatos.Count);
            Assert.Equal(slots[slot.IndiceSlot].Posicao, slot.Posicao);
            Assert.All(slot.Candidatos, j => Assert.Equal(slots[slot.IndiceSlot].Posicao, j.PosicaoPrincipal));
        }
    }

    [Fact]
    public void SortearSlots_Determinismo_MesmaSeedProduzMesmoResultado()
    {
        // Arrange
        var clube = CriarClube("cDet", "Determinismo");
        var participante = CriarParticipante(clube);

        // 20 slots 4-4-2: precisa de zagueiros=15, meias=30(6 slots), CA=20
        var pool = CriarPool(clube,
            goleiros: 10, zagueiros: 20, laterais: 10, meias: 30, atacantes: 25);

        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar("4-4-2").Value);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;

        var engine1 = new RandomEngine(42);
        var engine2 = new RandomEngine(42);

        var sorter = new DraftSorter();

        // Act
        var result1 = sorter.SortearSlots(participante, slots, pool, engine1);
        var result2 = sorter.SortearSlots(participante, slots, pool, engine2);

        // Assert
        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);

        var slots1 = result1.Value;
        var slots2 = result2.Value;

        Assert.Equal(slots1.Count, slots2.Count);

        for (int i = 0; i < slots1.Count; i++)
        {
            for (int j = 0; j < 5; j++)
            {
                Assert.Equal(
                    slots1[i].Candidatos[j].Id,
                    slots2[i].Candidatos[j].Id
                );
            }
        }
    }

    [Fact]
    public void SortearSlots_Disponibilidade_JogadorNaoRepetidoEntreSlots()
    {
        // Arrange
        var clube = CriarClube("cDisp", "Disponibilidade");
        var participante = CriarParticipante(clube);

        // Pool com muitos jogadores — suficiente para 20 slots 4-4-2
        var pool = CriarPool(clube,
            goleiros: 10, zagueiros: 20, laterais: 10, meias: 30, atacantes: 25);

        var sorter = new DraftSorter();
        var engine = new RandomEngine(999);

        // 20 slots (4-4-2 com 11 titulares + 9 reservas)
        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar("4-4-2").Value);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;

        // Act
        var result = sorter.SortearSlots(participante, slots, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);

        var todosCandidatos = result.Value
            .SelectMany(s => s.Candidatos)
            .ToList();

        // Deve ter 20 slots * 5 candidatos = 100 jogadores distintos
        Assert.Equal(100, todosCandidatos.Count);

        var ids = todosCandidatos.Select(j => j.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void SortearSlots_PoolInsuficiente_RetornaFailure()
    {
        // Arrange
        var clube = CriarClube("cPoolFalta", "Pool Insuficiente");
        var participante = CriarParticipante(clube);

        // Apenas 3 goleiros no pool (precisa de 5)
        var pool = CriarPool(clube,
            goleiros: 3, zagueiros: 10, laterais: 10, meias: 20, atacantes: 20);

        var sorter = new DraftSorter();
        var engine = new RandomEngine(777);

        var slots = new List<SlotPosicional> { new(Posicao.Goleiro, TipoSlot.Titular, 0) };

        // Act
        var result = sorter.SortearSlots(participante, slots, pool, engine);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("INSUFFICIENT_POOL", result.Error.Code);
        Assert.Contains("Goleiro", result.Error.Message);
    }

    [Fact]
    public void SortearSlots_ClubeNulo_RetornaFailure()
    {
        var sorter = new DraftSorter();
        var clubePool = CriarClube("poolX", "Pool");
        var pool = CriarPool(clubePool, 10, 10, 10, 10, 10);
        var engine = new RandomEngine(1);
        var slots = new List<SlotPosicional> { new(Posicao.Goleiro, TipoSlot.Titular, 0) };

        var result = sorter.SortearSlots(null!, slots, pool, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_CLUBE", result.Error.Code);
    }

    [Fact]
    public void SortearSlots_SlotsVazios_RetornaFailure()
    {
        var clube = CriarClube("cVazio", "Slots Vazios");
        var participante = CriarParticipante(clube);
        var sorter = new DraftSorter();
        var pool = CriarPool(clube, 10, 10, 10, 10, 10);
        var engine = new RandomEngine(1);

        var result = sorter.SortearSlots(participante, new List<SlotPosicional>(), pool, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("SLOTS_VAZIOS", result.Error.Code);
    }

    [Fact]
    public void SortearSlots_PoolNulo_RetornaFailure()
    {
        var clube = CriarClube("cPoolNulo", "Pool Nulo");
        var participante = CriarParticipante(clube);
        var sorter = new DraftSorter();
        var engine = new RandomEngine(1);
        var slots = new List<SlotPosicional> { new(Posicao.Goleiro, TipoSlot.Titular, 0) };

        var result = sorter.SortearSlots(participante, slots, null!, engine);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_POOL", result.Error.Code);
    }

    [Fact]
    public void SortearSlots_EngineNula_RetornaFailure()
    {
        var clube = CriarClube("cEngNula", "Engine Nula");
        var participante = CriarParticipante(clube);
        var sorter = new DraftSorter();
        var pool = CriarPool(clube, 10, 10, 10, 10, 10);
        var slots = new List<SlotPosicional> { new(Posicao.Goleiro, TipoSlot.Titular, 0) };

        var result = sorter.SortearSlots(participante, slots, pool, null!);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_ENGINE", result.Error.Code);
    }

    [Fact]
    public void SortearSlots_ComSlotsDePosicoesDiferentes_CandidatosDaPosicaoCorreta()
    {
        // Arrange
        var clube = CriarClube("cPosicoes", "Multiplas Posicoes");
        var participante = CriarParticipante(clube);

        var pool = CriarPool(clube,
            goleiros: 5, zagueiros: 5, laterais: 5, meias: 10, atacantes: 10);

        var sorter = new DraftSorter();
        var engine = new RandomEngine(7777);

        var slots = new List<SlotPosicional>
        {
            new(Posicao.Goleiro, TipoSlot.Titular, 0),
            new(Posicao.Zagueiro, TipoSlot.Titular, 1),
            new(Posicao.LateralDireito, TipoSlot.Titular, 2),
            new(Posicao.Meia, TipoSlot.Titular, 3),
            new(Posicao.CentroAvante, TipoSlot.Titular, 4),
        };

        // Act
        var result = sorter.SortearSlots(participante, slots, pool, engine);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value.Count);

        // Slot 0: Goleiro
        Assert.All(result.Value[0].Candidatos, j => Assert.Equal(Posicao.Goleiro, j.PosicaoPrincipal));
        // Slot 1: Zagueiro
        Assert.All(result.Value[1].Candidatos, j => Assert.Equal(Posicao.Zagueiro, j.PosicaoPrincipal));
        // Slot 2: LateralDireito
        Assert.All(result.Value[2].Candidatos, j => Assert.Equal(Posicao.LateralDireito, j.PosicaoPrincipal));
        // Slot 3: Meia
        Assert.All(result.Value[3].Candidatos, j => Assert.Equal(Posicao.Meia, j.PosicaoPrincipal));
        // Slot 4: CentroAvante
        Assert.All(result.Value[4].Candidatos, j => Assert.Equal(Posicao.CentroAvante, j.PosicaoPrincipal));
    }

    [Fact]
    public void SortearSlots_SeedDiferente_ResultadoDiferente()
    {
        // Arrange
        var clube = CriarClube("cSeedDiff", "Seed Diferente");
        var participante = CriarParticipante(clube);

        var pool = CriarPool(clube,
            goleiros: 10, zagueiros: 20, laterais: 10, meias: 30, atacantes: 25);

        var slotsResult = FormacaoHelper.ObterSlots(Formacao.Criar("4-4-2").Value);
        Assert.True(slotsResult.IsSuccess);
        var slots = slotsResult.Value;

        var sorter = new DraftSorter();
        var engine1 = new RandomEngine(100);
        var engine2 = new RandomEngine(200);

        // Act
        var result1 = sorter.SortearSlots(participante, slots, pool, engine1);
        var result2 = sorter.SortearSlots(participante, slots, pool, engine2);

        // Assert
        Assert.True(result1.IsSuccess);
        Assert.True(result2.IsSuccess);

        var slots1 = result1.Value;
        var slots2 = result2.Value;

        // Pelo menos um dos slots deve ter candidatos diferentes
        var algumaDiferenca = false;
        for (int i = 0; i < slots1.Count && !algumaDiferenca; i++)
        {
            for (int j = 0; j < 5 && !algumaDiferenca; j++)
            {
                if (slots1[i].Candidatos[j].Id != slots2[i].Candidatos[j].Id)
                    algumaDiferenca = true;
            }
        }

        Assert.True(algumaDiferenca, "Seeds diferentes deveriam produzir resultados diferentes.");
    }

    [Fact]
    public void SortearSlots_UsaSubStreamDerivation_ContextoContemClubeIdESlotIndex()
    {
        // Este teste verifica indiretamente que o sub-stream é derivado:
        // dois clubes diferentes com mesma engine base produzem resultados diferentes
        // para o mesmo slot index, e o mesmo clube com engines diferentes produz resultados diferentes.

        // Arrange
        var clubeA = CriarClube("cSubA", "Clube A");
        var clubeB = CriarClube("cSubB", "Clube B");
        var participanteA = CriarParticipante(clubeA);
        var participanteB = CriarParticipante(clubeB);

        // Pool com um clube que tenha jogadores, compartilhado entre os dois participantes
        var clubeDummy = CriarClube("dummySub", "Dummy Sub");
        var pool = CriarPool(clubeDummy,
            goleiros: 20, zagueiros: 20, laterais: 20, meias: 30, atacantes: 30);

        var sorter = new DraftSorter();
        var engineBase = new RandomEngine(5555);

        var slots = new List<SlotPosicional> { new(Posicao.Goleiro, TipoSlot.Titular, 0), new(Posicao.Zagueiro, TipoSlot.Titular, 1) };

        // Act
        var resultA = sorter.SortearSlots(participanteA, slots, pool, engineBase);
        var resultB = sorter.SortearSlots(participanteB, slots, pool, engineBase);

        // Assert
        // Como os clubes têm IDs diferentes e o contexto inclui o clubeId,
        // os resultados devem ser diferentes para o mesmo slot index
        Assert.True(resultA.IsSuccess);
        Assert.True(resultB.IsSuccess);

        var slot0A = resultA.Value[0].Candidatos.Select(j => j.Id).ToHashSet();
        var slot0B = resultB.Value[0].Candidatos.Select(j => j.Id).ToHashSet();

        // Com alta probabilidade, os conjuntos são diferentes (sub-streams diferem por clubeId)
        // Mas para ser rigoroso, verificamos que NÃO são idênticos em posição por posição
        var saoIdenticos = true;
        for (int i = 0; i < 5; i++)
        {
            if (resultA.Value[0].Candidatos[i].Id != resultB.Value[0].Candidatos[i].Id)
                saoIdenticos = false;
        }

        // Com 20 goleiros disponíveis, a probabilidade de serem idênticos é baixa
        // se o sub-stream realmente difere por clube. Mas vamos verificar de forma mais rigorosa:
        // se o sub-stream NÃO dependesse do clubeId, os resultados seriam idênticos.
        // Vamos verificar que são diferentes (99.9%+ de chance com 20 jogadores).
        Assert.False(saoIdenticos,
            "Sub-streams diferentes (por clubeId) deveriam produzir resultados diferentes.");
    }
}
