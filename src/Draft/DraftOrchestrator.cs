using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Orquestrador do Draft global.
/// <para>
/// Para cada slot posicional (0 a 19), processa todos os clubes em ordem,
/// sorteia 5 candidatos por slot, faz a escolha (IA para todos no MVP),
/// e ao final preenche os elencos, valida e transiciona a temporada.
/// </para>
/// </summary>
public sealed class DraftOrchestrator : IDraftOrchestrator
{
    private readonly IDraftSorter _sorter;
    private readonly IDraftChoiceHandler _choiceHandler;
    private readonly IFormacaoValidator _formacaoValidator;

    public DraftOrchestrator(
        IDraftSorter sorter,
        IDraftChoiceHandler choiceHandler,
        IFormacaoValidator? formacaoValidator = null)
    {
        _sorter = sorter ?? throw new ArgumentNullException(nameof(sorter));
        _choiceHandler = choiceHandler ?? throw new ArgumentNullException(nameof(choiceHandler));
        _formacaoValidator = formacaoValidator ?? new FormacaoValidator();
    }

    public Result<DraftResult> ExecutarDraft(
        IReadOnlyList<ClubeParticipante> clubes,
        Temporada temporada,
        DraftPool pool,
        IRandomEngine randomEngine,
        ClubeParticipanteId? usuarioClubeId = null,
        IUserInputStub? userInput = null)
    {
        // ── Validação de argumentos ──
        if (clubes is null || clubes.Count == 0)
            return Error.From("INVALID_CLUBES", "A lista de clubes participantes não pode ser nula ou vazia.");
        if (temporada is null)
            return Error.From("NULL_TEMPORADA", "A temporada não pode ser nula.");
        if (pool is null)
            return Error.From("NULL_POOL", "O DraftPool não pode ser nulo.");
        if (randomEngine is null)
            return Error.From("NULL_ENGINE", "A RandomEngine não pode ser nula.");
        if (usuarioClubeId.HasValue && userInput is null)
            return Error.From(
                "NULL_USER_INPUT",
                "O IUserInputStub é obrigatório quando usuarioClubeId é informado.");

        // ── Deriva engine do orchestrator ──
        var orcEngine = randomEngine.Derive($"draft_orchestrator_{temporada.Seed}");

        // ── Obter slots posicionais e sortear candidatos para cada clube ──
        // Guarda: (clube, lista de SlotSorteio, lista de jogadores escolhidos)
        var clubesData = new List<(ClubeParticipante clube, IReadOnlyList<SlotSorteio> slots, List<Jogador> escolhidos)>();

        foreach (var clube in clubes)
        {
            var slotsResult = FormacaoHelper.ObterSlots(clube.Formacao);
            if (slotsResult.IsFailure)
                return Error.From(
                    "FORMACAO_INVALIDA",
                    $"Formação inválida para o clube {clube.Clube.Nome}: {slotsResult.Error.Message}");

            var slotsPosicionais = slotsResult.Value;

            var preDraftResult = _formacaoValidator.ValidarPreDraft(clube.Formacao);
            if (preDraftResult.IsFailure)
                return preDraftResult.Error;

            var sortResult = _sorter.SortearSlots(clube, slotsPosicionais, pool, orcEngine);
            if (sortResult.IsFailure)
                return sortResult.Error;

            clubesData.Add((clube, sortResult.Value, new List<Jogador>(20)));
        }

        // ── Tracker compartilhado entre todos os clubes (RN-19) ──
        var poolTracker = new DraftPoolTracker(pool);
        var draftLog = new DraftLog(temporada.Seed);

        // ─── Iteração por slot: 0..19 (11 titulares + 9 reservas) ───
        // Para cada slot, processa TODOS os clubes antes de passar ao próximo.
        for (int slotIndex = 0; slotIndex < 20; slotIndex++)
        {
            foreach (var (clube, slots, escolhidos) in clubesData)
            {
                var slotSorteio = slots[slotIndex];
                var isUserClub = usuarioClubeId.HasValue && clube.Id == usuarioClubeId.Value;

                DraftLogEntry entry;

                if (isUserClub && userInput is not null)
                {
                    // ── Escolha do usuário ──
                    var userIndex = userInput.EscolherIndice(0, 5);
                    var choiceResult = _choiceHandler.EscolherParaUsuario(
                        clube, slotSorteio, userIndex, poolTracker);

                    if (choiceResult.IsSuccess)
                    {
                        entry = choiceResult.Value;
                    }
                    else
                    {
                        // Fallback: o candidato escolhido pelo usuário já foi selecionado.
                        // Tenta os demais candidatos na ordem dos índices (0..4, determinística),
                        // pulando o índice original do usuário e candidatos indisponíveis.
                        entry = TryUserFallback(clube, slotSorteio, userIndex, poolTracker, slotIndex);
                        if (entry == default)
                        {
                            // Fallback amplo (débito Tarefa 6.11): os 5 candidatos originalmente
                            // sorteados para este slot podem já ter sido todos consumidos por
                            // outros clubes antes da vez deste clube (mais provável quanto mais
                            // clubes disputam a mesma posição sobre o mesmo pool). Amplia a busca
                            // para todo o pool da MESMA posição do slot (nunca para o pool
                            // global de outras posições — preserva a Lição L1: a decisão
                            // continua restrita ao conjunto candidato posicional do slot, apenas
                            // com um universo maior do que os 5 originalmente sorteados),
                            // usando um sub-stream determinístico próprio.
                            entry = TryWideUserFallback(clube, slotSorteio, pool, poolTracker, slotIndex);
                            if (entry == default)
                                return Error.From(
                                    "DRAFT_NO_AVAILABLE_CANDIDATES",
                                    $"Nenhum candidato disponível para o clube {clube.Clube.Nome} " +
                                    $"no slot {slotIndex} ({slotSorteio.Posicao}).");
                        }
                    }
                }
                else
                {
                    // ── Escolha da IA (existente, inalterada) ──
                    var choiceResult = _choiceHandler.EscolherParaIA(clube, slotSorteio, orcEngine, poolTracker);

                    if (choiceResult.IsSuccess)
                    {
                        entry = choiceResult.Value;
                    }
                    else
                    {
                        // Fallback: o candidato sorteado pela IA já foi selecionado por outro clube.
                        // Escolhe entre os disponíveis usando sub-stream derivado (determinístico).
                        var fallbackEngine = orcEngine.Derive($"draft_ia_fallback_{clube.Clube.Id}_{slotIndex}");
                        var disponiveis = slotSorteio.Candidatos
                            .Where(c => poolTracker.EstaDisponivel(c.Id))
                            .ToList();

                        if (disponiveis.Count == 0)
                        {
                            // Fallback amplo (débito Tarefa 6.11): os 5 candidatos originalmente
                            // sorteados já foram todos consumidos por outros clubes. Amplia a
                            // busca para todo o pool da MESMA posição do slot (preserva L1 —
                            // nunca pool global de outras posições), com sub-stream próprio.
                            var fallbackAmploEngine = orcEngine.Derive($"draft_ia_fallback_wide_{clube.Clube.Id}_{slotIndex}");
                            disponiveis = pool
                                .ObterPorPosicaoOuSecundaria(slotSorteio.Posicao)
                                .Where(c => poolTracker.EstaDisponivel(c.Id))
                                .ToList();

                            if (disponiveis.Count == 0)
                                return Error.From(
                                    "DRAFT_NO_AVAILABLE_CANDIDATES",
                                    $"Nenhum candidato disponível para o clube {clube.Clube.Nome} " +
                                    $"no slot {slotIndex} ({slotSorteio.Posicao}).");

                            fallbackAmploEngine.Shuffle(disponiveis);
                        }
                        else
                        {
                            fallbackEngine.Shuffle(disponiveis);
                        }

                        var fallbackCandidato = disponiveis[0];

                        var selectResult = poolTracker.Selecionar(fallbackCandidato.Id);
                        if (selectResult.IsFailure)
                            return selectResult.Error;

                        var rejeitados = slotSorteio.Candidatos
                            .Where(j => j.Id != fallbackCandidato.Id)
                            .ToList()
                            .AsReadOnly();

                        entry = new DraftLogEntry(
                            clube.Id,
                            slotIndex,
                            slotSorteio.Posicao,
                            slotSorteio.Candidatos,
                            fallbackCandidato,
                            rejeitados
                        );
                    }
                }

                // ── Após a escolha (usuário via fallback ou IA direta/fallback), registrar ──
                var addLogResult = draftLog.AddEntry(entry);
                if (addLogResult.IsFailure)
                    return addLogResult.Error;

                escolhidos.Add(entry.Escolhido);
            }
        }

        // ─── Preencher elencos ───
        foreach (var (clube, _, escolhidos) in clubesData)
        {
            var fillResult = clube.PreencherElenco(escolhidos);
            if (fillResult.IsFailure)
                return fillResult.Error;
        }

        // ─── Validação de compatibilidade elenco × formação (Tarefa 7) ───
        foreach (var (clube, _, _) in clubesData)
        {
            var compatResult = _formacaoValidator.ValidarElencoCompativel(clube.Formacao, clube.Elenco);
            if (compatResult.IsFailure)
                return compatResult.Error;
        }

        // ─── Validação pós-Draft (6c) ───
        // Tamanho: cada clube tem exatamente 20 (garantido pelo loop acima)
        // Duplicação zero (RN-19)
        var todosIds = clubesData
            .SelectMany(cd => cd.clube.Elenco)
            .Select(j => j.Id)
            .ToList();

        if (todosIds.Count != todosIds.Distinct().Count())
            return Error.From(
                "DUPLICATE_JOGADOR",
                "Um ou mais jogadores aparecem em mais de um elenco. " +
                "Isso viola RN-19 (zero duplicação entre elencos).");

        // ─── Transição de estado da temporada ───
        var transitionResult = temporada.AvancarParaEmAndamento();
        if (transitionResult.IsFailure)
            return transitionResult.Error;

        // ─── Finaliza o log ───
        var completeResult = draftLog.Complete();
        if (completeResult.IsFailure)
            return completeResult.Error;

        return new DraftResult(
            clubesData.Select(cd => cd.clube).ToList().AsReadOnly(),
            draftLog);
    }

    /// <summary>
    /// Fallback determinístico para a escolha do usuário: tenta os candidatos na ordem dos
    /// índices (0..4), pulando o índice original do usuário e candidatos já selecionados.
    /// Retorna a entry ou default se nenhum candidato estiver disponível.
    /// </summary>
    private static DraftLogEntry TryUserFallback(
        ClubeParticipante clube,
        SlotSorteio slotSorteio,
        int userOriginalIndex,
        DraftPoolTracker poolTracker,
        int slotIndex)
    {
        for (int i = 0; i < slotSorteio.Candidatos.Count; i++)
        {
            if (i == userOriginalIndex)
                continue;

            var candidato = slotSorteio.Candidatos[i];
            if (!poolTracker.EstaDisponivel(candidato.Id))
                continue;

            var selectResult = poolTracker.Selecionar(candidato.Id);
            if (selectResult.IsSuccess)
            {
                var rejeitados = slotSorteio.Candidatos
                    .Where(j => j.Id != candidato.Id)
                    .ToList()
                    .AsReadOnly();

                return new DraftLogEntry(
                    clube.Id,
                    slotIndex,
                    slotSorteio.Posicao,
                    slotSorteio.Candidatos,
                    candidato,
                    rejeitados
                );
            }
        }

        return default;
    }

    /// <summary>
    /// Fallback amplo determinístico para a escolha do usuário (débito Tarefa 6.11): usado
    /// quando os 5 candidatos originalmente sorteados para o slot já foram todos consumidos
    /// por outros clubes. Amplia a busca para todos os jogadores do pool com a MESMA posição
    /// do slot (primária ou secundária) — nunca para o pool global de outras posições,
    /// preservando a Lição L1 (a decisão da IA/usuário opera sobre o conjunto candidato
    /// posicional do slot, nunca sobre o pool inteiro). A ordenação por <see cref="JogadorId"/>
    /// (determinística, sem RNG) garante que a mesma seed sempre produza a mesma escolha de
    /// fallback (RN-30).
    /// </summary>
    private static DraftLogEntry TryWideUserFallback(
        ClubeParticipante clube,
        SlotSorteio slotSorteio,
        DraftPool pool,
        DraftPoolTracker poolTracker,
        int slotIndex)
    {
        var candidatosAmplos = pool
            .ObterPorPosicaoOuSecundaria(slotSorteio.Posicao)
            .OrderBy(j => j.Id.Value)
            .ToList();

        foreach (var candidato in candidatosAmplos)
        {
            if (!poolTracker.EstaDisponivel(candidato.Id))
                continue;

            var selectResult = poolTracker.Selecionar(candidato.Id);
            if (selectResult.IsSuccess)
            {
                var rejeitados = slotSorteio.Candidatos
                    .Where(j => j.Id != candidato.Id)
                    .ToList()
                    .AsReadOnly();

                return new DraftLogEntry(
                    clube.Id,
                    slotIndex,
                    slotSorteio.Posicao,
                    slotSorteio.Candidatos,
                    candidato,
                    rejeitados
                );
            }
        }

        return default;
    }
}
