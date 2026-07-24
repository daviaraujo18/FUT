using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.Draft;

/// <summary>
/// Serviço responsável por processar a escolha de um candidato entre os 5
/// disponíveis em um slot do Draft, tanto para o usuário (índice explícito)
/// quanto para a IA (aleatória via RandomEngine, RN-16).
/// </summary>
public interface IDraftChoiceHandler
{
    /// <summary>
    /// Processa a escolha do usuário para um slot específico.
    /// </summary>
    /// <param name="clube">Clube participante que está escolhendo.</param>
    /// <param name="slot">Slot sorteado com os 5 candidatos.</param>
    /// <param name="indiceEscolhido">Índice do candidato escolhido (0-4).</param>
    /// <param name="poolTracker">Tracker do pool para remover o jogador selecionado.</param>
    /// <returns>Success com o registro da escolha, ou Failure se o índice for inválido ou o jogador já foi selecionado.</returns>
    Result<DraftLogEntry> EscolherParaUsuario(
        ClubeParticipante clube,
        SlotSorteio slot,
        int indiceEscolhido,
        DraftPoolTracker poolTracker);

    /// <summary>
    /// Processa a escolha aleatória da IA para um slot específico.
    /// A escolha é puramente aleatória — não consulta atributos (RN-16).
    /// Usa sub-stream derivado: "draft_ia_choice_{clubeId}_{slotIndex}".
    /// </summary>
    /// <param name="clube">Clube participante que está escolhendo.</param>
    /// <param name="slot">Slot sorteado com os 5 candidatos.</param>
    /// <param name="randomEngine">RandomEngine mestre para derivação do sub-stream.</param>
    /// <param name="poolTracker">Tracker do pool para remover o jogador selecionado.</param>
    /// <returns>Success com o registro da escolha, ou Failure se o jogador já foi selecionado.</returns>
    Result<DraftLogEntry> EscolherParaIA(
        ClubeParticipante clube,
        SlotSorteio slot,
        IRandomEngine randomEngine,
        DraftPoolTracker poolTracker);
}
