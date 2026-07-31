using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para o <c>PlaceholderDecisionSystem</c> (classe internal).
/// Usa reflexão para acessar o método Decidir e validar as regras
/// de probabilidade para cada situação.
/// </summary>
public class PlaceholderDecisionSystemTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type PlaceholderDecisionSystemType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.PlaceholderDecisionSystem")
        ?? throw new InvalidOperationException("PlaceholderDecisionSystem não encontrado.");

    private static readonly Type DecisaoJogadorType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.DecisaoJogador")
        ?? throw new InvalidOperationException("DecisaoJogador não encontrado.");

    /// <summary>
    /// Invoca PlaceholderDecisionSystem.Decidir(contexto, random) via reflexão.
    /// </summary>
    private static object Decidir(PerceptionContext contexto, IRandomEngine random)
    {
        var instance = Activator.CreateInstance(PlaceholderDecisionSystemType)!;

        var method = PlaceholderDecisionSystemType.GetMethod(
            "Decidir",
            BindingFlags.Instance | BindingFlags.Public,
            new[] { typeof(PerceptionContext), typeof(IRandomEngine) })
            ?? throw new InvalidOperationException("Método Decidir não encontrado.");

        return method.Invoke(instance, new object[] { contexto, random })!;
    }

    /// <summary>
    /// Lê uma propriedade de DecisaoJogador via reflexão.
    /// </summary>
    private static T LerDecisaoProp<T>(object decisao, string nomePropriedade)
    {
        var prop = DecisaoJogadorType.GetProperty(nomePropriedade)
            ?? throw new InvalidOperationException($"Propriedade {nomePropriedade} não encontrada.");
        return (T)prop.GetValue(decisao)!;
    }

    // ---------------------------------------------------------------
    // Testes: ações com bola
    // ---------------------------------------------------------------

    [Fact]
    public void Decidir_ComBola_DeveRetornarAcaoValida()
    {
        var contexto = CriarContexto(bolaPropriaPosse: true);
        var random = new RandomEngine(42);

        var decisao = Decidir(contexto, random);
        var acao = LerDecisaoProp<object>(decisao, "Acao").ToString();

        var acoesValidas = new[] { "Passe", "Conduzir", "Finalizar", "Virar" };
        Assert.Contains(acao, acoesValidas);
    }

    [Fact]
    public void Decidir_ComBola_PodeRetornarPasse()
    {
        var contexto = CriarContexto(bolaPropriaPosse: true);
        var random = new RandomEngine(42);

        var acoes = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            var r = new RandomEngine(42 + i);
            var decisao = Decidir(contexto, r);
            acoes.Add(LerDecisaoProp<object>(decisao, "Acao").ToString());
        }

        Assert.Contains("Passe", acoes);
        Assert.Contains("Conduzir", acoes);
        Assert.Contains("Virar", acoes);
    }

    [Fact]
    public void Decidir_ComBola_FinalizarSoQuandoPertoDoGol()
    {
        var contextoPerto = CriarContexto(
            bolaPropriaPosse: true,
            distanciaGolAdversario: 20.0,
            distanciaGolProprio: 80.0,
            posX: 85, posY: 50);

        var random = new RandomEngine(42);
        var acoes = new HashSet<string>();

        for (int i = 0; i < 200; i++)
        {
            var r = new RandomEngine(100 + i);
            var decisao = Decidir(contextoPerto, r);
            acoes.Add(LerDecisaoProp<object>(decisao, "Acao").ToString());
        }

        Assert.Contains("Finalizar", acoes);
    }

    [Fact]
    public void Decidir_ComBola_NaoFinalizaQuandoLonge()
    {
        var contextoLonge = CriarContexto(
            bolaPropriaPosse: true,
            distanciaGolAdversario: 60.0,
            distanciaGolProprio: 40.0,
            posX: 30, posY: 50);

        var random = new RandomEngine(42);
        var acoes = new HashSet<string>();

        for (int i = 0; i < 200; i++)
        {
            var r = new RandomEngine(200 + i);
            var decisao = Decidir(contextoLonge, r);
            acoes.Add(LerDecisaoProp<object>(decisao, "Acao").ToString());
        }

        Assert.DoesNotContain("Finalizar", acoes);
    }

    // ---------------------------------------------------------------
    // Testes: ações sem bola
    // ---------------------------------------------------------------

    [Fact]
    public void Decidir_SemBola_DeveRetornarAcaoValida()
    {
        var contexto = CriarContexto(bolaPropriaPosse: false);
        var random = new RandomEngine(42);

        var decisao = Decidir(contexto, random);
        var acao = LerDecisaoProp<object>(decisao, "Acao").ToString();

        var acoesValidas = new[] { "MoverBola", "OcuparEspaco", "Marcar" };
        Assert.Contains(acao, acoesValidas);
    }

    [Fact]
    public void Decidir_SemBola_PodeRetornarTodasAcoes()
    {
        var contexto = CriarContexto(bolaPropriaPosse: false);
        var acoes = new HashSet<string>();

        for (int i = 0; i < 100; i++)
        {
            var r = new RandomEngine(300 + i);
            var decisao = Decidir(contexto, r);
            acoes.Add(LerDecisaoProp<object>(decisao, "Acao").ToString());
        }

        Assert.Contains("MoverBola", acoes);
        Assert.Contains("OcuparEspaco", acoes);
        Assert.Contains("Marcar", acoes);
    }

    // ---------------------------------------------------------------
    // Bug 8: Mandante sempre ataca para X=100, independente da posição
    // ---------------------------------------------------------------

    [Fact]
    public void Decidir_MandanteAlemDoMeioCampo_AindaAtacaGolAdversario()
    {
        // Mandante no campo ofensivo (X=70) — não deve atacar próprio gol
        var contexto = CriarContexto(
            bolaPropriaPosse: true,
            posX: 70.0, posY: 50.0,
            isMandante: true);

        var random = new RandomEngine(42);

        for (int i = 0; i < 50; i++)
        {
            var r = new RandomEngine(1000 + i);
            var decisao = Decidir(contexto, r);
            var alvoX = LerDecisaoProp<double>(decisao, "AlvoX");

            // Alvo deve estar no lado do campo adversário (X >= 50)
            // Conduzir aponta diretamente para X=100, Passe e OcuparEspaco
            // calculam fração em direção ao gol adversário
            Assert.True(alvoX >= 50,
                $"Mandante em X=70 deveria atacar para X >= 50, mas alvoX={alvoX}.");
        }
    }

    [Fact]
    public void Decidir_VisitanteNoCampoDefensivo_AindaAtacaGolAdversario()
    {
        // Visitante no seu próprio campo (X=30) — deve atacar X=0 (gol mandante)
        // No 1º tempo, visitante ataca para a esquerda (atacaDireita=false)
        var contexto = CriarContexto(
            bolaPropriaPosse: true,
            posX: 30.0, posY: 50.0,
            isMandante: false,
            atacaDireita: false);

        var random = new RandomEngine(42);

        for (int i = 0; i < 50; i++)
        {
            var r = new RandomEngine(2000 + i);
            var decisao = Decidir(contexto, r);
            var alvoX = LerDecisaoProp<double>(decisao, "AlvoX");

            // Visitante ataca para X=0 (gol mandante)
            Assert.True(alvoX <= 50,
                $"Visitante em X=30 deveria atacar para X <= 50, mas alvoX={alvoX}.");
        }
    }

    // ---------------------------------------------------------------
    // Testes: estrutura de DecisaoJogador
    // ---------------------------------------------------------------

    [Fact]
    public void DecisaoJogador_Intensidade_DeveSerEntreZeroEUm()
    {
        var contexto = CriarContexto(bolaPropriaPosse: true, posX: 50, posY: 50);
        var random = new RandomEngine(42);

        for (int i = 0; i < 50; i++)
        {
            var r = new RandomEngine(400 + i);
            var decisao = Decidir(contexto, r);
            var intensidade = LerDecisaoProp<double>(decisao, "Intensidade");

            Assert.InRange(intensidade, 0.0, 1.0);
        }
    }

    [Fact]
    public void DecisaoJogador_Alvos_DevemEstarNosLimitesDoCampo()
    {
        var contexto = CriarContexto(bolaPropriaPosse: true, posX: 50, posY: 34);
        var random = new RandomEngine(42);

        for (int i = 0; i < 50; i++)
        {
            var r = new RandomEngine(500 + i);
            var decisao = Decidir(contexto, r);
            var alvoX = LerDecisaoProp<double>(decisao, "AlvoX");
            var alvoY = LerDecisaoProp<double>(decisao, "AlvoY");

            Assert.InRange(alvoX, 0.0, 100.0);
            Assert.InRange(alvoY, 0.0, 68.0);
        }
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    private static PerceptionContext CriarContexto(
        bool bolaPropriaPosse,
        double distanciaBola = 10.0,
        double direcaoBola = 0.0,
        double distanciaGolAdversario = 50.0,
        double distanciaGolProprio = 50.0,
        int companheirosProximos = 2,
        int adversariosProximos = 1,
        double posX = 50.0,
        double posY = 34.0,
        int fadigaAtual = 0,
        bool isMandante = false,
        bool atacaDireita = true)
    {
        return new PerceptionContext(
            distanciaBola,
            direcaoBola,
            distanciaGolAdversario,
            distanciaGolProprio,
            companheirosProximos,
            adversariosProximos,
            bolaPropriaPosse,
            posX,
            posY,
            fadigaAtual,
            isMandante,
            atacaDireita);
    }
}
