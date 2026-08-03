using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Par de clubes participantes de uma competição, com placar e status.
/// Imutável quanto à identidade (clubes, competição, fase, rodada) — essas
/// propriedades são somente leitura e definidas exclusivamente no construtor.
/// Mutável apenas quanto ao resultado (placar/status), e apenas através de
/// <see cref="RegistrarResultado"/>, chamado exclusivamente após um
/// <see cref="MatchResult"/> ser publicado pela Match Engine (nunca por
/// atribuição direta externa).
/// </summary>
public sealed class Confronto
{
    /// <summary>Identidade estável do confronto.</summary>
    public ConfrontoId Id { get; }

    /// <summary>Clube mandante. Parte da identidade — imutável após criação.</summary>
    public ClubeParticipanteId MandanteId { get; }

    /// <summary>Clube visitante. Parte da identidade — imutável após criação.</summary>
    public ClubeParticipanteId VisitanteId { get; }

    /// <summary>Nome da competição a que este confronto pertence. Parte da identidade.</summary>
    public string CompeticaoNome { get; }

    /// <summary>Fase da competição a que este confronto pertence. Parte da identidade.</summary>
    public FaseId FaseId { get; }

    /// <summary>Índice da rodada dentro da fase a que este confronto pertence. Parte da identidade.</summary>
    public int RodadaIndice { get; }

    /// <summary>Placar do confronto. <c>null</c> enquanto <see cref="Status"/> não for <see cref="StatusConfronto.Encerrado"/>.</summary>
    public Score? Placar { get; private set; }

    /// <summary>Status atual do confronto.</summary>
    public StatusConfronto Status { get; private set; }

    public Confronto(
        ConfrontoId id,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        string competicaoNome,
        FaseId faseId,
        int rodadaIndice)
    {
        if (mandanteId == visitanteId)
        {
            throw new ArgumentException("Mandante e visitante não podem ser o mesmo clube.", nameof(visitanteId));
        }

        if (string.IsNullOrWhiteSpace(competicaoNome))
        {
            throw new ArgumentException("Nome da competição não pode ser vazio.", nameof(competicaoNome));
        }

        if (rodadaIndice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rodadaIndice), "Índice de rodada não pode ser negativo.");
        }

        Id = id;
        MandanteId = mandanteId;
        VisitanteId = visitanteId;
        CompeticaoNome = competicaoNome;
        FaseId = faseId;
        RodadaIndice = rodadaIndice;
        Status = StatusConfronto.Agendado;
        Placar = null;
    }

    /// <summary>
    /// Marca o confronto como em andamento (partida iniciada na Match Engine).
    /// Só é permitido a partir do status <see cref="StatusConfronto.Agendado"/>.
    /// </summary>
    public void IniciarPartida()
    {
        if (Status != StatusConfronto.Agendado)
        {
            throw new InvalidOperationException(
                $"Confronto {Id.Value} não pode iniciar partida a partir do status {Status}.");
        }

        Status = StatusConfronto.EmAndamento;
    }

    /// <summary>
    /// Registra o placar final e encerra o confronto, a partir do
    /// <see cref="MatchResult"/> publicado pela Match Engine. Único ponto de
    /// mutação do resultado — nunca deve ser feito por atribuição direta.
    /// </summary>
    public void RegistrarResultado(MatchResult resultado)
    {
        if (Status == StatusConfronto.Encerrado)
        {
            throw new InvalidOperationException($"Confronto {Id.Value} já está encerrado.");
        }

        Placar = resultado.PlacarFinal;
        Status = StatusConfronto.Encerrado;
    }
}
