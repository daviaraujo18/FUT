using System.Reflection;
using FutSimulator.MatchEngine;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Architecture;

/// <summary>
/// Teste de reflexão da Tarefa 6.1, estendido na Tarefa 9.6 — garante que o
/// assembly <c>Stats</c> nunca referencia nenhum tipo <c>internal</c> do
/// assembly <c>MatchEngine</c> (RN-06, RN-09), incluindo os tipos novos de
/// estatística de temporada da Sprint 9 (<c>SeasonRankingJogadores</c>,
/// <c>EstatisticaClubeTemporada</c>). Complementa a validação de
/// encapsulamento mais ampla prevista para a Tarefa 6.9 (Stats + Debug).
/// </summary>
public class StatsEncapsulamentoTests
{
    private static readonly Assembly StatsAssembly = typeof(ClassificacaoCalculator).Assembly;
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;

    /// <summary>
    /// Tipos internal do MatchEngine que jamais devem ser alcançáveis a partir
    /// de qualquer tipo público de <c>Stats</c> — nem como parâmetro, nem como
    /// retorno, nem como tipo de campo/propriedade.
    /// </summary>
    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    /// <summary>
    /// Núcleo da validação de reflexão, mesmo padrão de
    /// <c>EncapsulamentoTests</c>/<c>CompetitionSystemEncapsulamentoTests</c>:
    /// nenhum tipo público de <paramref name="assembly"/> pode expor, em
    /// assinaturas de métodos, construtores, propriedades ou campos públicos,
    /// qualquer tipo pertencente a <paramref name="tiposProibidos"/>.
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
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoPublico, tiposProibidos);
        }
    }

    /// <summary>
    /// Núcleo por-tipo do detector, extraído para ser exercitado isoladamente
    /// contra um único tipo (ex.: os tipos novos da Sprint 9) sem varrer um
    /// assembly inteiro.
    /// </summary>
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

    /// <summary>
    /// Verifica recursivamente se <paramref name="tipo"/> contém, direta ou
    /// indiretamente, algum tipo de <paramref name="tiposProibidos"/> — trata
    /// o tipo direto, arrays (<c>MatchState[]</c>) e tipos genéricos
    /// (<c>List&lt;MatchState&gt;</c>, <c>IEnumerable&lt;MatchState&gt;</c>),
    /// já que a comparação de igualdade direta de <see cref="Type"/> não pega
    /// esses casos.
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
    public void Stats_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(StatsAssembly, tiposInternos);
    }

    /// <summary>
    /// Tarefa 9.6 (RN-09/RN-06): confirma explicitamente, tipo a tipo, que os
    /// tipos novos de estatística de temporada desta sprint — que derivam
    /// exclusivamente do log de <c>EventoDePartida</c> (RN-09) — não alcançam
    /// nenhum tipo <c>internal</c> do assembly <c>MatchEngine</c> (RN-06),
    /// reaproveitando o mesmo detector de reflexão consolidado desde a Sprint
    /// 6. Complementa (não duplica) a varredura do assembly inteiro feita por
    /// <c>Stats_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine</c> ao
    /// nomear os tipos desta sprint de forma rastreável: a varredura ampla é o
    /// invariante do módulo; este teste é a garantia escopada por tipo.
    /// </summary>
    [Fact]
    public void Stats_TiposNovosDaSprint9_NaoReferenciamTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        // Únicos tipos novos em Stats na Sprint 9 (confirmado por git):
        // SeasonRankingJogadores (Tarefa 9.2) e EstatisticaClubeTemporada
        // (Tarefa 9.3). Qualquer tipo novo futuro deve ser adicionado aqui.
        var tiposNovosDaSprint9 = new[]
        {
            typeof(SeasonRankingJogadores),
            typeof(EstatisticaClubeTemporada),
        };

        foreach (var tipoNovo in tiposNovosDaSprint9)
        {
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoNovo, tiposInternos);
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
