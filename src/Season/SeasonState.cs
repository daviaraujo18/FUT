namespace FutSimulator.Season;

/// <summary>
/// Ciclo de vida da Temporada: draft_pendente → em_andamento → encerrada.
/// </summary>
public enum SeasonState
{
    /// <summary>A temporada foi criada, aguardando execução do Draft global.</summary>
    DraftPendente,

    /// <summary>O Draft foi concluído e as competições estão em andamento.</summary>
    EmAndamento,

    /// <summary>Todas as competições foram finalizadas.</summary>
    Encerrada
}
