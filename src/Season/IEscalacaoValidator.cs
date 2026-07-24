using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public interface IEscalacaoValidator
{
    Result<bool> ValidarEscalacao(
        Escalacao escalacao,
        Formacao formacao,
        IReadOnlyList<Jogador> elenco);
}
