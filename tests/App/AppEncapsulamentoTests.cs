using System.Reflection;
using FutSimulator.App;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.App;

/// <summary>
/// Testes da Tarefa 8.14 (Sprint 8), estendidos na Tarefa 9.8: confirmam que
/// <c>App</c> respeita as fronteiras arquiteturais já estabelecidas (RN-06,
/// RN-07/08, NFR-06/07) — mesmo padrão de reflexão já usado em
/// <c>EncapsulamentoTests</c> (Sprint 6),
/// <c>StatsEncapsulamentoTests</c>/<c>CompetitionSystemEncapsulamentoTests</c>
/// (Sprint 7) e <c>PersistenceEncapsulamentoTests</c> (Tarefa 8.10).
/// </summary>
/// <remarks>
/// Complementa, sem duplicar, dois testes já existentes que tangenciam este
/// escopo: <c>CompositionRootTests.NenhumModuloDeDominio_ReferenciaOAssemblyApp</c>
/// (Tarefa 8.1 — verifica via <c>GetReferencedAssemblies</c> do assembly
/// compilado, o que não pega módulos referenciados no <c>.csproj</c> mas ainda
/// não usados por nenhum tipo, ex.: <c>Draft</c>/<c>Presentation.*</c>) e
/// <c>PersistenceEncapsulamentoTests</c> (Tarefa 8.10 — cobre apenas o
/// assembly <c>Persistence</c>, não <c>App</c>). Esta suíte adiciona: (1) a
/// verificação textual do <c>ProjectReference</c> nos <c>.csproj</c> de cada
/// módulo de domínio, exigida explicitamente pelo critério de aceite 1; (2) a
/// verificação de que nenhum tipo público de <c>App</c> alcança
/// <c>MatchState</c>/outros tipos <c>internal</c> do <c>MatchEngine</c>
/// (critério de aceite 2), nunca antes coberta para o assembly <c>App</c>.
/// </remarks>
public class AppEncapsulamentoTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;
    private static readonly Assembly AppAssembly = typeof(CompositionRoot).Assembly;

    // ──────────────────────────────
    // Critério de aceite 1: nenhum ProjectReference de módulo de domínio
    // aponta para App (verificação textual do .csproj de cada módulo —
    // distinta e complementar à verificação por GetReferencedAssemblies já
    // feita em CompositionRootTests, que só cobre assemblies efetivamente
    // usados por algum tipo, não a simples presença do ProjectReference).
    // ──────────────────────────────

    private static readonly string SrcDir = Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "src");

    [Theory]
    [InlineData("Core")]
    [InlineData("DataLoader")]
    [InlineData("World")]
    [InlineData("Season")]
    [InlineData("Draft")]
    [InlineData("MatchEngine")]
    [InlineData("CompetitionSystem")]
    [InlineData("Stats")]
    [InlineData("Persistence")]
    public void ModuloDeDominio_CsprojNaoReferenciaApp(string modulo)
    {
        var csprojPath = Path.Combine(SrcDir, modulo, $"{modulo}.csproj");
        Assert.True(File.Exists(csprojPath), $"'{csprojPath}' não encontrado.");

        var conteudo = File.ReadAllText(csprojPath);

        Assert.DoesNotContain("App.csproj", conteudo);
    }

    [Fact]
    public void SrcDir_ResolvidoCorretamente_ContemAppCsproj()
    {
        // Controle negativo: confirma que SrcDir de fato aponta para a árvore
        // 'src/' real (evitando falso-positivo por caminho relativo errado
        // fazer todos os arquivos "não existirem" e os testes acima passarem
        // por vacuidade).
        var appCsprojPath = Path.Combine(SrcDir, "App", "App.csproj");
        Assert.True(File.Exists(appCsprojPath), $"'{appCsprojPath}' não encontrado — SrcDir resolvido incorretamente.");
    }

    // ──────────────────────────────
    // Critério de aceite 2: App não acessa MatchState/tipos internal do
    // MatchEngine diretamente — apenas via IMatchEngine/MatchEngineService e
    // demais fachadas públicas (RN-06). Mesmo helper de reflexão consolidado
    // em EncapsulamentoTests/CompetitionSystemEncapsulamentoTests/
    // PersistenceEncapsulamentoTests.
    // ──────────────────────────────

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

    /// <summary>
    /// Núcleo por-tipo do detector, extraído para poder ser exercitado
    /// isoladamente contra um único tipo fixture (controle negativo) sem
    /// precisar varrer um assembly inteiro — mesmo padrão de
    /// <c>PersistenceEncapsulamentoTests.AssertTipoPublicoNaoExpoeTiposProibidos</c>.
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
    public void App_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(AppAssembly, tiposInternos);
    }

    [Fact]
    public void MatchState_NaoEAlcancavelPorNenhumTipoPublicoDoApp()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);
        Assert.False(matchStateType!.IsPublic, "O tipo 'MatchState' não deveria ser público.");

        var proibido = new HashSet<Type> { matchStateType! };

        AssertNenhumTipoPublicoExpoeTiposProibidos(AppAssembly, proibido);
    }

    /// <summary>
    /// Confirma que os pontos de acionamento da Match Engine dentro de <c>App</c>
    /// (<c>AppHost</c>) recebem/expõem exclusivamente a fachada pública
    /// <see cref="IMatchEngine"/> — nunca <c>MatchController</c> ou qualquer
    /// implementação concreta interna.
    /// </summary>
    [Fact]
    public void AppHost_ExpoeMatchEngineExclusivamenteViaIMatchEngine()
    {
        var propriedadeMatchEngine = typeof(AppHost).GetProperty("MatchEngine");
        Assert.NotNull(propriedadeMatchEngine);
        Assert.Equal(typeof(IMatchEngine), propriedadeMatchEngine!.PropertyType);
    }

    /// <summary>
    /// Controle negativo: prova que o detector de reflexão de fato acusaria
    /// uma violação, caso uma existisse — mesmo padrão de
    /// <c>PersistenceEncapsulamentoTests.DetectorDeReflexao_...</c> (Tarefa
    /// 8.10), aplicado aqui contra o assembly <c>App</c>.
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

    /// <summary>
    /// Tarefa 9.8 (RN-06/RN-09, ADR-009): confirma explicitamente, tipo a
    /// tipo, que os tipos novos de consumidor de <c>Debug</c> desta sprint em
    /// <c>App</c> — <c>RelatorioDebugTemporada</c> e sua entrada
    /// <c>RelatorioPartidaDebug</c> (Tarefa 9.7) — não alcançam nenhum tipo
    /// <c>internal</c> do assembly <c>MatchEngine</c> (RN-06), reaproveitando
    /// o mesmo detector de reflexão consolidado desde a Sprint 6. Complementa
    /// (não duplica) a varredura do assembly inteiro feita por
    /// <c>App_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine</c>: a
    /// varredura ampla é o invariante do módulo; este teste é a garantia
    /// escopada por tipo, no mesmo padrão de
    /// <c>Stats_TiposNovosDaSprint9_NaoReferenciamTipoInternalDoMatchEngine</c>
    /// (Tarefa 9.6).
    /// </summary>
    [Fact]
    public void App_TiposNovosDeDebugDaSprint9_NaoReferenciamTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        // Únicos tipos novos de Debug em App na Sprint 9 (Tarefa 9.7,
        // confirmado por git): RelatorioDebugTemporada e RelatorioPartidaDebug.
        // Qualquer tipo novo futuro deve ser adicionado aqui.
        var tiposNovosDaSprint9 = new[]
        {
            typeof(RelatorioDebugTemporada),
            typeof(RelatorioPartidaDebug),
        };

        foreach (var tipoNovo in tiposNovosDaSprint9)
        {
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoNovo, tiposInternos);
        }
    }
}
