using FutSimulator.World;

namespace FutSimulator.Season;

public static class CompatibilidadePosicional
{
    public static bool SaoCompativeis(Posicao requerida, Posicao candidata)
    {
        if (requerida == candidata)
            return true;

        return (requerida, candidata) switch
        {
            (Posicao.Goleiro, _) => false,

            (Posicao.Zagueiro, Posicao.LateralDireito) => true,
            (Posicao.Zagueiro, Posicao.LateralEsquerdo) => true,
            (Posicao.LateralDireito, Posicao.Zagueiro) => true,
            (Posicao.LateralDireito, Posicao.LateralEsquerdo) => true,
            (Posicao.LateralEsquerdo, Posicao.Zagueiro) => true,
            (Posicao.LateralEsquerdo, Posicao.LateralDireito) => true,

            (Posicao.VolanteDefensivo, Posicao.Meia) => true,
            (Posicao.VolanteDefensivo, Posicao.MeiaAtacante) => true,
            (Posicao.Meia, Posicao.VolanteDefensivo) => true,
            (Posicao.Meia, Posicao.MeiaAtacante) => true,
            (Posicao.MeiaAtacante, Posicao.Meia) => true,
            (Posicao.MeiaAtacante, Posicao.PontaDireita) => true,
            (Posicao.MeiaAtacante, Posicao.PontaEsquerda) => true,
            (Posicao.MeiaAtacante, Posicao.CentroAvante) => true,

            (Posicao.PontaDireita, Posicao.PontaEsquerda) => true,
            (Posicao.PontaDireita, Posicao.MeiaAtacante) => true,
            (Posicao.PontaDireita, Posicao.CentroAvante) => true,
            (Posicao.PontaEsquerda, Posicao.PontaDireita) => true,
            (Posicao.PontaEsquerda, Posicao.MeiaAtacante) => true,
            (Posicao.PontaEsquerda, Posicao.CentroAvante) => true,

            (Posicao.CentroAvante, Posicao.MeiaAtacante) => true,
            (Posicao.CentroAvante, Posicao.PontaDireita) => true,
            (Posicao.CentroAvante, Posicao.PontaEsquerda) => true,

            (_, _) => false
        };
    }
}
