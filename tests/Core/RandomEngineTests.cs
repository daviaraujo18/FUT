using FutSimulator.Core;

namespace FutSimulator.Tests.Core;

public class RandomEngineTests
{
    [Fact]
    public void Determinismo_MesmoSeed_MesmaSequencia()
    {
        var r1 = new RandomEngine(42);
        var r2 = new RandomEngine(42);

        var seq1 = Enumerable.Range(0, 100).Select(_ => r1.NextInt(0, 100)).ToArray();
        var seq2 = Enumerable.Range(0, 100).Select(_ => r2.NextInt(0, 100)).ToArray();

        Assert.Equal(seq1, seq2);
    }

    [Fact]
    public void Divergencia_SeedsDiferentes_SequenciasDiferentes()
    {
        var r1 = new RandomEngine(42);
        var r2 = new RandomEngine(99);

        var seq1 = Enumerable.Range(0, 50).Select(_ => r1.NextInt(0, 100)).ToArray();
        var seq2 = Enumerable.Range(0, 50).Select(_ => r2.NextInt(0, 100)).ToArray();

        Assert.NotEqual(seq1, seq2);
    }

    [Fact]
    public void SubStream_Independencia_ContextosDiferentes_SequenciasDiferentes()
    {
        var master = new RandomEngine(42);
        var subA = master.Derive("contexto-a");
        var subB = master.Derive("contexto-b");

        var seqA = Enumerable.Range(0, 50).Select(_ => subA.NextInt(0, 100)).ToArray();
        var seqB = Enumerable.Range(0, 50).Select(_ => subB.NextInt(0, 100)).ToArray();

        Assert.NotEqual(seqA, seqB);
    }

    [Fact]
    public void SubStream_MesmoContexto_MesmaSequencia()
    {
        var master1 = new RandomEngine(42);
        var master2 = new RandomEngine(42);

        var sub1 = master1.Derive("draft");
        var sub2 = master2.Derive("draft");

        var seq1 = Enumerable.Range(0, 30).Select(_ => sub1.NextInt(0, 100)).ToArray();
        var seq2 = Enumerable.Range(0, 30).Select(_ => sub2.NextInt(0, 100)).ToArray();

        Assert.Equal(seq1, seq2);
    }

    [Fact]
    public void Determinismo_DeriveOrdemDiferente_MesmoContextKey_MesmaSequencia()
    {
        // RN-30: Derive NAO deve consumir _random.Next(). Sub-stream depende apenas da seed + contextKey.
        var master1 = new RandomEngine(42);
        var master2 = new RandomEngine(42);

        // Ordem diferente de chamadas Derive
        var sub1_draft = master1.Derive("draft");
        var sub1_match = master1.Derive("match");

        var sub2_match = master2.Derive("match");
        var sub2_draft = master2.Derive("draft");

        var seq1 = Enumerable.Range(0, 30).Select(_ => sub1_draft.NextInt(0, 100)).ToArray();
        var seq2 = Enumerable.Range(0, 30).Select(_ => sub2_draft.NextInt(0, 100)).ToArray();

        Assert.Equal(seq1, seq2);
    }

    [Fact]
    public void Determinismo_NextDouble_MesmoSeed_MesmaSequencia()
    {
        var r1 = new RandomEngine(7);
        var r2 = new RandomEngine(7);

        var seq1 = Enumerable.Range(0, 30).Select(_ => r1.NextDouble()).ToArray();
        var seq2 = Enumerable.Range(0, 30).Select(_ => r2.NextDouble()).ToArray();

        Assert.Equal(seq1, seq2);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 27: RandomEngine.Shuffle sem teste de determinismo
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Shuffle_MesmoSeed_MesmaOrdem()
    {
        var engine1 = new RandomEngine(42);
        var engine2 = new RandomEngine(42);
        var list1 = new List<int> { 1, 2, 3, 4, 5 };
        var list2 = new List<int> { 1, 2, 3, 4, 5 };
        engine1.Shuffle(list1);
        engine2.Shuffle(list2);
        Assert.Equal(list1, list2);
    }
}
