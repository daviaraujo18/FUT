using FutSimulator.Core;

namespace FutSimulator.Season;

/// <summary>
/// Identifica qual componente de <see cref="TeamIdentity"/> um
/// <see cref="AjusteTaticoCommand"/> pretende alterar.
/// </summary>
public enum ComponenteTatico
{
    Pressao,
    LinhaDefensiva,
    Amplitude,
    Ritmo,
    VisaoTatica,
    Construcao,
    Transicao
}

/// <summary>
/// Comando estrutural que representa a intenção do treinador de ajustar um
/// componente de <see cref="TeamIdentity"/> durante uma partida.
///
/// <para>
/// Ver nota de escopo em <see cref="IMatchCommand"/>: este tipo apenas valida o
/// <paramref name="NovoValor"/> contra o domínio válido do componente escolhido
/// de <see cref="TeamIdentity"/> (RN-06) — nunca aplica o ajuste a nenhum
/// <see cref="TeamIdentity"/> real. O wiring tick-a-tick que consumiria este
/// comando durante a execução é débito formal da Sprint 11.
/// </para>
/// </summary>
public readonly record struct AjusteTaticoCommand : IMatchCommand
{
    public ComponenteTatico Componente { get; }

    /// <summary>
    /// Novo valor pretendido para o componente. Para componentes numéricos
    /// (<see cref="ComponenteTatico.Pressao"/>, <see cref="ComponenteTatico.LinhaDefensiva"/>,
    /// <see cref="ComponenteTatico.Amplitude"/>, <see cref="ComponenteTatico.Ritmo"/>)
    /// representa o valor 0-100 diretamente. Para componentes enumerados
    /// (<see cref="ComponenteTatico.VisaoTatica"/>, <see cref="ComponenteTatico.Construcao"/>,
    /// <see cref="ComponenteTatico.Transicao"/>) representa o valor inteiro
    /// subjacente do respectivo enum de <see cref="TeamIdentity"/>.
    /// </summary>
    public int NovoValor { get; }

    private AjusteTaticoCommand(ComponenteTatico componente, int novoValor)
    {
        Componente = componente;
        NovoValor = novoValor;
    }

    /// <summary>
    /// Cria e valida estruturalmente um comando de ajuste tático contra o
    /// domínio válido do componente escolhido de <see cref="TeamIdentity"/> —
    /// pura função de validação, sem exigir nenhuma partida em execução (RN-06).
    /// </summary>
    public static Result<AjusteTaticoCommand> Criar(ComponenteTatico componente, int novoValor)
    {
        switch (componente)
        {
            case ComponenteTatico.Pressao:
            case ComponenteTatico.LinhaDefensiva:
            case ComponenteTatico.Amplitude:
            case ComponenteTatico.Ritmo:
                if (novoValor < 0 || novoValor > 100)
                    return Error.From("VALOR_FORA_DO_DOMINIO",
                        $"O componente {componente} deve estar entre 0 e 100, mas foi informado {novoValor}.");
                break;

            case ComponenteTatico.VisaoTatica:
                if (!Enum.IsDefined(typeof(VisaoTatica), novoValor))
                    return Error.From("VALOR_FORA_DO_DOMINIO",
                        $"O valor {novoValor} não é um {nameof(VisaoTatica)} válido.");
                break;

            case ComponenteTatico.Construcao:
                if (!Enum.IsDefined(typeof(Construcao), novoValor))
                    return Error.From("VALOR_FORA_DO_DOMINIO",
                        $"O valor {novoValor} não é um {nameof(Construcao)} válido.");
                break;

            case ComponenteTatico.Transicao:
                if (!Enum.IsDefined(typeof(Transicao), novoValor))
                    return Error.From("VALOR_FORA_DO_DOMINIO",
                        $"O valor {novoValor} não é um {nameof(Transicao)} válido.");
                break;

            default:
                return Error.From("COMPONENTE_DESCONHECIDO",
                    $"Componente tático desconhecido: {componente}.");
        }

        return new AjusteTaticoCommand(componente, novoValor);
    }
}
