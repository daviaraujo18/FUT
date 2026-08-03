namespace FutSimulator.CompetitionSystem;

/// <summary>Estado de resolução de um <see cref="Confronto"/>.</summary>
public enum StatusConfronto
{
    /// <summary>Confronto agendado, ainda não iniciado.</summary>
    Agendado,

    /// <summary>Partida do confronto em andamento na Match Engine.</summary>
    EmAndamento,

    /// <summary>Partida encerrada e resultado publicado.</summary>
    Encerrado
}
