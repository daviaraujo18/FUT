using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public static class FormacaoHelper
{
    public static Result<IReadOnlyList<SlotPosicional>> ObterSlots(Formacao formacao)
    {
        return ObterSlots(formacao.Nome);
    }

    public static Result<IReadOnlyList<SlotPosicional>> ObterSlots(string nomeFormacao)
    {
        return nomeFormacao switch
        {
            "4-4-2" => Result<IReadOnlyList<SlotPosicional>>.Success(QuatroQuatroDois()),
            "4-3-3" => Result<IReadOnlyList<SlotPosicional>>.Success(QuatroTresTres()),
            "3-5-2" => Result<IReadOnlyList<SlotPosicional>>.Success(TresCincoDois()),
            "4-2-3-1" => Result<IReadOnlyList<SlotPosicional>>.Success(QuatroDoisTresUm()),
            "4-1-4-1" => Result<IReadOnlyList<SlotPosicional>>.Success(QuatroUmQuatroUm()),
            _ => Error.From("FORMACAO_NAO_RECONHECIDA",
                $"Formação '{nomeFormacao}' não reconhecida. " +
                $"Formações suportadas: 4-4-2, 4-3-3, 3-5-2, 4-2-3-1, 4-1-4-1.")
        };
    }

    private static IReadOnlyList<SlotPosicional> CriarSlots(IReadOnlyList<Posicao> posicoesTitulares, IReadOnlyList<Posicao> posicoesReservas)
    {
        var slots = new List<SlotPosicional>(20);
        for (int i = 0; i < posicoesTitulares.Count; i++)
            slots.Add(new SlotPosicional(posicoesTitulares[i], TipoSlot.Titular, i));
        for (int i = 0; i < posicoesReservas.Count; i++)
            slots.Add(new SlotPosicional(posicoesReservas[i], TipoSlot.Reserva, 11 + i));
        return slots.AsReadOnly();
    }

    private static IReadOnlyList<SlotPosicional> QuatroQuatroDois() => CriarSlots(
        [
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
        ],
        [
            Posicao.Goleiro,
            Posicao.Zagueiro,
            Posicao.LateralDireito,
            Posicao.LateralEsquerdo,
            Posicao.Meia,
            Posicao.Meia,
            Posicao.MeiaAtacante,
            Posicao.CentroAvante,
            Posicao.CentroAvante
        ]);

    private static IReadOnlyList<SlotPosicional> QuatroTresTres() => CriarSlots(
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
        ],
        [
            Posicao.Goleiro,
            Posicao.Zagueiro,
            Posicao.LateralDireito,
            Posicao.LateralEsquerdo,
            Posicao.Meia,
            Posicao.MeiaAtacante,
            Posicao.PontaDireita,
            Posicao.PontaEsquerda,
            Posicao.CentroAvante
        ]);

    private static IReadOnlyList<SlotPosicional> TresCincoDois() => CriarSlots(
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
        ],
        [
            Posicao.Goleiro,
            Posicao.Zagueiro,
            Posicao.LateralDireito,
            Posicao.LateralEsquerdo,
            Posicao.Meia,
            Posicao.Meia,
            Posicao.MeiaAtacante,
            Posicao.CentroAvante,
            Posicao.CentroAvante
        ]);

    private static IReadOnlyList<SlotPosicional> QuatroDoisTresUm() => CriarSlots(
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
        ],
        [
            Posicao.Goleiro,
            Posicao.Zagueiro,
            Posicao.LateralDireito,
            Posicao.LateralEsquerdo,
            Posicao.Meia,
            Posicao.VolanteDefensivo,
            Posicao.PontaDireita,
            Posicao.PontaEsquerda,
            Posicao.CentroAvante
        ]);

    private static IReadOnlyList<SlotPosicional> QuatroUmQuatroUm() => CriarSlots(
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
        ],
        [
            Posicao.Goleiro,
            Posicao.Zagueiro,
            Posicao.LateralDireito,
            Posicao.LateralEsquerdo,
            Posicao.Meia,
            Posicao.MeiaAtacante,
            Posicao.PontaDireita,
            Posicao.PontaEsquerda,
            Posicao.CentroAvante
        ]);
}
