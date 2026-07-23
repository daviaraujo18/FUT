namespace FutSimulator.Core;

public interface IRandomEngine
{
    int NextInt(int min, int max);
    double NextDouble();
    void Shuffle<T>(IList<T> list);
    IRandomEngine Derive(string contextKey);
}
