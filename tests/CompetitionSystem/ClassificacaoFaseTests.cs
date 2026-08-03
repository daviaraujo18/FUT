using System.Reflection;
using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.7 (Sprint 7): integração real de
/// <c>CompetitionSystem</c> com <c>Stats.ClassificacaoCalculator</c> —
/// primeiro consumidor de produção de <c>Stats</c> fora de teste, fechando
/// parcialmente o gap registrado ao final da Sprint 6.
/// </summary>
public class ClassificacaoFaseTests
{
    private static Confronto CriarConfronto(
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        FaseId faseId,
        int rodadaIndice) =>
        new(ConfrontoId.New(), mandanteId, visitanteId, "Brasileirão", faseId, rodadaIndice);

    private static MatchResult CriarResultado(int placarMandante, int placarVisitante) => new(
        placarFinal: new Score(placarMandante, placarVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));

    [Fact]
    public void RegistrarConfrontoEncerrado_TresConfrontosDoBrasileirao_ProduzClassificacaoEsperadaViaStats()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();
        var clubeD = ClubeParticipanteId.New();

        var classificacaoFase = new ClassificacaoFase(faseId);

        // Rodada 0: A (mandante) 2 x 0 B — vitória de A.
        var confronto1 = CriarConfronto(clubeA, clubeB, faseId, rodadaIndice: 0);
        var resultado1 = CriarResultado(2, 0);
        confronto1.RegistrarResultado(resultado1);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto1, resultado1);

        // Rodada 0: C (mandante) 1 x 1 D — empate.
        var confronto2 = CriarConfronto(clubeC, clubeD, faseId, rodadaIndice: 0);
        var resultado2 = CriarResultado(1, 1);
        confronto2.RegistrarResultado(resultado2);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto2, resultado2);

        // Rodada 1: B (mandante) 0 x 3 A — vitória de A novamente.
        var confronto3 = CriarConfronto(clubeB, clubeA, faseId, rodadaIndice: 1);
        var resultado3 = CriarResultado(0, 3);
        confronto3.RegistrarResultado(resultado3);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto3, resultado3);

        var classificacoes = classificacaoFase.Classificacoes;

        var classificacaoA = classificacoes[clubeA];
        Assert.Equal(6, classificacaoA.Pontos);
        Assert.Equal(2, classificacaoA.Vitorias);
        Assert.Equal(0, classificacaoA.Empates);
        Assert.Equal(0, classificacaoA.Derrotas);
        Assert.Equal(5, classificacaoA.GolsPro);
        Assert.Equal(0, classificacaoA.GolsContra);

        var classificacaoB = classificacoes[clubeB];
        Assert.Equal(0, classificacaoB.Pontos);
        Assert.Equal(0, classificacaoB.Vitorias);
        Assert.Equal(0, classificacaoB.Empates);
        Assert.Equal(2, classificacaoB.Derrotas);

        var classificacaoC = classificacoes[clubeC];
        Assert.Equal(1, classificacaoC.Pontos);
        Assert.Equal(1, classificacaoC.Empates);

        var classificacaoD = classificacoes[clubeD];
        Assert.Equal(1, classificacaoD.Pontos);
        Assert.Equal(1, classificacaoD.Empates);
    }

    [Fact]
    public void RegistrarConfrontoEncerrado_ConfrontoDeOutraFase_LancaExcecao()
    {
        var faseId = FaseId.New();
        var outraFaseId = FaseId.New();
        var classificacaoFase = new ClassificacaoFase(faseId);

        var confronto = CriarConfronto(ClubeParticipanteId.New(), ClubeParticipanteId.New(), outraFaseId, 0);
        var resultado = CriarResultado(1, 0);
        confronto.RegistrarResultado(resultado);

        Assert.Throws<ArgumentException>(() => classificacaoFase.RegistrarConfrontoEncerrado(confronto, resultado));
    }

    [Fact]
    public void RegistrarConfrontoEncerrado_ConfrontoAindaNaoEncerrado_LancaExcecao()
    {
        var faseId = FaseId.New();
        var classificacaoFase = new ClassificacaoFase(faseId);

        var confronto = CriarConfronto(ClubeParticipanteId.New(), ClubeParticipanteId.New(), faseId, 0);
        var resultado = CriarResultado(1, 0);

        // Confronto nunca teve RegistrarResultado chamado — permanece Agendado.
        Assert.Throws<InvalidOperationException>(() => classificacaoFase.RegistrarConfrontoEncerrado(confronto, resultado));
    }

    /// <summary>
    /// Teste de reflexão/arquitetura (critério de aceite da Tarefa 7.7):
    /// confirma que nenhum tipo público de <c>CompetitionSystem</c> expõe
    /// ou referencia <c>MatchState</c> (ou qualquer outro tipo
    /// <c>internal</c> do assembly <c>MatchEngine</c>), mesmo padrão de
    /// reflexão já usado em <c>EncapsulamentoTests</c>/<c>StatsEncapsulamentoTests</c>
    /// (Sprint 6, RN-06).
    /// </summary>
    [Fact]
    public void CompetitionSystem_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var competitionSystemAssembly = typeof(Confronto).Assembly;
        var matchEngineAssembly = typeof(EventoDePartida).Assembly;

        var tiposInternos = matchEngineAssembly.GetTypes()
            .Where(t => !t.IsPublic && !t.IsNestedPublic)
            .ToHashSet();

        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        var tiposPublicos = competitionSystemAssembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(metodo.ReturnType, tiposInternos);
                foreach (var parametro in metodo.GetParameters())
                {
                    Assert.DoesNotContain(parametro.ParameterType, tiposInternos);
                }
            }

            foreach (var construtor in tipoPublico.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                foreach (var parametro in construtor.GetParameters())
                {
                    Assert.DoesNotContain(parametro.ParameterType, tiposInternos);
                }
            }

            foreach (var propriedade in tipoPublico.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(propriedade.PropertyType, tiposInternos);
            }

            foreach (var campo in tipoPublico.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(campo.FieldType, tiposInternos);
            }
        }
    }

    /// <summary>
    /// Confirma explicitamente que <c>MatchState</c> não é alcançável por
    /// nenhum tipo público de <c>CompetitionSystem</c> — complementa o teste
    /// acima com a checagem direta do tipo que a Tarefa 7.7 proíbe (RN-09/RN-06).
    /// </summary>
    [Fact]
    public void MatchState_NaoEAlcancavelPorNenhumTipoPublicoDoCompetitionSystem()
    {
        var matchEngineAssembly = typeof(EventoDePartida).Assembly;
        var matchStateType = matchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);
        Assert.False(matchStateType!.IsPublic);

        var competitionSystemAssembly = typeof(Confronto).Assembly;
        var proibido = new HashSet<Type> { matchStateType! };
        var tiposPublicos = competitionSystemAssembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(metodo.ReturnType, proibido);
                foreach (var parametro in metodo.GetParameters())
                {
                    Assert.DoesNotContain(parametro.ParameterType, proibido);
                }
            }
        }
    }
}
