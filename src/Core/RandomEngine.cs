using System.Security.Cryptography;
using System.Text;

namespace FutSimulator.Core;

public sealed class RandomEngine : IRandomEngine
{
    private readonly Random _random;
    private readonly int _seed;

    public RandomEngine(int seed)
    {
        _seed = seed;
        _random = new Random(seed);
    }

    public int NextInt(int min, int max) => _random.Next(min, max);

    public double NextDouble() => _random.NextDouble();

    public void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public IRandomEngine Derive(string contextKey)
    {
        // RN-30: Determinismo total — Derive NÃO deve consumir _random.Next().
        // Usa HMACSHA256 para derivar subSeed deterministicamente da seed mestre + contextKey.
        using var hmac = new HMACSHA256(BitConverter.GetBytes(_seed));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(contextKey));
        var subSeed = BitConverter.ToInt32(hash, 0);
        return new RandomEngine(subSeed);
    }
}
