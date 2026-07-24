using FutSimulator.Core;

namespace FutSimulator.Season;

public interface IPreMatchValidator
{
    Result<bool> ValidarPrePartida(ClubeParticipante mandante, ClubeParticipante visitante);
}
