namespace FutSimulator.MatchEngine;

internal enum ResultadoTipo
{
    Sucesso,
    Falha,
    SucessoParcial
}

internal sealed record ResultadoAcao(
    ResultadoTipo Tipo,
    double ProbabilidadeBase,
    double RandomRoll,
    Dictionary<string, object>? Metadados
);
