using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Helper provisório para obter a lista de slots posicionais a partir de uma formação.
/// <para>
/// ⚠️ Implementação simplificada — será substituída pela Tarefa 7 (Formação Permanente).
/// Atualmente suporta formações: 4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1.
/// </para>
/// </summary>
public static class FormacaoHelper
{
    /// <summary>
    /// Retorna a lista de 20 slots posicionais (11 titulares + 9 reservas)
    /// para a formação informada.
    /// </summary>
    /// <param name="formacao">A formação tática (ex: "4-4-2", "4-3-3").</param>
    /// <returns>Lista de 20 posições representando os slots do clube.</returns>
    /// <exception cref="ArgumentException">Se a formação não for reconhecida.</exception>
    public static IReadOnlyList<Posicao> ObterSlots(Formacao formacao)
    {
        return formacao.Nome switch
        {
            "4-4-2" => QuatroQuatroDois(),
            "4-3-3" => QuatroTresTres(),
            "3-5-2" => TresCincoDois(),
            "4-2-3-1" => QuatroDoisTresUm(),
            "4-1-4-1" => QuatroUmQuatroUm(),
            _ => throw new ArgumentException(
                $"Formação '{formacao.Nome}' não reconhecida. " +
                $"Formações suportadas: 4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1.",
                nameof(formacao))
        };
    }

    // ──────────────────────────────────────────────
    // Formações: 11 titulares + 9 reservas = 20 slots
    // ──────────────────────────────────────────────

    /// <summary>4-4-2: Goleiro, LD, ZG, ZG, LE, MD, MC, MC, ME, CA, CA + 9 reservas</summary>
    private static IReadOnlyList<Posicao> QuatroQuatroDois() =>
    [
        // Titulares
        Posicao.Goleiro,
        Posicao.LateralDireito,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.CentroAvante,
        Posicao.CentroAvante,
        // Reservas
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.CentroAvante,
        Posicao.CentroAvante
    ];

    /// <summary>4-3-3: Goleiro, LD, ZG, ZG, LE, MD, MC, ME, PD, CA, PE + 9 reservas</summary>
    private static IReadOnlyList<Posicao> QuatroTresTres() =>
    [
        Posicao.Goleiro,
        Posicao.LateralDireito,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.LateralEsquerdo,
        Posicao.VolanteDefensivo,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.PontaDireita,
        Posicao.CentroAvante,
        Posicao.PontaEsquerda,
        // Reservas
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.PontaDireita,
        Posicao.PontaEsquerda,
        Posicao.CentroAvante
    ];

    /// <summary>3-5-2: Goleiro, ZG, ZG, ZG, LD, LE, MD, MC, ME, CA, CA + 9 reservas</summary>
    private static IReadOnlyList<Posicao> TresCincoDois() =>
    [
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.VolanteDefensivo,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.CentroAvante,
        Posicao.CentroAvante,
        // Reservas
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.CentroAvante,
        Posicao.CentroAvante
    ];

    /// <summary>4-2-3-1: Goleiro, LD, ZG, ZG, LE, MD, MC, PD, MA, PE, CA + 9 reservas</summary>
    private static IReadOnlyList<Posicao> QuatroDoisTresUm() =>
    [
        Posicao.Goleiro,
        Posicao.LateralDireito,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.LateralEsquerdo,
        Posicao.VolanteDefensivo,
        Posicao.Meia,
        Posicao.PontaDireita,
        Posicao.MeiaAtacante,
        Posicao.PontaEsquerda,
        Posicao.CentroAvante,
        // Reservas
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.VolanteDefensivo,
        Posicao.PontaDireita,
        Posicao.PontaEsquerda,
        Posicao.CentroAvante
    ];

    /// <summary>4-1-4-1: Goleiro, LD, ZG, ZG, LE, MD, PD, MC, MC, PE, CA + 9 reservas</summary>
    private static IReadOnlyList<Posicao> QuatroUmQuatroUm() =>
    [
        Posicao.Goleiro,
        Posicao.LateralDireito,
        Posicao.Zagueiro,
        Posicao.Zagueiro,
        Posicao.LateralEsquerdo,
        Posicao.VolanteDefensivo,
        Posicao.PontaDireita,
        Posicao.Meia,
        Posicao.Meia,
        Posicao.PontaEsquerda,
        Posicao.CentroAvante,
        // Reservas
        Posicao.Goleiro,
        Posicao.Zagueiro,
        Posicao.LateralDireito,
        Posicao.LateralEsquerdo,
        Posicao.Meia,
        Posicao.MeiaAtacante,
        Posicao.PontaDireita,
        Posicao.PontaEsquerda,
        Posicao.CentroAvante
    ];
}
