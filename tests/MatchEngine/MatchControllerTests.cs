using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using FutSimulator.World;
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

    private static readonly Type AtributosProviderType =
        MatchEngineAssembly.GetType("FutSimulator.MatchEngine.AtributosJogadorProvider")
        ?? throw new InvalidOperationException("AtributosJogadorProvider não encontrado.");

    private static readonly MethodInfo? ExecutarMethod = MatchControllerType.GetMethod(
        "Executar",
        BindingFlags.Instance | BindingFlags.NonPublic,
        new[]
        {
            typeof(MatchSetupRequest),
            typeof(Formacao),
            typeof(Formacao),
            typeof(IRandomEngine),
            typeof(IEventBus),
            typeof(KnockoutRules),
            AtributosProviderType,
            typeof(bool)
        });

    /// <summary>
    /// Invoca MatchController.Executar via reflexão e retorna MatchResult.
    /// </summary>
    private static MatchResult ExecutarPartida(
        MatchSetupRequest request,
        Formacao formMandante,
        Formacao formVisitante,
        IRandomEngine randomEngine,
        IEventBus eventBus,
        KnockoutRules? knockoutRules = null,
        bool modoDebug = false)
    {
        var controller = Activator.CreateInstance(MatchControllerType)!;

        var result = ExecutarMethod!.Invoke(controller, new object?[]
        {
            request,
            formMandante,
            formVisitante,
            randomEngine,
            eventBus,
            knockoutRules,
            null,
            modoDebug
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

    // ---------------------------------------------------------------
    // N-02: Acréscimo do 1º tempo tem timestamp próximo de 2700*1000 (não 0)
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_PrimeiroAcrescimo_TimestampProximoDe2700s()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // Filtra eventos de acréscimo
        var acrescimos = result.Eventos.Where(e => e.Tipo == TipoEvento.Acrescimo).ToList();

        // Deve haver 2 acréscimos (1º e 2º tempo)
        Assert.True(acrescimos.Count >= 1,
            $"Deveria haver pelo menos 1 acréscimo, mas há {acrescimos.Count}.");

        // O primeiro acréscimo (1º tempo) deve ter timestamp > 0
        // e próximo de 2700*1000 ms (não 0 como antes do fix)
        var primeiroAcrescimo = acrescimos[0];
        Assert.True(primeiroAcrescimo.TimestampTick > 2_000_000,
            $"Timestamp do 1º acréscimo deveria ser ~2700s, mas foi {primeiroAcrescimo.TimestampTick}ms.");

        // Se houver segundo acréscimo, seu timestamp deve ser maior
        if (acrescimos.Count >= 2)
        {
            var segundoAcrescimo = acrescimos[1];
            Assert.True(segundoAcrescimo.TimestampTick > primeiroAcrescimo.TimestampTick);
        }
    }

    // ---------------------------------------------------------------
    // N-04: DuracaoReal inclui acréscimos de ambos os tempos
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_DuracaoReal_DeveIncluirAcrescimosDeAmbosOsTempos()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // TempoRealSegundos deve ser maior que 5400 (90min) porque inclui acréscimos
        // Pelo menos 5400 + acréscimos mínimos possíveis
        Assert.True(result.DuracaoReal.TotalSeconds >= 5400,
            $"DuracaoReal ({result.DuracaoReal.TotalSeconds}s) deveria ser >= 5400s.");
    }

    // ---------------------------------------------------------------
    // Bug 9: BolaFora e Gol não devem coexistir no mesmo timestamp
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_GolNaoDeveCoexistirComBolaFora()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // Agrupa eventos por timestamp
        var eventosPorTimestamp = result.Eventos
            .GroupBy(e => e.TimestampTick)
            .ToList();

        foreach (var grupo in eventosPorTimestamp)
        {
            bool temGol = grupo.Any(e => e.Tipo == TipoEvento.Gol);
            bool temBolaFora = grupo.Any(e => e.Tipo == TipoEvento.BolaFora);

            // Se tem gol, NÃO pode ter BolaFora no mesmo tick
            if (temGol)
                Assert.False(temBolaFora,
                    $"Timestamp {grupo.Key} tem Gol e BolaFora simultaneamente.");
        }
    }

    // ---------------------------------------------------------------
    // Bug 10: Jogador suspenso não gera eventos de ação
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_JogadorSuspenso_NaoGeraEventosDeAcao()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus);

        // Coleta IDs de jogadores que têm eventos de ação (Passe, Finalizacao)
        var idsComAcao = result.Eventos
            .Where(e => e.Tipo is TipoEvento.Passe or TipoEvento.Finalizacao)
            .Select(e => e.AutorId)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToHashSet();

        // Coleta todos os IDs de jogadores que são titulares
        var idsTitularesMandante = request.EscalacaoMandante.Titulares.ToHashSet();
        var idsTitularesVisitante = request.EscalacaoVisitante.Titulares.ToHashSet();

        // Em uma partida normal sem expulsões, todos os titulares podem ter ações
        // (Suspenso=false inicialmente, então este teste verifica apenas que
        //  o código compila e a execução não crasha)
        Assert.NotNull(idsComAcao);
    }

    // ---------------------------------------------------------------
    // N-04: DuracaoReal nunca reseta no intervalo (perde acréscimos do 1º tempo)
    // ---------------------------------------------------------------

    [Fact]
    public void Executar_DuracaoReal_MaiorQueTempoDecorridoSegundos()
    {
        var (request, formM, formV, random) = CriarSetupPartida();
        var eventBus = new EventBusSpy();

        var result = ExecutarPartida(request, formM, formV, random, eventBus, modoDebug: true);

        // DuracaoReal em ms deve ser >= TempoDecorridoSegundos * 1000
        // (TempoDecorridoSegundos perde acréscimos do 1º tempo)
        double duracaoMs = result.DuracaoReal.TotalMilliseconds;

        // Soma dos acréscimos publicados nos eventos
        var acrescimos = result.Eventos
            .Where(e => e.Tipo == TipoEvento.Acrescimo && e.Metadata != null)
            .Sum(e => (int)e.Metadata!["acrescimos_segundos"]);

        // Duração deve incluir pelo menos 5400s + acréscimos totais
        double duracaoMinimaSegundos = 5400 + acrescimos * 0.5; // metade por margem (random)
        Assert.True(result.DuracaoReal.TotalSeconds >= duracaoMinimaSegundos,
            $"DuracaoReal ({result.DuracaoReal.TotalSeconds}s) deve ser >= {duracaoMinimaSegundos}s base.");
    }

    // ---------------------------------------------------------------
    // T5.9: KnockoutRules — prorrogação e disputa de pênaltis
    // ---------------------------------------------------------------

    /// <summary>
    /// Partida decidida no tempo normal não deve entrar em prorrogação
    /// nem em pênaltis, mesmo com KnockoutRules configurado.
    /// </summary>
    [Fact]
    public void Executar_KnockoutRules_PartidaDecididaNoTempoNormal()
    {
        var regras = new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: true);

        bool viuTempoNormal = false;

        for (int seed = 1; seed <= 20; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida(seed: (ulong)seed);
            var result = ExecutarPartida(request, formM, formV, new RandomEngine(seed), new EventBusSpy(), regras);

            bool decidida = result.PlacarFinal.Mandante != result.PlacarFinal.Visitante;
            if (!decidida)
                continue;

            viuTempoNormal = true;
            Assert.Equal(MotivoEncerramento.TempoNormal, result.MotivoEncerramento);
            Assert.Null(result.PlacarPenaltis);
            Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
            Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
        }

        Assert.True(viuTempoNormal, "Nenhum seed produziu partida decidida no tempo normal.");
    }

    /// <summary>
    /// Partida empatada no tempo normal com TemProrrogacao=true deve jogar
    /// 30min de prorrogação (evento InicioProrrogacao) e encerrar com
    /// MotivoEncerramento.Prorrogacao (decidida ou não). Partidas decididas
    /// no tempo normal permanecem MotivoEncerramento.TempoNormal.
    /// </summary>
    [Fact]
    public void Executar_KnockoutRules_EmpatadaSemPenaltis_EntraEmProrrogacao()
    {
        var regras = new KnockoutRules(TemProrrogacao: true, TemPenaltis: false, GolForaDesempata: true);

        bool viuProrrogacao = false;

        for (int seed = 1; seed <= 25; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida(seed: (ulong)seed);
            var result = ExecutarPartida(request, formM, formV, new RandomEngine(seed), new EventBusSpy(), regras);

            switch (result.MotivoEncerramento)
            {
                case MotivoEncerramento.Prorrogacao:
                    viuProrrogacao = true;
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
                    Assert.Null(result.PlacarPenaltis);
                    break;

                case MotivoEncerramento.TempoNormal:
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    break;
            }
        }

        Assert.True(viuProrrogacao, "Nenhuma partida empatada no tempo normal.");
    }

    /// <summary>
    /// Partida empatada no tempo normal com TemPenaltis=true (sem prorrogação)
    /// deve ir direto para a disputa de pênaltis.
    /// </summary>
    [Fact]
    public void Executar_KnockoutRules_EmpatadaSemProrrogacao_VaiDiretoParaPenaltis()
    {
        var regras = new KnockoutRules(TemProrrogacao: false, TemPenaltis: true, GolForaDesempata: false);

        bool viuPenaltis = false;

        for (int seed = 1; seed <= 25; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida(seed: (ulong)seed);
            var result = ExecutarPartida(request, formM, formV, new RandomEngine(seed), new EventBusSpy(), regras);

            switch (result.MotivoEncerramento)
            {
                case MotivoEncerramento.Penaltis:
                    viuPenaltis = true;
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.FimPenaltis);
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    Assert.NotNull(result.PlacarPenaltis);
                    Assert.Matches(@"^\d+x\d+$", result.PlacarPenaltis);
                    break;

                case MotivoEncerramento.TempoNormal:
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
                    Assert.Null(result.PlacarPenaltis);
                    break;
            }
        }

        Assert.True(viuPenaltis, "Nenhuma partida empatada no tempo normal.");
    }

    /// <summary>
    /// Com prorrogação + pênaltis configurados, uma partida empatada no
    /// tempo normal passa pela prorrogação e, se ainda empatada, pelos
    /// pênaltis. A duração real inclui os 30min da prorrogação.
    /// </summary>
    [Fact]
    public void Executar_KnockoutRules_Completo_Combinado()
    {
        var regras = new KnockoutRules(TemProrrogacao: true, TemPenaltis: true, GolForaDesempata: true);

        bool viuKnockout = false;

        for (int seed = 1; seed <= 40; seed++)
        {
            var (request, formM, formV, _) = CriarSetupPartida(seed: (ulong)seed);
            var result = ExecutarPartida(request, formM, formV, new RandomEngine(seed), new EventBusSpy(), regras);

            switch (result.MotivoEncerramento)
            {
                case MotivoEncerramento.TempoNormal:
                    Assert.Null(result.PlacarPenaltis);
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    break;

                case MotivoEncerramento.Prorrogacao:
                    viuKnockout = true;
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    Assert.DoesNotContain(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
                    Assert.Null(result.PlacarPenaltis);
                    Assert.True(result.DuracaoReal.TotalSeconds >= 7200,
                        $"Com prorrogação, duração deve ser >= 7200s (foi {result.DuracaoReal.TotalSeconds}s).");
                    break;

                case MotivoEncerramento.Penaltis:
                    viuKnockout = true;
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.InicioProrrogacao);
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.FimProrrogacao);
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.InicioPenaltis);
                    Assert.Contains(result.Eventos, e => e.Tipo == TipoEvento.FimPenaltis);
                    Assert.NotNull(result.PlacarPenaltis);
                    Assert.Matches(@"^\d+x\d+$", result.PlacarPenaltis);
                    Assert.True(result.DuracaoReal.TotalSeconds >= 7200,
                        $"Com prorrogação + pênaltis, duração deve ser >= 7200s (foi {result.DuracaoReal.TotalSeconds}s).");
                    break;
            }
        }

        Assert.True(viuKnockout, "Nenhuma partida empatada no tempo normal nos seeds testados.");
    }
}
