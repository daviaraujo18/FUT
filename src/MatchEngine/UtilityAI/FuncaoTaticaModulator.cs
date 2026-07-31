using System.Collections.Frozen;

namespace FutSimulator.MatchEngine;

internal sealed class FuncaoTaticaModulator
{
    private static readonly FrozenDictionary<FuncaoTatica, FrozenDictionary<TipoAcao, double>> Pesos =
        new Dictionary<FuncaoTatica, FrozenDictionary<TipoAcao, double>>
        {
            [FuncaoTatica.Padrao] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.0 }, { TipoAcao.Conduzir, 1.0 }, { TipoAcao.Finalizar, 1.0 },
                { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.Marcar, 1.0 }, { TipoAcao.Recuar, 1.0 },
                { TipoAcao.Desarmar, 1.0 }, { TipoAcao.Cortar, 1.0 }, { TipoAcao.CobrirLinhaPasse, 1.0 },
                { TipoAcao.Cruzar, 1.0 }, { TipoAcao.Virar, 1.0 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Goleiro] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.0 }, { TipoAcao.OcuparEspaco, 0.5 }, { TipoAcao.Recuar, 1.5 },
                { TipoAcao.MoverBola, 1.0 }, { TipoAcao.Finalizar, 0.0 }, { TipoAcao.Conduzir, 0.0 },
                { TipoAcao.Desarmar, 0.0 }, { TipoAcao.Marcar, 0.3 }, { TipoAcao.Cortar, 1.5 },
                { TipoAcao.CobrirLinhaPasse, 0.5 }, { TipoAcao.Cruzar, 0.0 },
                { TipoAcao.DefenderFinalizacao, 2.0 }, { TipoAcao.DefenderPenalti, 2.0 },
                { TipoAcao.SairGol, 1.5 }, { TipoAcao.ReporBola, 1.5 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Zagueiro] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.0 }, { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.Marcar, 1.5 },
                { TipoAcao.Desarmar, 1.5 }, { TipoAcao.Cortar, 1.8 }, { TipoAcao.CobrirLinhaPasse, 1.5 },
                { TipoAcao.Recuar, 1.3 }, { TipoAcao.Finalizar, 0.2 }, { TipoAcao.Conduzir, 0.3 },
                { TipoAcao.Cruzar, 0.2 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.LateralDefensivo] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.0 }, { TipoAcao.Marcar, 1.3 }, { TipoAcao.Desarmar, 1.3 },
                { TipoAcao.Cortar, 1.0 }, { TipoAcao.CobrirLinhaPasse, 1.3 }, { TipoAcao.Recuar, 1.2 },
                { TipoAcao.Conduzir, 0.8 }, { TipoAcao.Cruzar, 1.0 }, { TipoAcao.Finalizar, 0.1 },
                { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.LateralApoiador] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Cruzar, 2.0 }, { TipoAcao.Conduzir, 1.5 }, { TipoAcao.Passe, 1.2 },
                { TipoAcao.Marcar, 1.0 }, { TipoAcao.Desarmar, 0.8 }, { TipoAcao.Finalizar, 0.2 },
                { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.CobrirLinhaPasse, 0.8 },
                { TipoAcao.Recuar, 0.8 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.VolanteDefensivo] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Desarmar, 1.8 }, { TipoAcao.Marcar, 1.5 }, { TipoAcao.Cortar, 1.3 },
                { TipoAcao.CobrirLinhaPasse, 1.5 }, { TipoAcao.Passe, 1.2 }, { TipoAcao.Recuar, 1.3 },
                { TipoAcao.Finalizar, 0.3 }, { TipoAcao.Conduzir, 0.4 }, { TipoAcao.Cruzar, 0.2 },
                { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.VolanteBoxToBox] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Desarmar, 1.8 }, { TipoAcao.Passe, 1.5 }, { TipoAcao.Recuar, 1.3 },
                { TipoAcao.Finalizar, 0.6 }, { TipoAcao.Conduzir, 1.0 }, { TipoAcao.Marcar, 1.2 },
                { TipoAcao.Cortar, 0.8 }, { TipoAcao.CobrirLinhaPasse, 1.0 }, { TipoAcao.Cruzar, 0.4 },
                { TipoAcao.OcuparEspaco, 1.0 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Meia] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.8 }, { TipoAcao.Conduzir, 1.2 }, { TipoAcao.Finalizar, 0.8 },
                { TipoAcao.CobrirLinhaPasse, 1.2 }, { TipoAcao.Marcar, 0.6 }, { TipoAcao.Desarmar, 0.5 },
                { TipoAcao.Recuar, 0.7 }, { TipoAcao.OcuparEspaco, 1.2 }, { TipoAcao.Cruzar, 0.6 },
                { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.MeiaAtacante] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Passe, 1.5 }, { TipoAcao.Finalizar, 1.5 }, { TipoAcao.Conduzir, 1.3 },
                { TipoAcao.CobrirLinhaPasse, 0.5 }, { TipoAcao.Marcar, 0.4 }, { TipoAcao.Desarmar, 0.3 },
                { TipoAcao.Recuar, 0.3 }, { TipoAcao.OcuparEspaco, 1.2 }, { TipoAcao.Cruzar, 0.8 },
                { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Ponta] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Conduzir, 1.8 }, { TipoAcao.Cruzar, 1.5 }, { TipoAcao.Finalizar, 1.2 },
                { TipoAcao.Passe, 1.0 }, { TipoAcao.Desarmar, 0.3 }, { TipoAcao.Marcar, 0.3 },
                { TipoAcao.Recuar, 0.4 }, { TipoAcao.Cortar, 0.2 }, { TipoAcao.OcuparEspaco, 1.0 },
                { TipoAcao.CobrirLinhaPasse, 0.3 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Falso9] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Finalizar, 2.0 }, { TipoAcao.Conduzir, 1.5 }, { TipoAcao.Passe, 1.2 },
                { TipoAcao.Desarmar, 0.3 }, { TipoAcao.Cruzar, 0.5 }, { TipoAcao.Marcar, 0.3 },
                { TipoAcao.Recuar, 0.4 }, { TipoAcao.OcuparEspaco, 1.5 }, { TipoAcao.CobrirLinhaPasse, 0.3 },
                { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.CentroAvante] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Finalizar, 2.0 }, { TipoAcao.Passe, 0.8 },
                { TipoAcao.Conduzir, 1.0 }, { TipoAcao.OcuparEspaco, 1.3 },
                { TipoAcao.Cruzar, 0.3 }, { TipoAcao.Desarmar, 0.2 }, { TipoAcao.Marcar, 0.3 },
                { TipoAcao.Recuar, 0.2 }, { TipoAcao.CobrirLinhaPasse, 0.2 },
                { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.SegundoAtacante] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Finalizar, 1.5 }, { TipoAcao.Passe, 1.3 }, { TipoAcao.Conduzir, 1.3 },
                { TipoAcao.OcuparEspaco, 1.5 }, { TipoAcao.Marcar, 0.5 }, { TipoAcao.Desarmar, 0.4 },
                { TipoAcao.Recuar, 0.5 }, { TipoAcao.Cruzar, 0.6 }, { TipoAcao.CobrirLinhaPasse, 0.4 },
                { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),

            [FuncaoTatica.Libero] = new Dictionary<TipoAcao, double>
            {
                { TipoAcao.Cortar, 2.0 }, { TipoAcao.CobrirLinhaPasse, 2.0 }, { TipoAcao.Recuar, 1.5 },
                { TipoAcao.Passe, 1.0 }, { TipoAcao.Finalizar, 0.0 }, { TipoAcao.Conduzir, 0.3 },
                { TipoAcao.Desarmar, 1.0 }, { TipoAcao.Marcar, 1.0 }, { TipoAcao.Cruzar, 0.2 },
                { TipoAcao.OcuparEspaco, 1.2 }, { TipoAcao.MoverBola, 1.0 },
            }.ToFrozenDictionary(),
        }.ToFrozenDictionary();

    public double Calcular(FuncaoTatica funcao, TipoAcao acao)
    {
        if (!Pesos.TryGetValue(funcao, out var pesosFuncao))
            return 1.0;
        return pesosFuncao.TryGetValue(acao, out double peso) ? peso : 1.0;
    }
}
