using System.Text;
using FutSimulator.Core;

namespace FutSimulator.Season;

public sealed class PreMatchValidator : IPreMatchValidator
{
    private readonly IEscalacaoValidator _escalacaoValidator;

    public PreMatchValidator(IEscalacaoValidator escalacaoValidator)
    {
        _escalacaoValidator = escalacaoValidator;
    }

    public Result<bool> ValidarPrePartida(ClubeParticipante mandante, ClubeParticipante visitante)
    {
        var erros = new List<string>();

        if (!mandante.TeamIdentity.HasValue)
            erros.Add($"Time mandante '{mandante.Clube.Nome}' não tem TeamIdentity definida.");

        if (!visitante.TeamIdentity.HasValue)
            erros.Add($"Time visitante '{visitante.Clube.Nome}' não tem TeamIdentity definida.");

        if (!mandante.Escalacao.HasValue)
            erros.Add($"Time mandante '{mandante.Clube.Nome}' não tem escalação definida.");
        else
        {
            var validacaoMandante = _escalacaoValidator.ValidarEscalacao(
                mandante.Escalacao.Value, mandante.Formacao, mandante.Elenco);
            if (validacaoMandante.IsFailure)
                erros.Add($"Escalação do mandante '{mandante.Clube.Nome}' é inválida: {validacaoMandante.Error.Message}");
        }

        if (!visitante.Escalacao.HasValue)
            erros.Add($"Time visitante '{visitante.Clube.Nome}' não tem escalação definida.");
        else
        {
            var validacaoVisitante = _escalacaoValidator.ValidarEscalacao(
                visitante.Escalacao.Value, visitante.Formacao, visitante.Elenco);
            if (validacaoVisitante.IsFailure)
                erros.Add($"Escalação do visitante '{visitante.Clube.Nome}' é inválida: {validacaoVisitante.Error.Message}");
        }

        if (erros.Count > 0)
        {
            var message = string.Join(" | ", erros);
            return Error.From("PRE_MATCH_VALIDATION_FAILED", message);
        }

        return true;
    }
}
