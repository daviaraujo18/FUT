namespace FutSimulator.MatchEngine;

/// <summary>
/// Tipos de evento atômico gerados durante a partida.
/// Sprint 4 utiliza: ApitoInicial, ApitoFinal, Passe, Finalizacao, Gol,
/// Defesa, Posse, Falta, Substituicao, BolaFora, InicioSegundoTempo, Acrescimo.
/// Os demais são preparação para Sprint 5.
/// </summary>
public enum TipoEvento
{
    ApitoInicial,
    ApitoFinal,
    Passe,
    Finalizacao,
    Gol,
    Defesa,
    Posse,
    Falta,
    Substituicao,
    Impedimento,
    Escanteio,
    Lateral,
    TiroDeMeta,
    CartaoAmarelo,
    CartaoVermelho,
    Penalti,
    InicioSegundoTempo,
    Acrescimo,
    BolaFora,
    InicioProrrogacao,
    FimProrrogacao,
    InicioPenaltis,
    FimPenaltis
}
