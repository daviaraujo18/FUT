using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes do <c>PerceptionSystem</c> (classe internal).
/// Usa reflexão para acessar o método <c>Perceber</c> porque o assembly
/// MatchEngine não expõe <c>InternalsVisibleTo</c> (conforme RN-06).
/// </summary>
public class PerceptionSystemTests
{
    private static readonly Type PerceptionSystemType;
    private static readonly MethodInfo PerceberMethod;

    static PerceptionSystemTests()
    {
        var assembly = typeof(MatchSnapshot).Assembly;
        PerceptionSystemType = assembly.GetType("FutSimulator.MatchEngine.PerceptionSystem")
            ?? throw new InvalidOperationException("Tipo PerceptionSystem não encontrado no assembly MatchEngine.");
        PerceberMethod = PerceptionSystemType.GetMethod("Perceber", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método Perceber não encontrado em PerceptionSystem.");
    }

    /// <summary>
    /// Invoca <c>PerceptionSystem.Perceber</c> via reflexão.
    /// </summary>
    private static PerceptionContext InvokePerceber(MatchSnapshot snapshot, int indiceJogador)
    {
        object instance = Activator.CreateInstance(PerceptionSystemType)!;
        object? result = PerceberMethod.Invoke(instance, [snapshot, indiceJogador]);
        return (PerceptionContext)result!;
    }

    /// <summary>
    /// Cria um snapshot com 22 jogadores em posições controladas para testes.
    /// </summary>
    private static MatchSnapshot CriarSnapshot(
        int indiceJogadorAlvo,
        double alvoX,
        double alvoY,
        double bolaX,
        double bolaY,
        Possession posse,
        IReadOnlyList<(double x, double y)>? posicoesAdicionais = null)
    {
        var jogadores = new PlayerState[22];

        // Preenche todos os 22 jogadores com posições default (fora, longe)
        for (int i = 0; i < 22; i++)
        {
            jogadores[i] = new PlayerState(
                JogadorId.From($"jogador_{i}"),
                x: -100, y: -100,
                velocidade: 0,
                direcao: 0,
                fadiga: 0,
                emCampo: true,
                suspenso: false);
        }

        // Posiciona o jogador alvo
        jogadores[indiceJogadorAlvo] = new PlayerState(
            jogadores[indiceJogadorAlvo].Id,
            alvoX,
            alvoY,
            velocidade: 0,
            direcao: 0,
            fadiga: 50,
            emCampo: true,
            suspenso: false);

        // Aplica posições adicionais se fornecidas
        if (posicoesAdicionais != null)
        {
            int count = Math.Min(posicoesAdicionais.Count, 22);
            for (int i = 0; i < count; i++)
            {
                if (i == indiceJogadorAlvo)
                    continue;

                jogadores[i] = new PlayerState(
                    jogadores[i].Id,
                    posicoesAdicionais[i].x,
                    posicoesAdicionais[i].y,
                    velocidade: 0,
                    direcao: 0,
                    fadiga: 0,
                    emCampo: true,
                    suspenso: false);
            }
        }

        var bola = new BallState(bolaX, bolaY, 0, 0, false, null);
        var placar = new Score(0, 0);
        var relogio = new Clock(5400, 0, 0, true);

        return new MatchSnapshot(bola, jogadores, placar, relogio, posse);
    }

    // ---------------------------------------------------------------
    // Distância e ângulo da bola
    // ---------------------------------------------------------------

    [Fact]
    public void DistanciaBola_Zero_QuandoJogadorNaMesmaPosicaoDaBola()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(0, ctx.DistanciaBola, precision: 10);
    }

    [Fact]
    public void DistanciaBola_CalculadaCorretamente()
    {
        // jogador em (10, 10), bola em (20, 20)
        // distância = √((20-10)² + (20-10)²) = √200 ≈ 14.1421356
        double esperada = Math.Sqrt(200);

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 10, alvoY: 10,
            bolaX: 20, bolaY: 20,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(esperada, ctx.DistanciaBola, precision: 6);
    }

    [Fact]
    public void DirecaoBola_CalculadaCorretamente()
    {
        // jogador em (0,0), bola em (10, 10)
        // ângulo = Atan2(10, 10) ≈ 0.785398 rad (45°)
        double esperada = Math.Atan2(10, 10);

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 0, alvoY: 0,
            bolaX: 10, bolaY: 10,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(esperada, ctx.DirecaoBola, precision: 6);
    }

    [Fact]
    public void DirecaoBola_BolaAcima_AnguloNegativo()
    {
        // jogador em (10, 10), bola em (10, 5) — bola está acima (menor Y)
        // ângulo = Atan2(-5, 0) = -π/2 ≈ -1.5708
        double esperada = Math.Atan2(5 - 10, 10 - 10);

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 10, alvoY: 10,
            bolaX: 10, bolaY: 5,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(esperada, ctx.DirecaoBola, precision: 6);
    }

    [Fact]
    public void JogadorProximoDaBola_DistanciaBolaPequena()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 49.5, alvoY: 34.0,
            bolaX: 50.0, bolaY: 34.0,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.True(ctx.DistanciaBola < 1.0,
            $"DistanciaBola deveria ser pequena, mas foi {ctx.DistanciaBola}");
    }

    // ---------------------------------------------------------------
    // Distância aos gols
    // ---------------------------------------------------------------

    [Fact]
    public void DistanciaGolAdversario_Mandante_CalculadaCorretamente()
    {
        // mandante índice 0, posição (10, 50)
        // Gol adversário (visitante): (100, 50) → dist = 90
        const double esperada = 90.0;

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 10, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(esperada, ctx.DistanciaGolAdversario, precision: 6);
    }

    [Fact]
    public void DistanciaGolAdversario_Visitante_CalculadaCorretamente()
    {
        // visitante índice 11, posição (90, 50)
        // Gol adversário (mandante): (0, 50) → dist = 90
        const double esperada = 90.0;

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 11,
            alvoX: 90, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 11);

        Assert.Equal(esperada, ctx.DistanciaGolAdversario, precision: 6);
    }

    [Fact]
    public void DistanciaGolProprio_Mandante_CalculadaCorretamente()
    {
        // mandante índice 0, posição (10, 50)
        // Gol próprio (mandante): (0, 50) → dist = 10
        const double esperada = 10.0;

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 10, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(esperada, ctx.DistanciaGolProprio, precision: 6);
    }

    [Fact]
    public void DistanciaGolProprio_Visitante_CalculadaCorretamente()
    {
        // visitante índice 11, posição (90, 50)
        // Gol próprio (visitante): (100, 50) → dist = 10
        const double esperada = 10.0;

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 11,
            alvoX: 90, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 11);

        Assert.Equal(esperada, ctx.DistanciaGolProprio, precision: 6);
    }

    // ---------------------------------------------------------------
    // Contagem de companheiros e adversários próximos
    // ---------------------------------------------------------------

    [Fact]
    public void CompanheirosProximos_SemNinguemPorPerto_RetornaZero()
    {
        // todos os jogadores estão longe (-100, -100)
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(0, ctx.CompanheirosProximos);
        Assert.Equal(0, ctx.AdversariosProximos);
    }

    [Fact]
    public void CompanheirosProximos_CompanheirosPerto_ContadosCorretamente()
    {
        // mandante índice 0 em (50, 50).
        // 3 companheiros (índices 1, 2, 3) e 2 adversários (índices 11, 12) próximos
        var posicoes = new (double x, double y)[22];
        for (int i = 0; i < 22; i++)
            posicoes[i] = (-100, -100);

        posicoes[1] = (55, 50);   // dist 5  → companheiro
        posicoes[2] = (50, 40);   // dist 10 → companheiro
        posicoes[3] = (60, 50);   // dist 10 → companheiro
        posicoes[11] = (45, 50);  // dist 5  → adversário
        posicoes[12] = (55, 40);  // dist ~14.14 → adversário

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum,
            posicoesAdicionais: posicoes);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(3, ctx.CompanheirosProximos);
        Assert.Equal(2, ctx.AdversariosProximos);
    }

    [Fact]
    public void CompanheirosProximos_DistanciaExataLimite_ContaCorretamente()
    {
        // mandante índice 0 em (50, 50).
        // Companheiro no limite exato de 15 unidades → conta
        // Adversário a 15.1 unidades → NÃO conta
        var posicoes = new (double x, double y)[22];
        for (int i = 0; i < 22; i++)
            posicoes[i] = (-100, -100);

        posicoes[1] = (65, 50);    // dist = 15 → conta
        posicoes[11] = (65.1, 50); // dist = 15.1 → não conta

        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum,
            posicoesAdicionais: posicoes);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(1, ctx.CompanheirosProximos);
        Assert.Equal(0, ctx.AdversariosProximos);
    }

    // ---------------------------------------------------------------
    // Posse
    // ---------------------------------------------------------------

    [Fact]
    public void BolaEstaPropriaPosse_MandanteComPosse_RetornaTrue()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 55, bolaY: 34,
            posse: Possession.Mandante);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.True(ctx.BolaEstaPropriaPosse);
    }

    [Fact]
    public void BolaEstaPropriaPosse_VisitanteComPosseParaMandante_RetornaFalse()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 55, bolaY: 34,
            posse: Possession.Visitante);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.False(ctx.BolaEstaPropriaPosse);
    }

    [Fact]
    public void BolaEstaPropriaPosse_VisitanteComPosse_RetornaTrue()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 11,
            alvoX: 50, alvoY: 34,
            bolaX: 55, bolaY: 34,
            posse: Possession.Visitante);

        var ctx = InvokePerceber(snapshot, 11);

        Assert.True(ctx.BolaEstaPropriaPosse);
    }

    [Fact]
    public void BolaEstaPropriaPosse_PosseNenhum_RetornaFalse()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 55, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.False(ctx.BolaEstaPropriaPosse);
    }

    // ---------------------------------------------------------------
    // Posição e fadiga do jogador
    // ---------------------------------------------------------------

    [Fact]
    public void Perceber_RetornaPosicaoEFadigaDoJogador()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 35.5, alvoY: 42.3,
            bolaX: 50, bolaY: 34,
            posse: Possession.Nenhum);

        var ctx = InvokePerceber(snapshot, 0);

        Assert.Equal(35.5, ctx.PosX);
        Assert.Equal(42.3, ctx.PosY);
        Assert.Equal(50, ctx.FadigaAtual);
    }

    // ---------------------------------------------------------------
    // Funcionamento para ambos os clubes
    // ---------------------------------------------------------------

    [Fact]
    public void Perceber_FuncionaParaVisitante()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 11,
            alvoX: 80, alvoY: 50,
            bolaX: 50, bolaY: 34,
            posse: Possession.Visitante);

        var ctx = InvokePerceber(snapshot, 11);

        Assert.True(ctx.BolaEstaPropriaPosse);
        Assert.Equal(80, ctx.PosX);
        Assert.Equal(50, ctx.PosY);
        // Gol adversário (mandante): X=0,Y=50 → dist = 80
        Assert.Equal(80, ctx.DistanciaGolAdversario, precision: 6);
        // Gol próprio (visitante): X=100,Y=50 → dist = 20
        Assert.Equal(20, ctx.DistanciaGolProprio, precision: 6);
    }

    // ---------------------------------------------------------------
    // PerceptionSystem é stateless
    // ---------------------------------------------------------------

    [Fact]
    public void PerceptionSystem_Stateless_MesmaInstanciaProduzMesmoResultado()
    {
        var snapshot = CriarSnapshot(
            indiceJogadorAlvo: 0,
            alvoX: 50, alvoY: 34,
            bolaX: 50, bolaY: 34,
            posse: Possession.Mandante);

        var ctx1 = InvokePerceber(snapshot, 0);
        var ctx2 = InvokePerceber(snapshot, 0);

        Assert.Equal(ctx1, ctx2);
    }

    // ---------------------------------------------------------------
    // Verificação de struct pública
    // ---------------------------------------------------------------

    [Fact]
    public void PerceptionContext_DeveSerReadonlyRecordStruct()
    {
        var ctx1 = new PerceptionContext(
            distanciaBola: 5.0,
            direcaoBola: 0.5,
            distanciaGolAdversario: 50.0,
            distanciaGolProprio: 10.0,
            companheirosProximos: 2,
            adversariosProximos: 1,
            bolaEstaPropriaPosse: true,
            posX: 30.0,
            posY: 40.0,
            fadigaAtual: 25,
            isMandante: true);

        var ctx2 = new PerceptionContext(
            distanciaBola: 5.0,
            direcaoBola: 0.5,
            distanciaGolAdversario: 50.0,
            distanciaGolProprio: 10.0,
            companheirosProximos: 2,
            adversariosProximos: 1,
            bolaEstaPropriaPosse: true,
            posX: 30.0,
            posY: 40.0,
            fadigaAtual: 25,
            isMandante: true);

        Assert.Equal(ctx1, ctx2);
    }
}
