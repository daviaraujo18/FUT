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
        IRandomEngine seasonEngine,
        bool mandanteEhIA = false,
        bool visitanteEhIA = false,
        string contextoId = "")
    {
        if (mandante is null)
            return Error.From("MANDANTE_NULO", "O clube mandante não pode ser nulo.");
        if (visitante is null)
            return Error.From("VISITANTE_NULO", "O clube visitante não pode ser nulo.");
        if (seasonEngine is null)
            return Error.From("SEASON_ENGINE_NULO", "O motor de aleatoriedade da temporada não pode ser nulo.");

        // Salva estado original para rollback em caso de falha (Bug 1)
        var mandanteEscalacaoOriginal = mandante.Escalacao;
        var mandanteTiOriginal = mandante.TeamIdentity;
        var visitanteEscalacaoOriginal = visitante.Escalacao;
        var visitanteTiOriginal = visitante.TeamIdentity;

        var success = false;
        try
        {
            // IA auto-preenchimento (pode falhar)
            var result = AutoPreencherIA(mandante, mandanteEhIA);
            if (result.IsFailure)
                return result.Error;

            result = AutoPreencherIA(visitante, visitanteEhIA);
            if (result.IsFailure)
                return result.Error;

            // Validação de pré-partida
            var validacao = _preMatchValidator.ValidarPrePartida(mandante, visitante);
            if (validacao.IsFailure)
                return Error.From("PRE_MATCH_VALIDATION_FAILED", validacao.Error.Message);

            // Deriva seed usando sub-stream da RandomEngine (ADR-006, Bug 5)
            // Bug 11: NextInt(0, int.MaxValue) nunca usa o bit mais significativo do int
            // (range exclusivo, max = int.MaxValue), zerando estruturalmente os bits 31 e 63
            // do matchSeed. Corrigido usando o range completo de int (int.MinValue..int.MaxValue),
            // que cobre todos os 32 bits de cada metade sem deixar bits estruturalmente fixos.
            //
            // Mitigação de risco (Bug Finder, Sprint 6): a chave de derivação
            // inclui um prefixo opcional `contextoId` além do `partidaIndex`.
            // Se a mesma `seasonEngine` (mesma seed mestre) for reutilizada
            // entre competições diferentes (ex.: Brasileirão, Copa do Brasil)
            // com `partidaIndex` sobreposto, `contextoId` evita que ambas
            // derivem o mesmo `MatchId`/`matchSeed` — o que reintroduziria
            // silenciosamente os bugs de agregação cross-partida corrigidos
            // nesta sprint. Vazio por padrão (comportamento inalterado para
            // os chamadores atuais, que não têm hoje conceito de competição).
            var chaveDerivacao = string.IsNullOrEmpty(contextoId)
                ? $"match_{partidaIndex}"
                : $"{contextoId}_match_{partidaIndex}";
            var matchEngine = seasonEngine.Derive(chaveDerivacao);
            var high = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
            var low = unchecked((uint)matchEngine.NextInt(int.MinValue, int.MaxValue));
            var matchSeed = ((ulong)high << 32) | low;

            success = true;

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
        finally
        {
            // Rollback: se algo falhou (success=false), restaura estado original
            // Isso garante atomicidade: tudo ou nada
            if (!success)
            {
                mandante.Escalacao = mandanteEscalacaoOriginal;
                mandante.TeamIdentity = mandanteTiOriginal;
                visitante.Escalacao = visitanteEscalacaoOriginal;
                visitante.TeamIdentity = visitanteTiOriginal;
            }
        }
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
}
