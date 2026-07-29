using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.MatchEngine;

/// <summary>
/// Testes para o <c>MatchController</c> (classe internal) que orquestra
/// a partida completa: setup → tick loop → encerramento → MatchResult.
/// Usa reflexão para acessar métodos internos (padrão do projeto).
/// </summary>
public class MatchControllerTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(BallState).Assembly;

    private static readonly Type MatchControllerType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchController")
        ?? throw new InvalidOperationException("MatchController não encontrado.");

    private static readonly MethodInfo? ExecutarMethod = MatchControllerType.GetMethod(
        "Executar",
        BindingFlags.Instance | BindingFlags.NonPublic,
        new[]
        {
            typeof(MatchSetupRequest),
            typeof(Formacao),
            typeof(Formacao),
            typeof(IRandomEngine),
            typeof(IEventBus)
        });

    /// <summary>
    /// Invoca MatchController.Executar via reflexão e retorna MatchResult.
    /// </summary>
    private static MatchResult ExecutarPartida(
        MatchSetupRequest request,
        Formacao formMandante,
        Formacao formVisitante,
        IRandomEngine randomEngine,
        IEventBus eventBus)
    {
        var controller = Activator.CreateInstance(MatchControllerType)!;

        var result = ExecutarMethod!.Invoke(controller, new object[]
        {
            request,
            formMandante,
            formVisitante,
            randomEngine,
            eventBus
        });

        return (MatchResult)result!;
    }

    // ---------------------------------------------------------------
    // Setup
    // ---------------------------------------------------------------

    /// <summary>
    /// Cria um setup básico de partida com formações 4-4-2.
    /// </summary>
    internal static (MatchSetupRequest request, Formacao formMandante, Formacao formVisitante, IRandomEngine random)
        CriarSetupPartida(string nomeFormacao = "4-4-2", ulong seed = 12345UL)
    {
        var formMResult = Formacao.Criar(nomeFormacao);
        var formVResult = Formacao.Criar(nomeFormacao);
        Assert.True(formMResult.IsSuccess);
        Assert.True(formVResult.IsSuccess);

        var formMandante = formMResult.Value;
        var formVisitante = formVResult.Value;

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
            MatchSeed: seed,
            PartidaIndex: 0);

        var random = new RandomEngine(42);

        return (request, formMandante, formVisitante, random);
    }

    // ---------------------------------------------------------------
    // Teste 11: Partida executada do início ao fim sem exceções
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_PartidaCompleta_NaoLancaExcecao()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var exception = Record.Exception(() =>
            ExecutarPartida(request, formM, formV, random, eventBus));

        Assert.Null(exception);
    }

    // ---------------------------------------------------------------
    // Teste 12: MatchResult retornado com eventos não-vazios
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_MatchResult_DeveRetornarEventosNaoVazios()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        Assert.NotEmpty(result.Eventos);
    }

    // ---------------------------------------------------------------
    // Teste 13: Placar pode ser 0x0 ou alterado
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_Placar_DeveSerZeroAZeroOuAlterado()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // Placar deve ser válido (nenhum negativo)
        Assert.True(result.PlacarFinal.Mandante >= 0);
        Assert.True(result.PlacarFinal.Visitante >= 0);
    }

    // ---------------------------------------------------------------
    // Teste 14: Eventos publicados no EventBus são os mesmos do log interno
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_EventosDoEventBus_DevemSerMesmosDoMatchResult()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        var eventosDoBus = eventBus.PublishedEvents.Cast<EventoDePartida>().ToList();

        Assert.Equal(result.Eventos.Count, eventosDoBus.Count);

        for (int i = 0; i < result.Eventos.Count; i++)
        {
            Assert.Equal(result.Eventos[i], eventosDoBus[i]);
        }
    }

    // ---------------------------------------------------------------
    // Teste adicional: Eventos de apito inicial e final
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_DeveConterApitoInicialEApitoFinal()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.ApitoInicial);
        Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.ApitoFinal);
    }

    // ---------------------------------------------------------------
    // Teste: Total de eventos razoável
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_QuantidadeDeEventos_DeveSerRazoavel()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // Uma partida completa tem pelo menos 5 eventos (ApitoInicial, Acrescimo1,
        // InicioSegundoTempo, Acrescimo2, ApitoFinal)
        Assert.True(result.Eventos.Count >= 5,
            $"Esperava pelo menos 5 eventos, mas obteve {result.Eventos.Count}.");
    }

    // ---------------------------------------------------------------
    // Teste: Partida com seeds diferentes produz resultados diferentes
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_SeedsDiferentes_ResultadosDiferentes()
    {
        var (request1, formM1, formV1, _) = CriarSetupPartida(seed: 11111UL);
        var (request2, formM2, formV2, _) = CriarSetupPartida(seed: 22222UL);

        var random1 = new RandomEngine(100);
        var random2 = new RandomEngine(200);
        var bus1 = new EventBusSpy();
        var bus2 = new EventBusSpy();

        var result1 = ExecutarPartida(request1, formM1, formV1, random1, bus1);
        var result2 = ExecutarPartida(request2, formM2, formV2, random2, bus2);

        // Com seeds diferentes, a probabilidade de resultados idênticos é ínfima
        bool mesmoPlacar = result1.PlacarFinal == result2.PlacarFinal;
        bool mesmaQtdEventos = result1.Eventos.Count == result2.Eventos.Count;

        // Pelo menos um dos dois deve ser diferente (alta probabilidade)
        Assert.False(mesmoPlacar && mesmaQtdEventos,
            "Resultados com seeds diferentes provavelmente deveriam ser diferentes.");
    }

    // ---------------------------------------------------------------
    // Teste: TotalTicksExecutados positivo
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_TotalTicks_DeveSerPositivo()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        Assert.True(result.TotalTicksExecutados > 0);
    }

    // ---------------------------------------------------------------
    // Teste: DuraçãoReal positiva
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_DuracaoReal_DeveSerPositiva()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        Assert.True(result.DuracaoReal.TotalSeconds > 0);
    }

    // ---------------------------------------------------------------
    // Teste: MotivoEncerramento é TempoNormal
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_MotivoEncerramento_DeveSerTempoNormal()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        Assert.Equal(MotivoEncerramento.TempoNormal, result.MotivoEncerramento);
    }

    // ---------------------------------------------------------------
    // Teste: Várias formações funcionam
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("4-4-2")]
    [InlineData("4-3-3")]
    [InlineData("3-5-2")]
    public void Executar_ComDiferentesFormacoes_NaoLancaExcecao(string nomeFormacao)
    {
        var (request, formM, formV, random) = CriarSetupPartida(nomeFormacao);
        var eventBus = new EventBusSpy();

        var exception = Record.Exception(() =>
            ExecutarPartida(request, formM, formV, random, eventBus));

        Assert.Null(exception);
    }
}
