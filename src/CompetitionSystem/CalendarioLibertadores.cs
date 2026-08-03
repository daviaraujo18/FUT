using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Resultado da geração do calendário da Libertadores (Tarefa 7.4): a fase de
/// grupos (pontos corridos dentro de cada grupo) já com rodadas/confrontos
/// sorteados, os grupos propriamente ditos (para inspeção/teste), e a
/// estrutura das fases de mata-mata subsequentes (oitavas em diante) — geradas
/// apenas estruturalmente, sem confrontos, pois dependem dos classificados
/// reais da fase de grupos (Tarefa 7.14, pós-rodada).
/// </summary>
public sealed class CalendarioLibertadores
{
    /// <summary>Fase de grupos, com todas as rodadas de pontos corridos já geradas.</summary>
    public Fase FaseDeGrupos { get; }

    /// <summary>
    /// Grupos sorteados (cada grupo é a lista de clubes que o compõem) — na
    /// mesma ordem em que aparecem como mandante/visitante dentro da fase de
    /// grupos.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<ClubeParticipanteId>> Grupos { get; }

    /// <summary>
    /// Fases de mata-mata (oitavas em diante), geradas apenas estruturalmente
    /// (nome/índice/referência ao <see cref="World.CompetitionConfig"/>, sem
    /// rodadas) — reaproveita o mesmo modelo de mata-mata da Copa do Brasil
    /// (Tarefa 7.3), sem duplicar lógica entre os dois torneios.
    /// </summary>
    public IReadOnlyList<Fase> FasesMataMata { get; }

    public CalendarioLibertadores(
        Fase faseDeGrupos,
        IReadOnlyList<IReadOnlyList<ClubeParticipanteId>> grupos,
        IReadOnlyList<Fase> fasesMataMata)
    {
        ArgumentNullException.ThrowIfNull(faseDeGrupos);
        ArgumentNullException.ThrowIfNull(grupos);
        ArgumentNullException.ThrowIfNull(fasesMataMata);

        FaseDeGrupos = faseDeGrupos;
        Grupos = grupos;
        FasesMataMata = fasesMataMata;
    }
}
