using System.Collections.Concurrent;
using FutSimulator.Core;

namespace FutSimulator.Tests.Core;

public class EventBusTests
{
    [Fact]
    public void Publish_SemAssinante_NaoLancaExcecao()
    {
        var bus = new InProcessEventBus();

        var ex = Record.Exception(() => bus.Publish("teste"));

        Assert.Null(ex);
    }

    [Fact]
    public void Subscribe_Publish_UmAssinante_RecebeEvento()
    {
        var bus = new InProcessEventBus();
        string? received = null;

        bus.Subscribe<string>(msg => received = msg);
        bus.Publish("hello");

        Assert.Equal("hello", received);
    }

    [Fact]
    public void Subscribe_Publish_MultiplosAssinantes_TodosRecebem()
    {
        var bus = new InProcessEventBus();
        var list = new List<string>();

        bus.Subscribe<string>(msg => list.Add("A:" + msg));
        bus.Subscribe<string>(msg => list.Add("B:" + msg));
        bus.Publish("test");

        Assert.Equal(2, list.Count);
        Assert.Contains("A:test", list);
        Assert.Contains("B:test", list);
    }

    [Fact]
    public void Subscribe_Unsubscribe_Removido_NaoRecebe()
    {
        var bus = new InProcessEventBus();
        var list = new List<string>();

        void Handler(string msg) => list.Add(msg);

        bus.Subscribe<string>(Handler);
        bus.Unsubscribe<string>(Handler);
        bus.Publish("msg");

        Assert.Empty(list);
    }

    [Fact]
    public void Subscribe_TiposDiferentes_NaoSeAfetam()
    {
        var bus = new InProcessEventBus();
        string? strReceived = null;
        int intReceived = 0;

        bus.Subscribe<string>(msg => strReceived = msg);
        bus.Subscribe<int>(msg => intReceived = msg);

        bus.Publish("texto");
        bus.Publish(42);

        Assert.Equal("texto", strReceived);
        Assert.Equal(42, intReceived);
    }

    [Fact]
    public void Publish_ConcorrenteComUnsubscribe_NaoLancaExcecao()
    {
        var bus = new InProcessEventBus();
        var handlers = new ConcurrentBag<Action<string>>();
        int publishCount = 0;

        for (int i = 0; i < 10; i++)
        {
            Action<string> h = _ => Interlocked.Increment(ref publishCount);
            handlers.Add(h);
            bus.Subscribe(h);
        }

        var publish = Task.Run(() =>
        {
            for (int i = 0; i < 100; i++)
                bus.Publish("msg");
        });

        var unsub = Task.Run(() =>
        {
            foreach (var h in handlers)
                bus.Unsubscribe(h);
        });

        var ex = Record.Exception(() => Task.WaitAll(publish, unsub));
        Assert.Null(ex);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 9: EventBus handler com excecao quebra cadeia de handlers
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Publish_HandlerComExcecao_OutrosHandlersAindaRecebem()
    {
        var bus = new InProcessEventBus();
        var received = new List<string>();

        // Handler A: lanca excecao
        bus.Subscribe<string>(msg => throw new InvalidOperationException("Falha no handler A"));

        // Handler B: deve receber mesmo com excecao no A
        bus.Subscribe<string>(msg => received.Add(msg));

        // Nao deve lancar excecao
        var ex = Record.Exception(() => bus.Publish("teste"));

        Assert.Null(ex);
        Assert.Contains("teste", received);
    }

    [Fact]
    public void Publish_TodosHandlersComExcecao_NaoLancaExcecao()
    {
        var bus = new InProcessEventBus();

        bus.Subscribe<string>(msg => throw new InvalidOperationException("Falha 1"));
        bus.Subscribe<string>(msg => throw new ArgumentException("Falha 2"));

        var ex = Record.Exception(() => bus.Publish("teste"));

        Assert.Null(ex);
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 5: EventBus.Subscribe aceita handler null
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Subscribe_HandlerNull_LancaArgumentNullException()
    {
        var bus = new InProcessEventBus();

        Assert.Throws<ArgumentNullException>(() => bus.Subscribe<string>(null!));
    }

    [Fact]
    public void Unsubscribe_HandlerNull_LancaArgumentNullException()
    {
        var bus = new InProcessEventBus();

        Assert.Throws<ArgumentNullException>(() => bus.Unsubscribe<string>(null!));
    }

    // ═══════════════════════════════════════════════════════════════
    // Bug 20: EventBus.Publish engole excecoes silenciosamente
    // ═══════════════════════════════════════════════════════════════

    [Fact]
    public void Publish_HandlerComExcecao_LogEscritoNoConsoleError()
    {
        var bus = new InProcessEventBus();

        // Handler que lanca excecao
        bus.Subscribe<string>(msg => throw new InvalidOperationException("Falha no handler"));

        // Redireciona Console.Error para capturar a saida
        var originalError = Console.Error;
        using var writer = new StringWriter();
        Console.SetError(writer);

        try
        {
            bus.Publish("teste");
        }
        finally
        {
            Console.SetError(originalError);
        }

        var output = writer.ToString();
        Assert.Contains("[EventBus]", output);
        Assert.Contains("Falha no handler", output);
    }
}
