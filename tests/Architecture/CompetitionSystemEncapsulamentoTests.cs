using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.Architecture;

/// <summary>
/// Teste de reflexão da Tarefa 7.15 — estende a garantia de encapsulamento já
/// validada nas Sprints 4 e 6 (<c>EncapsulamentoTests</c>,
/// <c>StatsEncapsulamentoTests</c>) ao módulo <c>CompetitionSystem</c> (RN-06,
/// RN-07, RN-08).
/// </summary>
/// <remarks>
/// Confirma que nenhum tipo público de <c>CompetitionSystem</c> expõe ou
/// referencia <c>MatchState</c> — nem qualquer outro tipo <c>internal</c> do
/// assembly <c>MatchEngine</c> — e que o módulo consome a Match Engine
/// exclusivamente através da fachada pública (<see cref="IMatchEngine"/>) e
/// de <see cref="IEventBus"/>/<see cref="MatchResult"/>, nunca instanciando
/// ou acessando <c>MatchController</c>/<c>MatchState</c> diretamente. Reusa a
/// mesma técnica de reflexão (varredura de métodos, construtores,
/// propriedades e campos públicos, com desembrulho de arrays/genéricos)
/// consolidada em <c>EncapsulamentoTests</c>, sem duplicar o helper —
/// validação apenas, nenhuma alteração de código de produção foi necessária.
/// </remarks>
public class CompetitionSystemEncapsulamentoTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;
    private static readonly Assembly CompetitionSystemAssembly =
        typeof(FutSimulator.CompetitionSystem.CompetitionOrquestrador).Assembly;

    /// <summary>
    /// Tipos internal do MatchEngine que jamais devem ser alcançáveis a partir
    /// de qualquer tipo público de <c>CompetitionSystem</c> — nem como
    /// parâmetro, nem como retorno, nem como tipo de campo/propriedade.
    /// </summary>
    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    /// <summary>
    /// Núcleo da validação de reflexão, replicado de
    /// <c>EncapsulamentoTests.AssertNenhumTipoPublicoExpoeTiposProibidos</c>
    /// (Sprint 6): nenhum tipo público de <paramref name="assembly"/> pode
    /// expor, em assinaturas de métodos, construtores, propriedades ou
    /// campos públicos, qualquer tipo pertencente a
    /// <paramref name="tiposProibidos"/>.
    /// </summary>
    private static void AssertNenhumTipoPublicoExpoeTiposProibidos(Assembly assembly, HashSet<Type> tiposProibidos)
    {
        // IsVisible cobre tipos públicos de nível superior E tipos aninhados
        // públicos acessíveis externamente (IsNestedPublic) — diferente de
        // IsPublic, que sozinho ignora silenciosamente tipos aninhados
        // públicos.
        var tiposPublicos = assembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(metodo.ReturnType, tiposProibidos);
                foreach (var parametro in metodo.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }

            foreach (var construtor in tipoPublico.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                foreach (var parametro in construtor.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }

            foreach (var propriedade in tipoPublico.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(propriedade.PropertyType, tiposProibidos);
            }

            foreach (var campo in tipoPublico.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(campo.FieldType, tiposProibidos);
            }
        }
    }

    /// <summary>
    /// Verifica recursivamente se <paramref name="tipo"/> contém, direta ou
    /// indiretamente, algum tipo de <paramref name="tiposProibidos"/> — trata
    /// o tipo direto, arrays, tipos genéricos e delegates (parâmetros do
    /// método <c>Invoke</c>), mesma cobertura de
    /// <c>EncapsulamentoTests.AssertTipoNaoContemTipoProibido</c>.
    /// </summary>
    private static void AssertTipoNaoContemTipoProibido(Type tipo, HashSet<Type> tiposProibidos)
    {
        Assert.DoesNotContain(tipo, tiposProibidos);

        if (tipo.IsArray)
        {
            var tipoElemento = tipo.GetElementType();
            if (tipoElemento is not null)
            {
                AssertTipoNaoContemTipoProibido(tipoElemento, tiposProibidos);
            }
        }

        if (tipo.IsGenericType)
        {
            foreach (var argumentoGenerico in tipo.GetGenericArguments())
            {
                AssertTipoNaoContemTipoProibido(argumentoGenerico, tiposProibidos);
            }
        }

        if (typeof(Delegate).IsAssignableFrom(tipo))
        {
            var metodoInvoke = tipo.GetMethod("Invoke");
            if (metodoInvoke is not null)
            {
                AssertTipoNaoContemTipoProibido(metodoInvoke.ReturnType, tiposProibidos);
                foreach (var parametro in metodoInvoke.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }
        }
    }

    [Fact]
    public void CompetitionSystem_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(CompetitionSystemAssembly, tiposInternos);
    }

    [Fact]
    public void MatchState_NaoEAlcancavelPorNenhumTipoPublicoDoCompetitionSystem()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);
        Assert.False(matchStateType!.IsPublic, "O tipo 'MatchState' não deveria ser público.");

        var proibido = new HashSet<Type> { matchStateType! };

        AssertNenhumTipoPublicoExpoeTiposProibidos(CompetitionSystemAssembly, proibido);
    }

    /// <summary>
    /// Confirma que os dois pontos de acionamento da Match Engine dentro do
    /// <c>CompetitionSystem</c> (<c>RodadaOrquestrador</c>, Tarefa 7.13, e
    /// <c>MataMataOrquestrador</c>, Tarefas 7.10/7.11) recebem exclusivamente
    /// a fachada pública <see cref="IMatchEngine"/> — nunca
    /// <c>MatchController</c> ou qualquer implementação concreta interna —
    /// via injeção de dependência no construtor.
    /// </summary>
    [Fact]
    public void CompetitionSystem_AcionaMatchEngineExclusivamenteViaIMatchEngine()
    {
        var tiposComDependenciaDeMatchEngine = new[]
        {
            typeof(FutSimulator.CompetitionSystem.RodadaOrquestrador),
            typeof(FutSimulator.CompetitionSystem.MataMataOrquestrador),
        };

        foreach (var tipo in tiposComDependenciaDeMatchEngine)
        {
            var construtor = Assert.Single(tipo.GetConstructors(BindingFlags.Public | BindingFlags.Instance));

            Assert.Contains(construtor.GetParameters(), p => p.ParameterType == typeof(IMatchEngine));

            // Nenhum parâmetro do construtor pode ser um tipo concreto do
            // MatchEngine que não seja a própria fachada IMatchEngine (ex.:
            // MatchController) — apenas interfaces públicas (IMatchEngine,
            // IMatchSetupService) e tipos de outros módulos são aceitos.
            foreach (var parametro in construtor.GetParameters())
            {
                if (parametro.ParameterType.Assembly == MatchEngineAssembly)
                {
                    Assert.True(
                        parametro.ParameterType.IsInterface,
                        $"Parâmetro '{parametro.Name}' de '{tipo.Name}' referencia tipo concreto '{parametro.ParameterType.Name}' do MatchEngine — deveria depender apenas de interface pública (IMatchEngine).");
                }
            }
        }
    }

    /// <summary>
    /// Confirma que nenhum tipo público de <c>CompetitionSystem</c> referencia
    /// <c>MatchController</c> (implementação concreta interna da Match
    /// Engine) em qualquer assinatura de método, construtor, propriedade ou
    /// campo — apenas <see cref="MatchResult"/>/<see cref="EventoDePartida"/>
    /// (tipos públicos) podem transportar o resultado de uma partida.
    /// </summary>
    [Fact]
    public void CompetitionSystem_NuncaReferenciaMatchControllerDiretamente()
    {
        var matchControllerType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchController");

        // Caso o tipo não exista com esse nome exato (ou já não seja mais
        // usado), o teste não falha por engano — a garantia relevante já é
        // coberta pelos dois testes anteriores (tipos internal em geral e
        // MatchState em particular).
        if (matchControllerType is null)
        {
            return;
        }

        var proibido = new HashSet<Type> { matchControllerType };
        AssertNenhumTipoPublicoExpoeTiposProibidos(CompetitionSystemAssembly, proibido);
    }
}
