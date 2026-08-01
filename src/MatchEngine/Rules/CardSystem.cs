using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

internal sealed class CardSystem
{
    /// <param name="agressividadeJogador">Agressividade do jogador que cometeu a falta.</param>
    /// <param name="jaTemAmarelo">Se o jogador já possui cartão amarelo na partida.</param>
    /// <param name="posX">Posição X da infração.</param>
    /// <param name="posY">Posição Y da infração.</param>
    /// <param name="defensorDefendeDireita">
    /// <c>true</c> se o time do jogador que cometeu a falta defende a área do
    /// lado direito (X próximo de 100) **no tempo atual da partida** — considera
    /// a troca de lado no 2º tempo (mesmo padrão de <see cref="FoulDetector.EstaNaArea"/>).
    /// </param>
    public (TipoEvento Tipo, string Motivo, string Descricao)? AplicarCartao(
        int agressividadeJogador,
        bool jaTemAmarelo,
        double posX,
        double posY,
        bool defensorDefendeDireita,
        IRandomEngine random)
    {
        // Jogador já com amarelo que comete nova falta → segundo amarelo → vermelho
        if (jaTemAmarelo)
        {
            return (TipoEvento.CartaoVermelho, "segundo_amarelo",
                "Segundo cartão amarelo! Jogador expulso.");
        }

        // Vermelho direto: agressividade muito alta
        if (agressividadeJogador >= 85 && random.NextDouble() < 0.20)
        {
            return (TipoEvento.CartaoVermelho, "vermelho_direto",
                "Falta violenta! Cartão vermelho direto.");
        }

        // Amarelo: baseado na agressividade e posição.
        // Calibração Tarefa 6.10a (Sprint 6): a fórmula linear anterior
        // ((agressividade/99)*0.35) ainda produzia ~1.8% de chance de amarelo
        // mesmo com agressividade muito baixa (5), o que eventualmente disparava
        // em 50 seeds fixos (teste `CardSystem_AgressividadeBaixa_SemAmarelo`).
        // Piso de 15 (abaixo do qual a chance é zero) garante que agressividade
        // baixa nunca produza cartão, preservando a proporcionalidade acima do piso.
        const double AgressividadeMinimaAmarelo = 15.0;
        double agressividadeEfetiva = Math.Max(0.0, agressividadeJogador - AgressividadeMinimaAmarelo);
        double yellowProb = (agressividadeEfetiva / (99.0 - AgressividadeMinimaAmarelo)) * 0.45;

        // Próximo da própria área → falta tática com mais chance de amarelo
        double ownBoxDist = defensorDefendeDireita ? 100.0 - posX : posX;
        if (ownBoxDist < 20.0)
            yellowProb *= 1.5;

        if (random.NextDouble() < yellowProb)
        {
            return (TipoEvento.CartaoAmarelo, "amarelo",
                "Cartão amarelo por falta dura.");
        }

        return null;
    }
}
