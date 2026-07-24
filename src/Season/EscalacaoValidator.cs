using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class EscalacaoValidator : IEscalacaoValidator
{
    public Result<bool> ValidarEscalacao(
        Escalacao escalacao,
        Formacao formacao,
        IReadOnlyList<Jogador> elenco)
    {
        if (elenco is null)
            return Error.From("ELENCO_NULO", "O elenco não pode ser nulo.");

        var jogadoresPorId = elenco.ToDictionary(j => j.Id);

        var slots = formacao.Slots;
        if (slots.Count != 20)
            return Error.From("FORMACAO_SLOTS_INVALIDA",
                $"A formação '{formacao.Nome}' não possui 20 slots definidos.");

        for (int i = 0; i < 11; i++)
        {
            var jogadorId = escalacao.Titulares[i];
            if (jogadorId == default)
                return Error.From("TITULAR_INVALIDO",
                    $"O slot titular {i} está vazio.");

            if (!jogadoresPorId.TryGetValue(jogadorId, out var jogador))
                return Error.From("TITULAR_FORA_DO_ELENCO",
                    $"Jogador {jogadorId} não pertence ao elenco.");

            var slot = slots[i];
            if (jogador.PosicaoPrincipal != slot.Posicao &&
                !jogador.PosicoesSecundarias.Contains(slot.Posicao) &&
                !CompatibilidadePosicional.SaoCompativeis(slot.Posicao, jogador.PosicaoPrincipal))
            {
                return Error.From("TITULAR_POSICAO_INCOMPATIVEL",
                    $"Jogador '{jogador.Nome}' ({jogador.PosicaoPrincipal}) " +
                    $"não é compatível com o slot titular {i} que requer {slot.Posicao}.");
            }
        }

        for (int i = 0; i < 9; i++)
        {
            var jogadorId = escalacao.Reservas[i];
            if (jogadorId == default)
                return Error.From("RESERVA_INVALIDA",
                    $"O slot reserva {i} está vazio.");

            if (!jogadoresPorId.TryGetValue(jogadorId, out var jogador))
                return Error.From("RESERVA_FORA_DO_ELENCO",
                    $"Jogador {jogadorId} não pertence ao elenco.");

            var slot = slots[11 + i];
            if (jogador.PosicaoPrincipal != slot.Posicao &&
                !jogador.PosicoesSecundarias.Contains(slot.Posicao) &&
                !CompatibilidadePosicional.SaoCompativeis(slot.Posicao, jogador.PosicaoPrincipal))
            {
                return Error.From("RESERVA_POSICAO_INCOMPATIVEL",
                    $"Jogador '{jogador.Nome}' ({jogador.PosicaoPrincipal}) " +
                    $"não é compatível com o slot reserva {i} que requer {slot.Posicao}.");
            }
        }

        if (escalacao.Capitao == default)
            return Error.From("CAPITAO_INVALIDO", "O capitão não foi definido.");

        if (!escalacao.Titulares.Contains(escalacao.Capitao))
            return Error.From("CAPITAO_FORA_DOS_TITULARES",
                "O capitão deve estar entre os 11 titulares.");

        if (escalacao.CobradorPenalti.HasValue &&
            !estaNaEscalacao(escalacao, escalacao.CobradorPenalti.Value))
        {
            return Error.From("COBRADOR_PENALTI_FORA",
                "O cobrador de pênaltis deve estar na escalação.");
        }

        if (escalacao.CobradorFaltas.HasValue &&
            !estaNaEscalacao(escalacao, escalacao.CobradorFaltas.Value))
        {
            return Error.From("COBRADOR_FALTAS_FORA",
                "O cobrador de faltas deve estar na escalação.");
        }

        if (escalacao.CobradorEscanteios.HasValue &&
            !estaNaEscalacao(escalacao, escalacao.CobradorEscanteios.Value))
        {
            return Error.From("COBRADOR_ESCANTEIOS_FORA",
                "O cobrador de escanteios deve estar na escalação.");
        }

        return true;
    }

    private static bool estaNaEscalacao(Escalacao e, JogadorId id)
    {
        return e.Titulares.Contains(id) || e.Reservas.Contains(id);
    }
}
