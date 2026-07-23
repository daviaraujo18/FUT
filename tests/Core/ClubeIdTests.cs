using FutSimulator.Core;

namespace FutSimulator.Tests.Core;

public class ClubeIdTests
{
    [Fact]
    public void Igualdade_ClubeId_DoisComMesmoGuid_SaoIguais()
    {
        var guid = Guid.NewGuid();
        var id1 = new ClubeId(guid);
        var id2 = new ClubeId(guid);

        Assert.Equal(id1, id2);
    }

    [Fact]
    public void Diferenca_ClubeId_DoisComGuidsDiferentes_SaoDiferentes()
    {
        var id1 = new ClubeId(Guid.NewGuid());
        var id2 = new ClubeId(Guid.NewGuid());

        Assert.NotEqual(id1, id2);
    }

    [Fact]
    public void Tipo_ClubeId_NaoeJogadorId_ErroDeCompilacao_VerificadoPorReflexao()
    {
        var clubeId = ClubeId.New();
        var jogadorId = JogadorId.New();

        Assert.NotEqual(clubeId.GetType(), jogadorId.GetType());
    }
}
