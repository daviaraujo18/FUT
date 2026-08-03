using FutSimulator.Core;

namespace FutSimulator.Season;

public interface IMatchSetupService
{
    Result<MatchSetupRequest> PrepararPartida(
        ClubeParticipante mandante,
        ClubeParticipante visitante,
        int partidaIndex,
        IRandomEngine seasonEngine,
        bool mandanteEhIA = false,
        bool visitanteEhIA = false,
        string contextoId = "");
}
