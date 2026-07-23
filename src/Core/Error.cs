namespace FutSimulator.Core;

public record Error(string Code, string Message)
{
    public static Error From(string code, string message) => new(code, message);
}
