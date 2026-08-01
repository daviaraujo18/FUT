using System.Reflection;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Architecture;

/// <summary>
/// Teste de reflexão da Tarefa 6.1 — garante que o assembly <c>Stats</c>
/// nunca referencia nenhum tipo <c>internal</c> do assembly <c>MatchEngine</c>
/// (RN-06, RN-09). Complementa a validação de encapsulamento mais ampla
/// prevista para a Tarefa 6.9 (Stats + Debug).
/// </summary>
public class StatsEncapsulamentoTests
{
    private static readonly Assembly StatsAssembly = typeof(ClassificacaoCalculator).Assembly;
    private static readonly Assembly MatchEngineAssembly = typeof(FutSimulator.MatchEngine.EventoDePartida).Assembly;

    /// <summary>
    /// Tipos internal do MatchEngine que jamais devem ser alcançáveis a partir
    /// de qualquer tipo público de <c>Stats</c> — nem como parâmetro, nem como
    /// retorno, nem como tipo de campo.
    /// </summary>
    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    [Fact]
    public void Stats_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        var tiposPublicosDeStats = StatsAssembly.GetTypes().Where(t => t.IsPublic);

        foreach (var tipoPublico in tiposPublicosDeStats)
        {
            // Verifica assinaturas de métodos públicos (parâmetros e retorno).
            foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(metodo.ReturnType, tiposInternos);
                foreach (var parametro in metodo.GetParameters())
                {
                    Assert.DoesNotContain(parametro.ParameterType, tiposInternos);
                }
            }

            // Verifica campos e propriedades públicos.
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

    [Fact]
    public void Stats_ConsomeExclusivamenteEventoDePartidaViaIEventBus()
    {
        // Confirma que o ponto de entrada de dados do ClassificacaoCalculator
        // é o tipo público EventoDePartida (via IEventBus), nunca MatchState.
        var subscribeMethod = typeof(ClassificacaoCalculator).GetMethod(nameof(ClassificacaoCalculator.Subscribe))
            ?? throw new InvalidOperationException("Método Subscribe não encontrado em ClassificacaoCalculator.");

        var parametro = Assert.Single(subscribeMethod.GetParameters());
        Assert.Equal(typeof(FutSimulator.Core.IEventBus), parametro.ParameterType);

        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);
        Assert.False(matchStateType!.IsPublic);
    }
}
