using System.Security.Cryptography;
using System.Text;
using FutSimulator.Core;

namespace FutSimulator.Season;

public sealed class MatchSetupService : IMatchSetupService
{
    private readonly IPreMatchValidator _preMatchValidator;
    private readonly IIAEscalacaoGenerator _iaEscalacaoGenerator;
    private readonly IIATeamIdentityGenerator _iaTeamIdentityGenerator;

    public MatchSetupService(
        IPreMatchValidator preMatchValidator,
        IIAEscalacaoGenerator iaEscalacaoGenerator,
        IIATeamIdentityGenerator iaTeamIdentityGenerator)
    {
        _preMatchValidator = preMatchValidator;
        _iaEscalacaoGenerator = iaEscalacaoGenerator;
        _iaTeamIdentityGenerator = iaTeamIdentityGenerator;
    }

    public Result<MatchSetupRequest> PrepararPartida(
        ClubeParticipante mandante,
        ClubeParticipante visitante,
        int partidaIndex,
        ulong seasonSeed,
        bool mandanteEhIA = false,
        bool visitanteEhIA = false)
    {
        if (mandante is null)
            return Error.From("MANDANTE_NULO", "O clube mandante não pode ser nulo.");
        if (visitante is null)
            return Error.From("VISITANTE_NULO", "O clube visitante não pode ser nulo.");

        var autoPreencherResult = AutoPreencherIA(mandante, mandanteEhIA);
        if (autoPreencherResult.IsFailure)
            return autoPreencherResult.Error;

        autoPreencherResult = AutoPreencherIA(visitante, visitanteEhIA);
        if (autoPreencherResult.IsFailure)
            return autoPreencherResult.Error;

        var validacao = _preMatchValidator.ValidarPrePartida(mandante, visitante);
        if (validacao.IsFailure)
            return Error.From("PRE_MATCH_VALIDATION_FAILED", validacao.Error.Message);

        var matchSeed = DerivarSeed(seasonSeed, $"match_{partidaIndex}");

        return new MatchSetupRequest(
            mandante.Id,
            visitante.Id,
            mandante.Escalacao.Value,
            visitante.Escalacao.Value,
            mandante.TeamIdentity.Value,
            visitante.TeamIdentity.Value,
            matchSeed,
            partidaIndex);
    }

    private Result<bool> AutoPreencherIA(ClubeParticipante clube, bool ehIA)
    {
        if (!ehIA)
            return true;

        if (!clube.Escalacao.HasValue)
        {
            var gerarResult = _iaEscalacaoGenerator.GerarEscalacao(clube.Elenco, clube.Formacao);
            if (gerarResult.IsFailure)
                return Error.From("IA_ESCALACAO_FALHOU",
                    $"Não foi possível gerar escalação para IA '{clube.Clube.Nome}': {gerarResult.Error.Message}");

            clube.Escalacao = gerarResult.Value;
        }

        if (!clube.TeamIdentity.HasValue)
        {
            clube.TeamIdentity = _iaTeamIdentityGenerator.GerarTeamIdentity();
        }

        return true;
    }

    private static ulong DerivarSeed(ulong baseSeed, string context)
    {
        var input = Encoding.UTF8.GetBytes($"{baseSeed}:{context}");
        var hash = SHA256.HashData(input);
        return BitConverter.ToUInt64(hash, 0);
    }
}
