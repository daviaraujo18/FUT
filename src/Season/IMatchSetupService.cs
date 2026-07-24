using FutSimulator.Core;

namespace FutSimulator.Season;

public interface IMatchSetupService
{
    Result<MatchSetupRequest> PrepararPartida(
        ClubeParticipante mandante,
        ClubeParticipante visitante,
        int partidaIndex,
        ulong seasonSeed,
        bool mandanteEhIA = false,
        bool visitanteEhIA = false);
}
