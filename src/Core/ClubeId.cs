using System.Security.Cryptography;
using System.Text;

namespace FutSimulator.Core;

public readonly record struct ClubeId(Guid Value)
{
    public static ClubeId New() => new(Guid.NewGuid());
    public static ClubeId From(string value) => new(DeterministicGuid(value));
    public override string ToString() => Value.ToString();

    private static Guid DeterministicGuid(string input)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("ClubeId:" + input));
        return new Guid(hash);
    }
}
