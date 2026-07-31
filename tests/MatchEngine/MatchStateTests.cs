using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para <c>MatchState</c> (classe internal).
/// Usa reflexão para acessar métodos internos, validando ao mesmo tempo
/// o encapsulamento (criterio 11) e o comportamento (criterios 7-10).
/// </summary>
public class MatchStateTests
{
    // ---------------------------------------------------------------
    // Helpers de reflexão — acessam tipos internal do MatchEngine
    // ---------------------------------------------------------------

    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type MatchStateType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState")
        ?? throw new InvalidOperationException("Tipo MatchState não encontrado no assembly MatchEngine.");

    /// <summary>
    /// Invoca <c>MatchState.Criar(request, formMandante, formVisitante, random)</c>
    /// via reflexão e retorna a instância criada.
    /// </summary>
    private static object CriarMatchState(
        MatchSetupRequest request,
        Formacao formMandante,
        Formacao formVisitante,
        IRandomEngine random)
    {
        var metodoCriar = MatchStateType.GetMethod(
            "Criar",
            BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(MatchSetupRequest), typeof(Formacao), typeof(Formacao), typeof(IRandomEngine) })
            ?? throw new InvalidOperationException("Método MatchState.Criar não encontrado.");

        return metodoCriar.Invoke(null, new object[] { request, formMandante, formVisitante, random })!;
    }

    /// <summary>
    /// Lê uma propriedade pública da instância de MatchState via reflexão.
    /// </summary>
    private static T LerPropriedade<T>(object matchState, string nomePropriedade)
    {
        var prop = MatchStateType.GetProperty(nomePropriedade)
            ?? throw new InvalidOperationException($"Propriedade {nomePropriedade} não encontrada em MatchState.");
        return (T)prop.GetValue(matchState)!;
    }

    /// <summary>
    /// Invoca <c>MatchState.ClonarParaPercepcao()</c> via reflexão.
    /// </summary>
    private static MatchSnapshot ClonarSnapshot(object matchState)
    {
        var metodo = MatchStateType.GetMethod(
            "ClonarParaPercepcao",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Método ClonarParaPercepcao não encontrado.");

        return (MatchSnapshot)metodo.Invoke(matchState, null)!;
    }

    /// <summary>
    /// Define uma propriedade pública com setter internal via reflexão.
    /// </summary>
    private static void DefinirPropriedade<T>(object matchState, string nomePropriedade, T valor)
    {
        var prop = MatchStateType.GetProperty(nomePropriedade)
            ?? throw new InvalidOperationException($"Propriedade {nomePropriedade} não encontrada em MatchState.");
        prop.SetValue(matchState, valor);
    }

    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    private static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupBasico(string nomeFormacao = "4-4-2")
    {
        var formMandResult = Formacao.Criar(nomeFormacao);
        var formVisResult = Formacao.Criar(nomeFormacao);
        var formMandante = formMandResult.Value;
        var formVisitante = formVisResult.Value;

        var titularesMandante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesMandante[i] = JogadorId.From($"mand_t_{i}");

        var reservasMandante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasMandante[i] = JogadorId.From($"mand_r_{i}");

        var titularesVisitante = new JogadorId[11];
        for (int i = 0; i < 11; i++)
            titularesVisitante[i] = JogadorId.From($"vis_t_{i}");

        var reservasVisitante = new JogadorId[9];
        for (int i = 0; i < 9; i++)
            reservasVisitante[i] = JogadorId.From($"vis_r_{i}");

        var escMand = Escalacao.Criar(titularesMandante, reservasMandante, titularesMandante[0]);
        var escVis = Escalacao.Criar(titularesVisitante, reservasVisitante, titularesVisitante[0]);

        Assert.True(escMand.IsSuccess);
        Assert.True(escVis.IsSuccess);

        var request = new MatchSetupRequest(
            MandanteId: ClubeParticipanteId.New(),
            VisitanteId: ClubeParticipanteId.New(),
            EscalacaoMandante: escMand.Value,
            EscalacaoVisitante: escVis.Value,
            TeamIdentityMandante: TeamIdentity.Default,
            TeamIdentityVisitante: TeamIdentity.Default,
            MatchSeed: 12345UL,
            PartidaIndex: 0);

        var random = new RandomEngine(42);

        return (request, formMandante, formVisitante, random);
    }

    // ---------------------------------------------------------------
    // Factory — posicionamento
    // ---------------------------------------------------------------

    [Fact]
    public void Criar_DeveRetornarStateCom22Jogadores()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);

        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        Assert.Equal(22, jogadores.Length);
    }

    [Fact]
    public void Criar_JogadoresMandante_DevemEstarNoLadoEsquerdo()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        for (int i = 0; i < 11; i++)
        {
            Assert.True(jogadores[i].EmCampo,
                $"Mandante[{i}] deveria estar em campo.");
            Assert.InRange(jogadores[i].X, 5, 35);
        }
    }

    [Fact]
    public void Criar_JogadoresVisitante_DevemEstarNoLadoDireito()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        for (int i = 11; i < 22; i++)
        {
            Assert.True(jogadores[i].EmCampo,
                $"Visitante[{i}] deveria estar em campo.");
            Assert.InRange(jogadores[i].X, 65, 95);
        }
    }

    [Fact]
    public void Criar_JogadoresMandanteNaoSuspensos()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        for (int i = 0; i < 11; i++)
            Assert.False(jogadores[i].Suspenso);
    }

    [Fact]
    public void Criar_Bola_DeveEstarNoCentroParada()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var bola = LerPropriedade<BallState>(state, "Bola");

        Assert.Equal(50, bola.X);
        Assert.Equal(34, bola.Y);
        Assert.Equal(0, bola.VelocidadeX);
        Assert.Equal(0, bola.VelocidadeY);
        Assert.False(bola.ComBola);
        Assert.Null(bola.UltimoToque);
    }

    [Fact]
    public void Criar_Placar_DeveSerZeroAZero()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var placar = LerPropriedade<Score>(state, "Placar");

        Assert.Equal(0, placar.Mandante);
        Assert.Equal(0, placar.Visitante);
    }

    [Fact]
    public void Criar_Clock_DeveEstarNoPrimeiroTempo()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var relogio = LerPropriedade<Clock>(state, "Relogio");

        Assert.True(relogio.PrimeiroTempo);
        Assert.Equal(0, relogio.TempoDecorridoSegundos);
        Assert.False(relogio.PartidaEncerrada);
    }

    [Fact]
    public void Criar_Posse_DeveSerNenhum()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var posse = LerPropriedade<Possession>(state, "Posse");

        Assert.Equal(Possession.Nenhum, posse);
    }

    [Fact]
    public void Criar_EventosTickCorrente_DeveEstarVazio()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);
        var eventos = LerPropriedade<List<EventoDePartida>>(state, "EventosTickCorrente");

        Assert.NotNull(eventos);
        Assert.Empty(eventos);
    }

    // ---------------------------------------------------------------
    // Factory — variações de formação
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("4-4-2")]
    [InlineData("4-3-3")]
    [InlineData("3-5-2")]
    [InlineData("4-2-3-1")]
    [InlineData("4-1-4-1")]
    public void Criar_ComDiferentesFormacoes_DevePosicionar22Jogadores(string nomeFormacao)
    {
        var (request, formM, formV, random) = CriarSetupBasico(nomeFormacao);
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        Assert.Equal(22, jogadores.Length);

        for (int i = 0; i < 22; i++)
            Assert.True(jogadores[i].EmCampo);
    }

    // ---------------------------------------------------------------
    // Snapshot — MatchSnapshot
    // ---------------------------------------------------------------

    [Fact]
    public void ClonarParaPercepcao_DeveRetornarSnapshotComMesmosValores()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);

        var bola = LerPropriedade<BallState>(state, "Bola");
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");
        var placar = LerPropriedade<Score>(state, "Placar");
        var relogio = LerPropriedade<Clock>(state, "Relogio");
        var posse = LerPropriedade<Possession>(state, "Posse");

        var snapshot = ClonarSnapshot(state);

        Assert.Equal(bola, snapshot.Bola);
        Assert.Equal(placar, snapshot.Placar);
        Assert.Equal(relogio, snapshot.Relogio);
        Assert.Equal(posse, snapshot.Posse);
        Assert.Equal(jogadores.Length, snapshot.Jogadores.Count);

        for (int i = 0; i < jogadores.Length; i++)
            Assert.Equal(jogadores[i], snapshot.Jogadores[i]);
    }

    [Fact]
    public void ClonarParaPercepcao_SnapshotNaoDeveSerAfetadoPorMutacoes()
    {
        var (request, formM, formV, random) = CriarSetupBasico();
        var state = CriarMatchState(request, formM, formV, random);

        var snapshot = ClonarSnapshot(state);

        // Mutar o MatchState via reflexão
        var placarOriginal = LerPropriedade<Score>(state, "Placar");
        DefinirPropriedade(state, "Placar", placarOriginal.IncrementarMandante());

        var bolaOriginal = LerPropriedade<BallState>(state, "Bola");
        DefinirPropriedade(state, "Bola", bolaOriginal with { X = 60, Y = 40 });

        // Snapshot não deve refletir as mutações
        Assert.Equal(0, snapshot.Placar.Mandante);
        Assert.Equal(50, snapshot.Bola.X);
        Assert.Equal(34, snapshot.Bola.Y);
    }

    // ---------------------------------------------------------------
    // N-05: Jogadores de posições laterais/pontas devem ficar dentro de Y=0-68
    // ---------------------------------------------------------------

    [Fact]
    public void Criar_TodosJogadores_DevemTerYDentroDoLimite68()
    {
        var (request, formM, formV, random) = CriarSetupBasico("4-4-2");
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        for (int i = 0; i < 22; i++)
        {
            Assert.InRange(jogadores[i].Y, 0.0, 68.0);
        }
    }

    [Fact]
    public void Criar_LateralEsquerdo_DeveTerYDentroDoLimite68()
    {
        // 4-4-2: LateralEsquerdo é o 5º slot (índice 4 no mandante, 15 no visitante)
        var (request, formM, formV, random) = CriarSetupBasico("4-4-2");
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // LateralEsquerdo mandante (índice 4) e visitante (índice 15)
        Assert.InRange(jogadores[4].Y, 0.0, 68.0);
        Assert.InRange(jogadores[15].Y, 0.0, 68.0);
    }

    [Fact]
    public void Criar_EmFormacao433_PontaEsquerdaDeveTerYDentroDoLimite68()
    {
        // 4-3-3: inclui PontaEsquerda (slot analysis manual para verificar)
        var (request, formM, formV, random) = CriarSetupBasico("4-3-3");
        var state = CriarMatchState(request, formM, formV, random);
        var jogadores = LerPropriedade<PlayerState[]>(state, "Jogadores");

        // Todos os jogadores em qualquer formação devem estar em Y 0-68
        for (int i = 0; i < 22; i++)
        {
            Assert.InRange(jogadores[i].Y, 0.0, 68.0);
        }
    }

    // ---------------------------------------------------------------
    // Encapsulamento — reflexão
    // ---------------------------------------------------------------

    [Fact]
    public void TesteDeReflexao_MatchStateNaoEPublico()
    {
        Assert.False(MatchStateType.IsPublic);
        Assert.True(MatchStateType.IsNotPublic);
    }

    [Fact]
    public void TesteDeReflexao_BallStateEPublico()
    {
        Assert.True(typeof(BallState).IsPublic);
    }

    [Fact]
    public void TesteDeReflexao_PlayerStateEPublico()
    {
        Assert.True(typeof(PlayerState).IsPublic);
    }

    [Fact]
    public void TesteDeReflexao_MatchSnapshotEPublico()
    {
        Assert.True(typeof(MatchSnapshot).IsPublic);
    }

    [Fact]
    public void TesteDeReflexao_ScoreEPublico()
    {
        Assert.True(typeof(Score).IsPublic);
    }

    [Fact]
    public void TesteDeReflexao_ClockEPublico()
    {
        Assert.True(typeof(Clock).IsPublic);
    }

    [Fact]
    public void TesteDeReflexao_PossessionEPublico()
    {
        Assert.True(typeof(Possession).IsPublic);
    }
}
