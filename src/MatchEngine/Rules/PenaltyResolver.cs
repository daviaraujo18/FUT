using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

internal sealed record ResultadoPenalti(
    bool Gol,
    ResultadoAcao Resultado,
    int IndiceCobrador,
    int IndiceGoleiro,
    string Descricao);

internal sealed class PenaltyResolver
{
    // Nota (Tarefa 6.13, Sprint 6): `DetectarArea` (detecção de área de pênalti
    // baseada em `atacaDireita`) foi removido por ser código morto — a detecção
    // efetivamente usada em produção é `FoulDetector.EstaNaArea`, que já
    // considera a troca de lado no 2º tempo (corrigida no Bug Finder Round 3 da
    // Sprint 5). Achado registrado em `iteration_5.md`, item 3 do débito técnico.

    public ResultadoPenalti ExecutarCobranca(
        int indiceCobrador,
        int indiceGoleiro,
        AtributosTecnicos tecCobrador,
        AtributosMentais menCobrador,
        AtributosFisicos fisGoleiro,
        AtributosMentais menGoleiro,
        IRandomEngine random,
        bool modoDebug = false)
    {
        double goalChance = CalcularChanceGol(tecCobrador, menCobrador, fisGoleiro, menGoleiro);

        double roll = random.NextDouble();
        ResultadoTipo tipo;

        string descricao;
        bool gol;

        if (roll < goalChance)
        {
            gol = true;
            tipo = ResultadoTipo.Sucesso;
            descricao = "Goooool! Pênalti convertido!";
        }
        else
        {
            gol = false;
            double saveProb = (fisGoleiro.Agilidade / 99.0) * 0.5
                            + (menGoleiro.Decisao / 99.0) * 0.3;

            double normalized = (roll - goalChance) / (1.0 - goalChance);

            if (normalized < saveProb)
            {
                tipo = ResultadoTipo.Falha;
                descricao = "Pênalti defendido pelo goleiro!";
            }
            else
            {
                tipo = ResultadoTipo.SucessoParcial;
                descricao = "Pênalti para fora!";
            }
        }

        Dictionary<string, object>? metadata = null;
        if (modoDebug)
        {
            metadata = new Dictionary<string, object>
            {
                ["tipo"] = gol ? "gol" : tipo == ResultadoTipo.Falha ? "defendido" : "fora",
                ["chance_gol"] = Math.Round(goalChance, 4),
                ["rolagem"] = Math.Round(roll, 4),
                ["cobrador_indice"] = indiceCobrador,
                ["goleiro_indice"] = indiceGoleiro
            };
        }

        var resultado = new ResultadoAcao(tipo, goalChance, roll, metadata);

        return new ResultadoPenalti(gol, resultado, indiceCobrador, indiceGoleiro, descricao);
    }

    private static double CalcularChanceGol(
        AtributosTecnicos tec, AtributosMentais men,
        AtributosFisicos fisGol, AtributosMentais menGol)
    {
        double ataque = (tec.Finalizacao / 99.0) * 0.6
                      + (men.Decisao / 99.0) * 0.4;

        double defesa = (fisGol.Agilidade / 99.0) * 0.6
                      + (menGol.Decisao / 99.0) * 0.4;

        double baseProb = ataque * (1.0 - defesa * 0.55);

        // Piso reduzido de 0.05 para 0.01 na Tarefa 6.10c (Sprint 6): o piso
        // anterior mantinha uma chance de gol não-desprezível (5%) mesmo no pior
        // cenário possível (cobrador com Finalização/Decisão mínimas vs goleiro
        // com Agilidade/Decisão máximas), o que fazia os testes de integração
        // que iteram várias cobranças nesse cenário extremo ocasionalmente
        // registrarem um gol improvável — ver `iteration_6.md` para antes/depois.
        return Math.Clamp(baseProb, 0.01, 0.88);
    }
}
