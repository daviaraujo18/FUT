using System.Security.Cryptography;
using System.Text;

namespace FutSimulator.Core;

public readonly record struct JogadorId(Guid Value)
{
    public static JogadorId New() => new(Guid.NewGuid());
    public static JogadorId From(string value) => new(DeterministicGuid(value));
    public override string ToString() => Value.ToString();

    private static Guid DeterministicGuid(string input)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("JogadorId:" + input));
        return new Guid(hash);
    }
}
