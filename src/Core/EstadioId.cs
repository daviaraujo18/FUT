using System.Security.Cryptography;
using System.Text;

namespace FutSimulator.Core;

public readonly record struct EstadioId(Guid Value)
{
    public static EstadioId New() => new(Guid.NewGuid());
    public static EstadioId From(string value) => new(DeterministicGuid(value));
    public override string ToString() => Value.ToString();

    private static Guid DeterministicGuid(string input)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("EstadioId:" + input));
        return new Guid(hash);
    }
}
