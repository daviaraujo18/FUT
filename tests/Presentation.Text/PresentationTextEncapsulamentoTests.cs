using System.Reflection;
using FutSimulator.MatchEngine;
using FutSimulator.Presentation.Text;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.4 (RN-06, RN-09, ADR-009): confirma, via reflexão, que nenhum
/// tipo público do assembly <c>Presentation.Text</c> (introduzido na Tarefa
/// 10.3 — <see cref="SeasonLoopConsole"/> e demais tipos) referencia nenhum
/// tipo <c>internal</c> de <c>MatchEngine</c> (em especial <c>MatchState</c>)
/// — mesmo padrão de detector de reflexão já consolidado em
/// <c>EncapsulamentoTests</c> (Sprint 6), <c>StatsEncapsulamentoTests</c>/
/// <c>CompetitionSystemEncapsulamentoTests</c> (Sprint 7) e
/// <c>AppEncapsulamentoTests</c> (Sprint 8/9) — reaproveitado por cópia do
/// mesmo helper, nunca reimplementado com lógica diferente.
/// </summary>
public class PresentationTextEncapsulamentoTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;
    private static readonly Assembly PresentationTextAssembly = typeof(SeasonLoopConsole).Assembly;

    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    private static void AssertNenhumTipoPublicoExpoeTiposProibidos(Assembly assembly, HashSet<Type> tiposProibidos)
    {
        var tiposPublicos = assembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoPublico, tiposProibidos);
        }
    }

    private static void AssertTipoPublicoNaoExpoeTiposProibidos(Type tipoPublico, HashSet<Type> tiposProibidos)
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
    public void PresentationText_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(PresentationTextAssembly, tiposInternos);
    }

    [Fact]
    public void MatchState_NaoEAlcancavelPorNenhumTipoPublicoDoPresentationText()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);
        Assert.False(matchStateType!.IsPublic, "O tipo 'MatchState' não deveria ser público.");

        var proibido = new HashSet<Type> { matchStateType! };

        AssertNenhumTipoPublicoExpoeTiposProibidos(PresentationTextAssembly, proibido);
    }

    /// <summary>
    /// Controle negativo: prova que o detector de reflexão de fato acusaria
    /// uma violação, caso uma existisse — mesmo padrão de
    /// <c>AppEncapsulamentoTests.DetectorDeReflexao_...</c>/
    /// <c>PersistenceEncapsulamentoTests.DetectorDeReflexao_...</c>.
    /// </summary>
    public sealed class FixtureComVazamentoProposital<T>
    {
        public T? EstadoVazado { get; set; }
    }

    [Fact]
    public void DetectorDeReflexao_AcusaViolacaoQuandoTipoFixtureExpoeMatchStatePublicamente()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);

        var proibido = new HashSet<Type> { matchStateType! };
        var tipoFixtureComVazamento = typeof(FixtureComVazamentoProposital<>).MakeGenericType(matchStateType!);

        var excecao = Assert.Throws<Xunit.Sdk.DoesNotContainException>(() =>
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoFixtureComVazamento, proibido));
        Assert.IsAssignableFrom<Xunit.Sdk.XunitException>(excecao);
    }
}
