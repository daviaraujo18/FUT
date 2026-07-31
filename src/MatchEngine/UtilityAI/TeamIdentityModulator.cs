using FutSimulator.Season;

namespace FutSimulator.MatchEngine;

internal sealed class TeamIdentityModulator
{
    private const double AltoFavor = 1.35;
    private const double ExtraFavor = 1.4;
    private const double MedioFavor = 1.2;
    private const double MedioContra = 0.85;

    public double Calcular(TeamIdentity identity, TipoAcao acao)
    {
        double v = 1.0;
        v *= ModVisaoTatica(identity.VisaoTatica, acao);
        v *= ModPressao(identity.Pressao, acao);
        v *= ModLinhaDefensiva(identity.LinhaDefensiva, acao);
        v *= ModAmplitude(identity.Amplitude, acao);
        v *= ModRitmo(identity.Ritmo, acao);
        v *= ModConstrucao(identity.Construcao, acao);
        v *= ModTransicao(identity.Transicao, acao);
        return Math.Clamp(v, 0.5, 2.0);
    }

    private static double ModVisaoTatica(VisaoTatica visao, TipoAcao acao) => (visao, acao) switch
    {
        (VisaoTatica.PosseBola, TipoAcao.Passe) => AltoFavor,
        (VisaoTatica.PosseBola, TipoAcao.CobrirLinhaPasse) => MedioFavor,
        (VisaoTatica.PosseBola, TipoAcao.Recuar) => 1.1,
        (VisaoTatica.PosseBola, TipoAcao.Conduzir) => 0.8,
        (VisaoTatica.PosseBola, TipoAcao.Finalizar) => 0.8,
        (VisaoTatica.PosseBola, TipoAcao.Cruzar) => 0.8,

        (VisaoTatica.ContraAtaque, TipoAcao.Conduzir) => AltoFavor,
        (VisaoTatica.ContraAtaque, TipoAcao.Passe) => MedioFavor,
        (VisaoTatica.ContraAtaque, TipoAcao.Finalizar) => MedioFavor,
        (VisaoTatica.ContraAtaque, TipoAcao.Cruzar) => 1.1,
        (VisaoTatica.ContraAtaque, TipoAcao.OcuparEspaco) => 0.7,
        (VisaoTatica.ContraAtaque, TipoAcao.Recuar) => 0.7,

        (VisaoTatica.Ofensiva, TipoAcao.Finalizar) => AltoFavor,
        (VisaoTatica.Ofensiva, TipoAcao.Conduzir) => MedioFavor,
        (VisaoTatica.Ofensiva, TipoAcao.Cruzar) => MedioFavor,
        (VisaoTatica.Ofensiva, TipoAcao.Passe) => 1.1,
        (VisaoTatica.Ofensiva, TipoAcao.Desarmar) => 0.7,
        (VisaoTatica.Ofensiva, TipoAcao.Recuar) => 0.7,
        (VisaoTatica.Ofensiva, TipoAcao.Cortar) => 0.8,
        (VisaoTatica.Ofensiva, TipoAcao.Marcar) => 0.8,

        (VisaoTatica.Defensiva, TipoAcao.Desarmar) => AltoFavor,
        (VisaoTatica.Defensiva, TipoAcao.Cortar) => AltoFavor,
        (VisaoTatica.Defensiva, TipoAcao.Recuar) => AltoFavor,
        (VisaoTatica.Defensiva, TipoAcao.Marcar) => MedioFavor,
        (VisaoTatica.Defensiva, TipoAcao.CobrirLinhaPasse) => MedioFavor,
        (VisaoTatica.Defensiva, TipoAcao.Finalizar) => 0.6,
        (VisaoTatica.Defensiva, TipoAcao.Cruzar) => 0.7,
        (VisaoTatica.Defensiva, TipoAcao.Conduzir) => 0.7,

        _ => 1.0
    };

    private static double ModPressao(int pressao, TipoAcao acao)
    {
        if (pressao >= 65)
        {
            return acao switch
            {
                TipoAcao.Marcar => MedioFavor,
                TipoAcao.Desarmar => MedioFavor,
                TipoAcao.OcuparEspaco => 0.85,
                TipoAcao.Recuar => 0.85,
                _ => 1.0
            };
        }
        if (pressao <= 35)
        {
            return acao switch
            {
                TipoAcao.OcuparEspaco => MedioFavor,
                TipoAcao.Recuar => AltoFavor * 0.95,
                TipoAcao.Marcar => 0.85,
                TipoAcao.Desarmar => 0.85,
                _ => 1.0
            };
        }
        return 1.0;
    }

    private static double ModLinhaDefensiva(int linha, TipoAcao acao)
    {
        if (linha >= 65)
        {
            return acao switch
            {
                TipoAcao.CobrirLinhaPasse => AltoFavor,
                TipoAcao.Marcar => 1.1,
                TipoAcao.Recuar => 0.85,
                TipoAcao.Cortar => 0.85,
                _ => 1.0
            };
        }
        if (linha <= 35)
        {
            return acao switch
            {
                TipoAcao.Recuar => AltoFavor,
                TipoAcao.Cortar => MedioFavor,
                TipoAcao.CobrirLinhaPasse => 0.85,
                TipoAcao.Marcar => 0.9,
                _ => 1.0
            };
        }
        return 1.0;
    }

    private static double ModAmplitude(int amplitude, TipoAcao acao)
    {
        if (amplitude >= 65)
        {
            return acao switch
            {
                TipoAcao.Cruzar => AltoFavor,
                TipoAcao.Conduzir => MedioFavor,
                TipoAcao.OcuparEspaco => 0.8,
                TipoAcao.Passe => 0.85,
                _ => 1.0
            };
        }
        if (amplitude <= 35)
        {
            return acao switch
            {
                TipoAcao.OcuparEspaco => AltoFavor,
                TipoAcao.Passe => 1.1,
                TipoAcao.Cruzar => 0.7,
                TipoAcao.Conduzir => 0.85,
                _ => 1.0
            };
        }
        return 1.0;
    }

    private static double ModRitmo(int ritmo, TipoAcao acao)
    {
        if (ritmo >= 65)
        {
            return acao switch
            {
                TipoAcao.Conduzir => AltoFavor,
                TipoAcao.Passe => MedioFavor,
                TipoAcao.Recuar => 0.85,
                TipoAcao.Virar => 0.85,
                _ => 1.0
            };
        }
        if (ritmo <= 35)
        {
            return acao switch
            {
                TipoAcao.Virar => MedioFavor,
                TipoAcao.Passe => 1.1,
                TipoAcao.Conduzir => 0.85,
                TipoAcao.Finalizar => 0.9,
                _ => 1.0
            };
        }
        return 1.0;
    }

    private static double ModConstrucao(Construcao construcao, TipoAcao acao) => (construcao, acao) switch
    {
        (Construcao.Curta, TipoAcao.Passe) => ExtraFavor,
        (Construcao.Curta, TipoAcao.CobrirLinhaPasse) => AltoFavor,
        (Construcao.Curta, TipoAcao.Cruzar) => 0.7,
        (Construcao.Curta, TipoAcao.Conduzir) => 0.85,

        (Construcao.Longa, TipoAcao.Cruzar) => AltoFavor,
        (Construcao.Longa, TipoAcao.Passe) => MedioFavor,
        (Construcao.Longa, TipoAcao.CobrirLinhaPasse) => 0.8,
        (Construcao.Longa, TipoAcao.Conduzir) => 0.85,

        (Construcao.LancamentoDireto, TipoAcao.Passe) => MedioFavor,
        (Construcao.LancamentoDireto, TipoAcao.Cruzar) => ExtraFavor,
        (Construcao.LancamentoDireto, TipoAcao.CobrirLinhaPasse) => 0.7,
        (Construcao.LancamentoDireto, TipoAcao.Conduzir) => 0.7,

        _ => 1.0
    };

    private static double ModTransicao(Transicao transicao, TipoAcao acao) => (transicao, acao) switch
    {
        (Transicao.Rapida, TipoAcao.Conduzir) => AltoFavor,
        (Transicao.Rapida, TipoAcao.Passe) => MedioFavor,
        (Transicao.Rapida, TipoAcao.Recuar) => 0.7,
        (Transicao.Rapida, TipoAcao.OcuparEspaco) => 0.7,

        (Transicao.Controlada, TipoAcao.OcuparEspaco) => AltoFavor,
        (Transicao.Controlada, TipoAcao.Recuar) => MedioFavor,
        (Transicao.Controlada, TipoAcao.Passe) => 0.85,
        (Transicao.Controlada, TipoAcao.Conduzir) => 0.85,

        _ => 1.0
    };
}
