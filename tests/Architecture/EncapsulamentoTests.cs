using System.Reflection;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using Xunit;

namespace FutSimulator.Tests.Architecture;

/// <summary>
/// Teste de reflexão da Tarefa 6.9 — estende a garantia de encapsulamento já
/// validada na Sprint 4 (Tarefa 8g, hoje coberta em
/// <c>tests/MatchEngine/MatchEngineServiceTests.cs</c>) aos módulos novos
/// desta sprint: <c>Stats</c> e <c>Debug</c> (RN-06).
/// </summary>
/// <remarks>
/// Confirma que nenhum tipo público de <c>Stats</c> ou <c>Debug</c> expõe ou
/// referencia <c>MatchState</c>, <c>PlayerState</c>, <c>BallState</c> — nem
/// qualquer outro tipo <c>internal</c> do assembly <c>MatchEngine</c> — e que
/// ambos os módulos consomem exclusivamente <see cref="EventoDePartida"/> via
/// <see cref="IEventBus"/>. Complementa (sem duplicar a lógica de asserção
/// campo a campo) <c>StatsEncapsulamentoTests.cs</c>, que já cobre o caso
/// específico de <c>Stats</c> desde a Tarefa 6.1.
/// </remarks>
public class EncapsulamentoTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;
    private static readonly Assembly StatsAssembly = typeof(FutSimulator.Stats.ClassificacaoCalculator).Assembly;
    private static readonly Assembly DebugAssembly = typeof(FutSimulator.Debug.DebugInspector).Assembly;

    /// <summary>
    /// Tipos internal do MatchEngine que jamais devem ser alcançáveis a partir
    /// de qualquer tipo público de <c>Stats</c> ou <c>Debug</c> — nem como
    /// parâmetro, nem como retorno, nem como tipo de campo/propriedade.
    /// </summary>
    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    /// <summary>
    /// Núcleo da validação de reflexão: nenhum tipo público de
    /// <paramref name="assembly"/> pode expor, em assinaturas de métodos,
    /// propriedades ou campos públicos, qualquer tipo pertencente a
    /// <paramref name="tiposProibidos"/>.
    /// </summary>
    private static void AssertNenhumTipoPublicoExpoeTiposProibidos(Assembly assembly, HashSet<Type> tiposProibidos)
    {
        // IsVisible cobre tipos públicos de nível superior E tipos aninhados
        // públicos acessíveis externamente (IsNestedPublic) — diferente de
        // IsPublic, que sozinho ignora silenciosamente tipos aninhados
        // públicos (ex.: `public class Foo { public class Bar { ... } }`).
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
    /// o tipo direto, arrays (<c>MatchState[]</c>) e tipos genéricos
    /// (<c>List&lt;MatchState&gt;</c>, <c>IEnumerable&lt;MatchState&gt;</c>,
    /// <c>Dictionary&lt;string, MatchState&gt;</c> etc.), já que a comparação
    /// de igualdade direta de <see cref="Type"/> não pega esses casos.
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
    public void MatchEngine_MatchState_EInternal()
    {
        // MatchState é o estado mutável interno do tick loop (RN-06) — nunca
        // pode ser público. Diferente de BallState/PlayerState, que são
        // snapshots imutáveis expostos deliberadamente como parte da fachada
        // pública (PerceptionContext/MatchSnapshot, Tarefa 8g da Sprint 4).
        var tipo = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");

        Assert.NotNull(tipo);
        Assert.False(tipo!.IsPublic, "O tipo 'MatchState' não deveria ser público.");
    }

    [Fact]
    public void Stats_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(StatsAssembly, tiposInternos);
    }

    [Fact]
    public void Debug_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(DebugAssembly, tiposInternos);
    }

    [Fact]
    public void Stats_ConsomeExclusivamenteEventoDePartidaViaIEventBus()
    {
        var subscribeMethod = typeof(FutSimulator.Stats.ClassificacaoCalculator).GetMethod(nameof(FutSimulator.Stats.ClassificacaoCalculator.Subscribe))
            ?? throw new InvalidOperationException("Método Subscribe não encontrado em ClassificacaoCalculator.");

        var parametro = Assert.Single(subscribeMethod.GetParameters());
        Assert.Equal(typeof(IEventBus), parametro.ParameterType);
    }

    [Fact]
    public void Debug_ConsomeExclusivamenteEventoDePartidaViaIEventBus()
    {
        var subscribeMethod = typeof(FutSimulator.Debug.DebugInspector).GetMethod(nameof(FutSimulator.Debug.DebugInspector.Subscribe))
            ?? throw new InvalidOperationException("Método Subscribe não encontrado em DebugInspector.");

        var parametro = Assert.Single(subscribeMethod.GetParameters());
        Assert.Equal(typeof(IEventBus), parametro.ParameterType);
    }

    [Fact]
    public void MatchState_NaoEAlcancavelPorNenhumTipoPublicoDeStatsOuDebug()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);

        var proibido = new HashSet<Type> { matchStateType! };

        AssertNenhumTipoPublicoExpoeTiposProibidos(StatsAssembly, proibido);
        AssertNenhumTipoPublicoExpoeTiposProibidos(DebugAssembly, proibido);
    }

    /// <summary>
    /// Teste de regressão do Code Review da Tarefa 6.9 (Blocker 1): um tipo
    /// aninhado público (<c>IsNestedPublic == true</c>, <c>IsPublic ==
    /// false</c>) que vaza um tipo proibido deve ser pego pelo helper. Antes
    /// da correção, o filtro `t.IsPublic` ignorava silenciosamente esse caso.
    /// </summary>
    [Fact]
    public void AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmTipoAninhadoPublico()
    {
        var proibido = new HashSet<Type> { typeof(TipoProibidoDeTeste) };

        var excecao = Record.Exception(() =>
            AssertNenhumTipoPublicoExpoeTiposProibidos(typeof(EncapsulamentoTests).Assembly, proibido));

        Assert.NotNull(excecao); // ContainerComTipoAninhadoVazador.Vazador.Get() deveria ser pego.
    }

    /// <summary>
    /// Teste de regressão do Code Review da Tarefa 6.9 (Blocker 2, parte 1):
    /// um construtor público que recebe um tipo proibido como parâmetro deve
    /// ser pego. Antes da correção, apenas métodos/propriedades/campos eram
    /// varridos — construtores públicos vazavam sem detecção.
    /// </summary>
    [Fact]
    public void AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmConstrutor()
    {
        var proibido = new HashSet<Type> { typeof(TipoProibidoDeTeste) };

        var excecao = Record.Exception(() =>
            AssertNenhumTipoPublicoExpoeTiposProibidos(typeof(EncapsulamentoTests).Assembly, proibido));

        Assert.NotNull(excecao); // ClasseComConstrutorVazador(TipoProibidoDeTeste) deveria ser pego.
    }

    /// <summary>
    /// Teste de regressão do Code Review da Tarefa 6.9 (Blocker 2, parte 2):
    /// um método retornando <c>List&lt;TipoProibidoDeTeste&gt;</c> deve ser
    /// pego mesmo não sendo igual, por identidade de <see cref="Type"/>, ao
    /// tipo proibido isolado. Antes da correção, a comparação direta com
    /// <c>Assert.DoesNotContain</c> não considerava argumentos genéricos.
    /// </summary>
    [Fact]
    public void AssertTipoNaoContemTipoProibido_PegaVazamentoEmTipoGenerico()
    {
        var proibido = new HashSet<Type> { typeof(TipoProibidoDeTeste) };

        var excecaoLista = Record.Exception(() =>
            AssertTipoNaoContemTipoProibido(typeof(List<TipoProibidoDeTeste>), proibido));
        var excecaoArray = Record.Exception(() =>
            AssertTipoNaoContemTipoProibido(typeof(TipoProibidoDeTeste[]), proibido));
        var excecaoDireto = Record.Exception(() =>
            AssertTipoNaoContemTipoProibido(typeof(TipoProibidoDeTeste), proibido));

        Assert.NotNull(excecaoLista);
        Assert.NotNull(excecaoArray);
        Assert.NotNull(excecaoDireto);
    }

    /// <summary>Tipo proibido fictício usado apenas pelos testes de regressão acima.</summary>
    public class TipoProibidoDeTeste
    {
    }

    /// <summary>
    /// Simula o cenário do Blocker 1: classe pública contendo uma classe
    /// aninhada pública que vaza <see cref="TipoProibidoDeTeste"/> — usada
    /// apenas para provar que <c>AssertNenhumTipoPublicoExpoeTiposProibidos</c>
    /// enxerga tipos aninhados públicos (via <c>IsVisible</c>).
    /// </summary>
    public class ContainerComTipoAninhadoVazador
    {
        public class Vazador
        {
            public TipoProibidoDeTeste? Get() => null;
        }
    }

    /// <summary>
    /// Simula o cenário do Blocker 2 (parte 1): construtor público que recebe
    /// <see cref="TipoProibidoDeTeste"/> como parâmetro — usada apenas para
    /// provar que construtores públicos são varridos.
    /// </summary>
    public class ClasseComConstrutorVazador
    {
        public ClasseComConstrutorVazador(TipoProibidoDeTeste tipoProibido)
        {
        }
    }

    /// <summary>
    /// Delegate de teste usado apenas pelo cenário de vazamento via evento
    /// (ver <see cref="ClasseComEventoVazador"/>). O tipo proibido não
    /// aparece diretamente na assinatura de nenhum membro varrido pelo
    /// helper — só como parâmetro do método <c>Invoke</c> gerado pelo
    /// compilador para este delegate.
    /// </summary>
    public delegate void VazadorDelegate(TipoProibidoDeTeste tipoProibido);

    /// <summary>
    /// Simula o gap reportado pelo Bug Finder na Tarefa 6.9: um
    /// <c>event</c> público tipado com um delegate customizado não-genérico
    /// vaza um tipo proibido através do parâmetro de <c>Invoke()</c> do
    /// delegate — sem que <see cref="VazadorDelegate"/> em si seja array,
    /// genérico ou igual, por identidade de <see cref="Type"/>, ao tipo
    /// proibido.
    /// </summary>
    public class ClasseComEventoVazador
    {
        public event VazadorDelegate? Evento;

        // Suprime aviso de "evento nunca é disparado" — a classe existe
        // apenas para expor a assinatura pública do evento à reflexão.
        public void Disparar(TipoProibidoDeTeste t) => Evento?.Invoke(t);
    }

    /// <summary>
    /// Teste de regressão do gap reportado pelo Bug Finder na Tarefa 6.9:
    /// um <c>event</c> público tipado com um <c>delegate</c> customizado
    /// não-genérico deve ser pego, pois o parâmetro do método <c>Invoke()</c>
    /// gerado pelo compilador para o delegate expõe o tipo proibido. Antes
    /// da correção, <c>AssertTipoNaoContemTipoProibido</c> não desembrulhava
    /// tipos <c>delegate</c> (só tratava tipo direto, array e genérico),
    /// então esse vazamento passava despercebido.
    /// </summary>
    [Fact]
    public void AssertNenhumTipoPublicoExpoeTiposProibidos_PegaVazamentoEmDelegateDeEvento()
    {
        var proibido = new HashSet<Type> { typeof(TipoProibidoDeTeste) };

        var excecao = Record.Exception(() =>
            AssertNenhumTipoPublicoExpoeTiposProibidos(typeof(EncapsulamentoTests).Assembly, proibido));

        Assert.NotNull(excecao); // ClasseComEventoVazador.Evento (tipo VazadorDelegate) deveria ser pego.
    }
}
