using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class FormacaoValidator : IFormacaoValidator
{
    public Result<bool> ValidarFormacao(Formacao formacao)
    {
        if (string.IsNullOrWhiteSpace(formacao.Nome))
            return Error.From(
                "FORMACAO_NOME_VAZIO",
                "O nome da formação não pode ser vazio ou nulo.");

        return true;
    }

    public Result<bool> ValidarPreDraft(Formacao formacao)
    {
        return ValidarFormacao(formacao);
    }

    public bool ValidarCompatibilidadePosicional(Posicao requerida, Posicao candidata)
    {
        return CompatibilidadePosicional.SaoCompativeis(requerida, candidata);
    }

    public Result<bool> ValidarElencoCompativel(Formacao formacao, IReadOnlyList<Jogador> elenco)
    {
        if (elenco is null)
            return Error.From(
                "ELENCO_NULO",
                "O elenco não pode ser nulo para validação de compatibilidade com a formação.");

        if (elenco.Count != 20)
            return Error.From(
                "ELENCO_TAMANHO_INVALIDO",
                $"O elenco deve ter exatamente 20 jogadores, mas tem {elenco.Count}.");

        var slotsResult = FormacaoHelper.ObterSlots(formacao);
        if (slotsResult.IsFailure)
            return Error.From("FORMACAO_INVALIDA", slotsResult.Error.Message);

        var slots = slotsResult.Value;

        for (int i = 0; i < slots.Count; i++)
        {
            var jogador = elenco[i];
            var slotPos = slots[i];

            if (jogador.PosicaoPrincipal == slotPos.Posicao ||
                jogador.PosicoesSecundarias.Contains(slotPos.Posicao))
                continue;

            return Error.From(
                "POSICAO_INCOMPATIVEL",
                $"Jogador '{jogador.Nome}' (ID: {jogador.Id}) na posição {jogador.PosicaoPrincipal} " +
                $"não é compatível com o slot {i} que requer {slotPos.Posicao}. " +
                $"Posições secundárias: [{string.Join(", ", jogador.PosicoesSecundarias)}].");
        }

        return true;
    }
}
