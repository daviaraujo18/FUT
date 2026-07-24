using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class IAEscalacaoGenerator : IIAEscalacaoGenerator
{
    public Result<Escalacao> GerarEscalacao(IReadOnlyList<Jogador> elenco, Formacao formacao)
    {
        if (elenco is null || elenco.Count != 20)
            return Error.From("ELENCO_INVALIDO",
                $"Elenco deve ter 20 jogadores, mas tem {(elenco?.Count ?? 0)}.");

        var slots = formacao.Slots;
        if (slots.Count != 20)
            return Error.From("SLOTS_INVALIDOS",
                $"Formação '{formacao.Nome}' não possui 20 slots.");

        var disponiveis = elenco.ToHashSet();
        var titulares = new JogadorId[11];
        var reservas = new JogadorId[9];

        for (int i = 0; i < 11; i++)
        {
            var slot = slots[i];
            var jogador = disponiveis.FirstOrDefault(j =>
                j.PosicaoPrincipal == slot.Posicao ||
                j.PosicoesSecundarias.Contains(slot.Posicao) ||
                CompatibilidadePosicional.SaoCompativeis(slot.Posicao, j.PosicaoPrincipal));

            if (jogador is null)
                return Error.From("SEM_JOGADOR_PARA_SLOT",
                    $"Não há jogador disponível compatível com o slot titular {i} ({slot.Posicao}).");

            titulares[i] = jogador.Id;
            disponiveis.Remove(jogador);
        }

        for (int i = 0; i < 9; i++)
        {
            var slot = slots[11 + i];
            var jogador = disponiveis.FirstOrDefault(j =>
                j.PosicaoPrincipal == slot.Posicao ||
                j.PosicoesSecundarias.Contains(slot.Posicao) ||
                CompatibilidadePosicional.SaoCompativeis(slot.Posicao, j.PosicaoPrincipal));

            if (jogador is null)
                return Error.From("SEM_JOGADOR_PARA_RESERVA",
                    $"Não há jogador disponível compatível com o slot reserva {i} ({slot.Posicao}).");

            reservas[i] = jogador.Id;
            disponiveis.Remove(jogador);
        }

        var capitao = SelecionarCapitao(titulares, elenco);
        var cobradores = SelecionarCobradores(titulares, reservas, elenco, capitao);

        return Escalacao.Criar(titulares, reservas, capitao,
            cobradorPenalti: cobradores.penalti,
            cobradorFaltas: cobradores.faltas,
            cobradorEscanteios: cobradores.escanteios);
    }

    private static JogadorId SelecionarCapitao(JogadorId[] titulares, IReadOnlyList<Jogador> elenco)
    {
        var jogadores = elenco.Where(j => titulares.Contains(j.Id)).ToList();
        var maiorOverall = jogadores
            .OrderByDescending(j => j.AtributosTecnicos.Passe + j.AtributosMentais.Lideranca)
            .FirstOrDefault();

        return maiorOverall?.Id ?? titulares[0];
    }

    private static (JogadorId? penalti, JogadorId? faltas, JogadorId? escanteios) SelecionarCobradores(
        JogadorId[] titulares,
        JogadorId[] reservas,
        IReadOnlyList<Jogador> elenco,
        JogadorId capitao)
    {
        var todosIds = titulares.Concat(reservas).ToHashSet();
        var jogadores = elenco.Where(j => todosIds.Contains(j.Id)).ToList();

        var melhorPenalti = jogadores
            .OrderByDescending(j => j.AtributosTecnicos.Finalizacao)
            .FirstOrDefault();

        var melhorFaltas = jogadores
            .OrderByDescending(j => j.AtributosTecnicos.Passe)
            .FirstOrDefault();

        var melhorEscanteios = jogadores
            .OrderByDescending(j => j.AtributosTecnicos.Cruzamento)
            .FirstOrDefault();

        return (
            melhorPenalti?.Id ?? capitao,
            melhorFaltas?.Id ?? capitao,
            melhorEscanteios?.Id ?? capitao);
    }
}
