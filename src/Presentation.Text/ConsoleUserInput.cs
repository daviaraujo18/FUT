using FutSimulator.Draft;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.6 — implementação REAL de <see cref="IUserInputStub"/> para o
/// modo texto interativo, lendo a escolha do usuário de um <see cref="TextReader"/>
/// (por padrão, <see cref="Console.In"/>) e escrevendo prompts/mensagens de
/// erro num <see cref="TextWriter"/> (por padrão, <see cref="Console.Out"/>).
/// Distinta de <see cref="UserInputStubConsole"/> (stub provisório do Draft,
/// Sprint 2, que sempre retorna 0) e dos stubs de teste usados pela suíte
/// (ex.: filas de comandos fake) — esta é a implementação de produção
/// consultada por qualquer tela que capture input real do usuário
/// (<see cref="SelecaoDeClubeConsole"/>, Draft interativo, <c>SeasonLoopConsole</c>).
/// </summary>
/// <remarks>
/// <b>Única fonte de validação/retentativa (CA1/CA3):</b> toda escolha de
/// índice fora do intervalo <c>[indiceMin, indiceMax)</c>, ou que não possa
/// ser interpretada como um número inteiro, é rejeitada com uma nova
/// tentativa — nunca propaga uma exceção não tratada ao usuário. Como esta é
/// a única implementação real de <see cref="IUserInputStub"/>, essa
/// validação/retentativa é automaticamente compartilhada por qualquer tela
/// que dependa da interface (Draft, seleção de clube, menu do laço de
/// temporada) sem duplicação.
/// </remarks>
public sealed class ConsoleUserInput : IUserInputStub
{
    private readonly TextReader _entrada;
    private readonly TextWriter _saida;

    public ConsoleUserInput() : this(Console.In, Console.Out)
    {
    }

    public ConsoleUserInput(TextReader entrada, TextWriter saida)
    {
        _entrada = entrada ?? throw new ArgumentNullException(nameof(entrada));
        _saida = saida ?? throw new ArgumentNullException(nameof(saida));
    }

    /// <summary>
    /// Solicita repetidamente um índice ao usuário até que um valor inteiro
    /// válido dentro de <c>[indiceMin, indiceMax)</c> seja informado.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Lançada apenas quando a entrada termina inesperadamente (EOF —
    /// <see cref="TextReader.ReadLine"/> retorna <c>null</c>), condição que
    /// não pode ser resolvida com uma nova tentativa.
    /// </exception>
    public int EscolherIndice(int indiceMin, int indiceMax)
    {
        while (true)
        {
            _saida.Write($"Escolha um numero entre {indiceMin} e {indiceMax - 1}: ");

            var linha = _entrada.ReadLine();
            if (linha is null)
            {
                throw new InvalidOperationException(
                    "Entrada do usuario encerrada inesperadamente (EOF) ao aguardar uma escolha valida.");
            }

            if (int.TryParse(linha.Trim(), out var indice) && indice >= indiceMin && indice < indiceMax)
            {
                return indice;
            }

            _saida.WriteLine($"Escolha invalida. Digite um numero entre {indiceMin} e {indiceMax - 1}.");
        }
    }
}
