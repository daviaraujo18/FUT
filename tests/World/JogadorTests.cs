using System.Reflection;
using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Tests.World;

public class JogadorTests
{
    [Fact]
    public void Construcao_JogadorValido_PropriedadesCorretas()
    {
        var id = JogadorId.New();
        var clubeId = ClubeId.New();
        var tec = new AtributosTecnicos(80, 75, 70, 65, 60, 85);
        var fis = new AtributosFisicos(90, 80, 70, 85);
        var men = new AtributosMentais(75, 80, 70, 65);

        var jogador = new Jogador(id, "Neymar", 30, "Brasil", Posicao.PontaEsquerda,
            new List<Posicao> { Posicao.MeiaAtacante }, tec, fis, men, clubeId);

        Assert.Equal(id, jogador.Id);
        Assert.Equal("Neymar", jogador.Nome);
        Assert.Equal(30, jogador.Idade);
        Assert.Equal(Posicao.PontaEsquerda, jogador.PosicaoPrincipal);
        Assert.Contains(Posicao.MeiaAtacante, jogador.PosicoesSecundarias);
        Assert.Equal(tec, jogador.Tecnicos);
        Assert.Equal(fis, jogador.Fisicos);
        Assert.Equal(men, jogador.Mentais);
    }

    [Fact]
    public void Overall_Ausente_NenhumaPropriedadeComEsseNome()
    {
        var props = typeof(Jogador).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var overallProps = props.Where(p => p.Name.Equals("Overall", StringComparison.OrdinalIgnoreCase)).ToList();

        Assert.Empty(overallProps);
    }

    [Fact]
    public void Overall_AusenteAtributos_NenhumaPropriedadeComEsseNome()
    {
        var tecProps = typeof(AtributosTecnicos).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var fisProps = typeof(AtributosFisicos).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var menProps = typeof(AtributosMentais).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        Assert.Empty(tecProps.Where(p => p.Name.Equals("Overall", StringComparison.OrdinalIgnoreCase)));
        Assert.Empty(fisProps.Where(p => p.Name.Equals("Overall", StringComparison.OrdinalIgnoreCase)));
        Assert.Empty(menProps.Where(p => p.Name.Equals("Overall", StringComparison.OrdinalIgnoreCase)));
    }
}
