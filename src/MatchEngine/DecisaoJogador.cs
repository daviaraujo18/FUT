using System.Collections.Generic;

namespace FutSimulator.MatchEngine;

public readonly record struct DecisaoJogador
{
    public TipoAcao Acao { get; }
    public double AlvoX { get; }
    public double AlvoY { get; }
    public double Intensidade { get; }
    public Dictionary<string, object>? Metadata { get; }

    public DecisaoJogador(TipoAcao acao, double alvoX, double alvoY, double intensidade,
        Dictionary<string, object>? metadata = null)
    {
        Acao = acao;
        AlvoX = alvoX;
        AlvoY = alvoY;
        Intensidade = Math.Clamp(intensidade, 0.0, 1.0);
        Metadata = metadata is not null ? new Dictionary<string, object>(metadata) : null;
    }
}
