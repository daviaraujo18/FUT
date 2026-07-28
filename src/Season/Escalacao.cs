using FutSimulator.Core;

namespace FutSimulator.Season;

public readonly record struct Escalacao
{
    public JogadorId[] Titulares { get; }
    public JogadorId[] Reservas { get; }
    public JogadorId Capitao { get; }
    public JogadorId? CobradorPenalti { get; }
    public JogadorId? CobradorFaltas { get; }
    public JogadorId? CobradorEscanteios { get; }

    private Escalacao(
        JogadorId[] titulares,
        JogadorId[] reservas,
        JogadorId capitao,
        JogadorId? cobradorPenalti,
        JogadorId? cobradorFaltas,
        JogadorId? cobradorEscanteios)
    {
        Titulares = titulares;
        Reservas = reservas;
        Capitao = capitao;
        CobradorPenalti = cobradorPenalti;
        CobradorFaltas = cobradorFaltas;
        CobradorEscanteios = cobradorEscanteios;
    }

    public static Result<Escalacao> Criar(
        JogadorId[] titulares,
        JogadorId[] reservas,
        JogadorId capitao,
        JogadorId? cobradorPenalti = null,
        JogadorId? cobradorFaltas = null,
        JogadorId? cobradorEscanteios = null)
    {
        if (titulares is null || titulares.Length != 11)
            return Error.From("TITULARES_INVALIDOS",
                $"É necessário exatamente 11 titulares, mas foram fornecidos {(titulares?.Length ?? 0)}.");

        if (reservas is null || reservas.Length != 9)
            return Error.From("RESERVAS_INVALIDAS",
                $"É necessário exatamente 9 reservas, mas foram fornecidos {(reservas?.Length ?? 0)}.");

        if (titulares.Any(id => id == default))
            return Error.From("TITULAR_DEFAULT",
                "Todos os titulares devem ter um JogadorId válido.");

        if (reservas.Any(id => id == default))
            return Error.From("RESERVA_DEFAULT",
                "Todos os reservas devem ter um JogadorId válido.");

        var todosOsIds = titulares.Concat(reservas).ToList();
        if (todosOsIds.Distinct().Count() != todosOsIds.Count)
            return Error.From("JOGADOR_REPETIDO",
                "Um jogador não pode estar em mais de um slot na escalação.");

        if (capitao == default)
            return Error.From("CAPITAO_DEFAULT",
                "O capitão deve ser informado.");

        if (!titulares.Contains(capitao))
            return Error.From("CAPITAO_NAO_TITULAR",
                "O capitão deve estar entre os 11 titulares.");

        if (cobradorPenalti.HasValue)
        {
            if (cobradorPenalti.Value == default)
                return Error.From("COBRADOR_PENALTI_DEFAULT",
                    "O cobrador de pênaltis não pode ser um JogadorId vazio.");
            if (!todosOsIds.Contains(cobradorPenalti.Value))
                return Error.From("COBRADOR_PENALTI_FORA_ESCALACAO",
                    "O cobrador de pênaltis deve estar na escalação.");
        }

        if (cobradorFaltas.HasValue)
        {
            if (cobradorFaltas.Value == default)
                return Error.From("COBRADOR_FALTAS_DEFAULT",
                    "O cobrador de faltas não pode ser um JogadorId vazio.");
            if (!todosOsIds.Contains(cobradorFaltas.Value))
                return Error.From("COBRADOR_FALTAS_FORA_ESCALACAO",
                    "O cobrador de faltas deve estar na escalação.");
        }

        if (cobradorEscanteios.HasValue)
        {
            if (cobradorEscanteios.Value == default)
                return Error.From("COBRADOR_ESCANTEIOS_DEFAULT",
                    "O cobrador de escanteios não pode ser um JogadorId vazio.");
            if (!todosOsIds.Contains(cobradorEscanteios.Value))
                return Error.From("COBRADOR_ESCANTEIOS_FORA_ESCALACAO",
                    "O cobrador de escanteios deve estar na escalação.");
        }

        return new Escalacao(titulares, reservas, capitao, cobradorPenalti, cobradorFaltas, cobradorEscanteios);
    }
}
