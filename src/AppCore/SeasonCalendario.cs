using System.Reflection;
using FutSimulator.CompetitionSystem;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;

namespace FutSimulator.App;

/// <summary>
/// Estado composto do calendário completo de uma temporada (Tarefa 8.4): o
/// calendário dos três torneios (Brasileirão + Copa do Brasil + Libertadores),
/// gerado uma única vez por <see cref="SeasonLoopOrquestrador.GerarCalendario"/>,
/// mais os cursores/estado mutável necessários para
/// <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/> avançar
/// rodada a rodada até o fim, sem pular nem repetir nenhuma.
/// </summary>
/// <remarks>
/// Mero contêiner de estado — nenhuma lógica de negócio própria. A geração de
/// cada torneio é feita inteiramente pelos geradores já existentes da
/// Sprint 7 (<see cref="CalendarioBrasileiraoGenerator"/>,
/// <see cref="CalendarioCopaDoBrasilGenerator"/>,
/// <see cref="CalendarioLibertadoresGenerator"/>); este tipo apenas os agrega
/// e rastreia o progresso da execução.
/// </remarks>
public sealed class SeasonCalendario
{
    /// <summary>Fase única de pontos corridos do Brasileirão, com todas as rodadas já geradas.</summary>
    public Fase Brasileirao { get; }

    /// <summary>Classificação de pontos corridos do Brasileirão, atualizada rodada a rodada.</summary>
    public ClassificacaoFase ClassificacaoBrasileirao { get; }

    /// <summary>Índice, dentro de <see cref="Brasileirao"/>.Rodadas, da próxima rodada a executar.</summary>
    public int BrasileiraoCursor { get; internal set; }

    private readonly List<Fase> _fasesCopaDoBrasil;

    /// <summary>Todas as fases estruturais de mata-mata da Copa do Brasil (Quartas em diante).</summary>
    public IReadOnlyList<Fase> FasesCopaDoBrasil => _fasesCopaDoBrasil;

    /// <summary>Índice da fase de mata-mata da Copa do Brasil atualmente em execução.</summary>
    public int FaseCopaDoBrasilAtualIndice { get; internal set; }

    /// <summary>Índice, dentro da fase atual da Copa do Brasil, da próxima rodada a executar.</summary>
    public int CopaDoBrasilCursor { get; internal set; }

    /// <summary>Fase de grupos da Libertadores, com todas as rodadas de pontos corridos já geradas.</summary>
    public Fase LibertadoresGrupos { get; }

    /// <summary>Grupos sorteados da fase de grupos da Libertadores (para apuração dos classificados).</summary>
    public IReadOnlyList<IReadOnlyList<ClubeParticipanteId>> GruposLibertadores { get; }

    /// <summary>Classificação de pontos corridos da fase de grupos da Libertadores.</summary>
    public ClassificacaoFase ClassificacaoLibertadoresGrupos { get; }

    /// <summary>Índice, dentro de <see cref="LibertadoresGrupos"/>.Rodadas, da próxima rodada a executar.</summary>
    public int LibertadoresGruposCursor { get; internal set; }

    /// <summary><c>true</c> assim que a fase de grupos da Libertadores está inteiramente resolvida.</summary>
    public bool LibertadoresGruposResolvidos { get; internal set; }

    private readonly List<Fase> _fasesMataMataLibertadores;

    /// <summary>Todas as fases estruturais de mata-mata da Libertadores (oitavas em diante).</summary>
    public IReadOnlyList<Fase> FasesMataMataLibertadores => _fasesMataMataLibertadores;

    /// <summary>Índice da fase de mata-mata da Libertadores atualmente em execução, ou -1 se ainda não iniciada.</summary>
    public int FaseMataMataLibertadoresAtualIndice { get; internal set; } = -1;

    /// <summary>Índice, dentro da fase atual de mata-mata da Libertadores, da próxima rodada a executar.</summary>
    public int LibertadoresMataMataCursor { get; internal set; }

    /// <summary>
    /// Clube campeão da Copa do Brasil (classificado final da última fase de
    /// mata-mata), registrado assim que a fase final é resolvida (Tarefa 8.5).
    /// <c>null</c> enquanto a competição não terminou.
    /// </summary>
    public ClubeParticipanteId? CampeaoCopaDoBrasil { get; internal set; }

    /// <summary>
    /// Clube campeão da Libertadores (classificado final da última fase de
    /// mata-mata), registrado assim que a fase final é resolvida (Tarefa 8.5).
    /// <c>null</c> enquanto a competição não terminou.
    /// </summary>
    public ClubeParticipanteId? CampeaoLibertadores { get; internal set; }

    /// <summary>
    /// Recordes de temporada acumulados partida a partida durante a execução
    /// do loop (Tarefa 9.1): atualizados por
    /// <see cref="SeasonLoopOrquestrador.ExecutarTemporadaCompleta"/> via
    /// <see cref="SeasonRecords.RegistrarPartida"/> — a acumulação incremental
    /// (maior goleada, sequências, artilheiro parcial) é inteiramente delegada
    /// à estrutura da Sprint 6, nunca reprocessada do zero (RF-20, RN-09).
    /// Mesmo padrão de <see cref="CampeaoCopaDoBrasil"/>/
    /// <see cref="CampeaoLibertadores"/>: somente leitura para consumidores,
    /// mutável apenas pela orquestração do loop.
    /// </summary>
    public SeasonRecords Records { get; internal set; } = SeasonRecords.Inicial();

    private readonly Dictionary<FaseId, List<ConfrontoMataMata>> _confrontosMataMataCopaDoBrasil = new();
    private readonly Dictionary<FaseId, List<ConfrontoMataMata>> _confrontosMataMataLibertadores = new();

    /// <summary>
    /// Correção pós-Sprint 8 (Bug Finder): todos os <see cref="ConfrontoMataMata"/>
    /// já criados durante a execução do mata-mata da Copa do Brasil, agrupados
    /// por <see cref="Fase"/> — estado de orquestração que precisa sobreviver a
    /// um save/load no meio do torneio (RN-22), por isso agora é propriedade
    /// deste tipo em vez de variável local de <c>SeasonLoopOrquestrador</c>.
    /// </summary>
    public IReadOnlyDictionary<FaseId, IReadOnlyList<ConfrontoMataMata>> ConfrontosMataMataCopaDoBrasil =>
        _confrontosMataMataCopaDoBrasil.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ConfrontoMataMata>)kv.Value);

    /// <summary>Mesmo propósito de <see cref="ConfrontosMataMataCopaDoBrasil"/>, para a fase eliminatória da Libertadores.</summary>
    public IReadOnlyDictionary<FaseId, IReadOnlyList<ConfrontoMataMata>> ConfrontosMataMataLibertadores =>
        _confrontosMataMataLibertadores.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ConfrontoMataMata>)kv.Value);

    /// <summary>
    /// Obtém (criando se necessário) a lista mutável de <see cref="ConfrontoMataMata"/>
    /// da fase informada, dentro da Copa do Brasil — usado por
    /// <c>SeasonLoopOrquestrador</c> para registrar cada confronto assim que
    /// sua partida "normal" é resolvida.
    /// </summary>
    internal List<ConfrontoMataMata> ObterOuCriarConfrontosMataMataCopaDoBrasil(FaseId faseId) =>
        ObterOuCriarLista(_confrontosMataMataCopaDoBrasil, faseId);

    /// <summary>Mesmo propósito de <see cref="ObterOuCriarConfrontosMataMataCopaDoBrasil"/>, para a Libertadores.</summary>
    internal List<ConfrontoMataMata> ObterOuCriarConfrontosMataMataLibertadores(FaseId faseId) =>
        ObterOuCriarLista(_confrontosMataMataLibertadores, faseId);

    private static List<ConfrontoMataMata> ObterOuCriarLista(
        Dictionary<FaseId, List<ConfrontoMataMata>> dicionario, FaseId faseId)
    {
        if (!dicionario.TryGetValue(faseId, out var lista))
        {
            lista = new List<ConfrontoMataMata>();
            dicionario[faseId] = lista;
        }

        return lista;
    }

    internal SeasonCalendario(
        Fase brasileirao,
        IReadOnlyList<Fase> fasesCopaDoBrasil,
        CalendarioLibertadores calendarioLibertadores)
    {
        ArgumentNullException.ThrowIfNull(brasileirao);
        ArgumentNullException.ThrowIfNull(fasesCopaDoBrasil);
        ArgumentNullException.ThrowIfNull(calendarioLibertadores);

        Brasileirao = brasileirao;
        ClassificacaoBrasileirao = new ClassificacaoFase(brasileirao.Id);

        _fasesCopaDoBrasil = fasesCopaDoBrasil.ToList();

        LibertadoresGrupos = calendarioLibertadores.FaseDeGrupos;
        GruposLibertadores = calendarioLibertadores.Grupos;
        ClassificacaoLibertadoresGrupos = new ClassificacaoFase(calendarioLibertadores.FaseDeGrupos.Id);
        _fasesMataMataLibertadores = calendarioLibertadores.FasesMataMata.ToList();
    }

    /// <summary>
    /// <c>true</c> quando a competição do Brasileirão já teve todas as suas
    /// rodadas executadas.
    /// </summary>
    public bool BrasileiraoConcluido => BrasileiraoCursor >= Brasileirao.Rodadas.Count;

    /// <summary>
    /// <c>true</c> quando a Copa do Brasil já resolveu todas as suas fases de
    /// mata-mata (inclusive a Final).
    /// </summary>
    public bool CopaDoBrasilConcluida => FaseCopaDoBrasilAtualIndice >= _fasesCopaDoBrasil.Count;

    /// <summary>
    /// <c>true</c> quando a Libertadores já resolveu a fase de grupos e todas
    /// as fases de mata-mata subsequentes (ou não possui mata-mata a resolver).
    /// </summary>
    public bool LibertadoresConcluida =>
        LibertadoresGruposResolvidos
        && (_fasesMataMataLibertadores.Count == 0 || FaseMataMataLibertadoresAtualIndice >= _fasesMataMataLibertadores.Count);

    /// <summary>
    /// <c>true</c> quando os três torneios já foram inteiramente resolvidos —
    /// condição para <see cref="Temporada.Encerrar"/> ser chamado (Tarefa 8.4).
    /// </summary>
    public bool TemporadaCompleta => BrasileiraoConcluido && CopaDoBrasilConcluida && LibertadoresConcluida;

    // ──────────────────────────────
    // Correção pós-Sprint 8 (Bug Finder) — reconstrução a partir de um save
    // (Persistence.SeasonLoadResult): monta um SeasonCalendario inteiramente a
    // partir das Fases genéricas já reconstruídas por SeasonLoadService (que
    // preservam Id/Rodadas/Confrontos exatamente como salvos), da
    // classificação já reconstruída e dos cursores/ConfrontosMataMata do
    // CalendarioOrquestracaoSnapshot — nunca regenerando o calendário via os
    // geradores da Sprint 7 (que produziriam novos FaseId/ConfrontoId,
    // divergentes dos referenciados pelo restante do save).
    // ──────────────────────────────

    /// <summary>
    /// Reconstrói um <see cref="SeasonCalendario"/> a partir do estado
    /// carregado de um save (<see cref="Persistence.SeasonLoadResult"/>),
    /// retomando exatamente os cursores/fases/classificações/confrontos de
    /// mata-mata (incluindo <see cref="ConfrontoMataMata.ClassificadoPorDesempate"/>,
    /// RN-22) em que a temporada foi salva.
    /// </summary>
    /// <param name="fases">
    /// Todas as fases da temporada (<see cref="Persistence.SeasonLoadResult.Fases"/>) —
    /// identificadas por competição via <see cref="Fase.CompetitionConfig"/>.<c>Nome</c>.
    /// </param>
    /// <param name="classificacoes"><see cref="Persistence.SeasonLoadResult.Classificacoes"/>.</param>
    /// <param name="confrontosMataMata"><see cref="Persistence.SeasonLoadResult.ConfrontosMataMata"/>.</param>
    /// <param name="orquestracao">
    /// <see cref="Persistence.SeasonLoadResult.Orquestracao"/> — nunca <c>null</c>
    /// para um save produzido a partir de um <see cref="SeasonCalendario"/>
    /// (ver <see cref="ParaOrquestracaoSnapshot"/>).
    /// </param>
    /// <param name="nomeBrasileirao">Nome da competição do Brasileirão (<c>TorneiosParticipantes.ConfigBrasileirao.Nome</c>).</param>
    /// <param name="nomeCopaDoBrasil">Nome da competição da Copa do Brasil.</param>
    /// <param name="nomeLibertadores">Nome da competição da Libertadores.</param>
    /// <param name="records">
    /// Correção pós-Sprint 9 (Bug Finder BF9-12): estado de
    /// <see cref="SeasonRecords"/> (recordes de temporada) restaurado do save
    /// (ver <see cref="Stats.SeasonRecords.Restaurar"/>). Quando <c>null</c>
    /// (padrão — preserva o comportamento das chamadas existentes), o
    /// calendário recomeça com <see cref="SeasonRecords.Inicial"/>.
    /// </param>
    public static SeasonCalendario ReconstruirDeSnapshot(
        IReadOnlyList<Fase> fases,
        IReadOnlyList<ClassificacaoFase> classificacoes,
        IReadOnlyList<ConfrontoMataMata> confrontosMataMata,
        CalendarioOrquestracaoSnapshot orquestracao,
        string nomeBrasileirao,
        string nomeCopaDoBrasil,
        string nomeLibertadores,
        SeasonRecords? records = null)
    {
        ArgumentNullException.ThrowIfNull(fases);
        ArgumentNullException.ThrowIfNull(classificacoes);
        ArgumentNullException.ThrowIfNull(confrontosMataMata);
        ArgumentNullException.ThrowIfNull(orquestracao);

        var brasileirao = fases.Single(f => f.CompetitionConfig.Nome == nomeBrasileirao);
        var fasesCopaDoBrasil = fases
            .Where(f => f.CompetitionConfig.Nome == nomeCopaDoBrasil)
            .OrderBy(f => f.Indice)
            .ToList();
        var fasesLibertadores = fases
            .Where(f => f.CompetitionConfig.Nome == nomeLibertadores)
            .OrderBy(f => f.Indice)
            .ToList();

        var faseDeGrupos = fasesLibertadores.First(f => f.Indice == 0);
        var fasesMataMataLibertadores = fasesLibertadores.Where(f => f.Indice > 0).ToList();

        var calendarioLibertadores = new CalendarioLibertadores(
            faseDeGrupos, orquestracao.GruposLibertadores, fasesMataMataLibertadores);

        var calendario = new SeasonCalendario(brasileirao, fasesCopaDoBrasil, calendarioLibertadores);
        calendario.Records = records ?? SeasonRecords.Inicial();

        var classificacaoBrasileirao = classificacoes.FirstOrDefault(c => c.FaseId == brasileirao.Id);
        if (classificacaoBrasileirao is not null)
        {
            SemearClassificacao(calendario.ClassificacaoBrasileirao, classificacaoBrasileirao);
        }

        var classificacaoLibertadoresGrupos = classificacoes.FirstOrDefault(c => c.FaseId == faseDeGrupos.Id);
        if (classificacaoLibertadoresGrupos is not null)
        {
            SemearClassificacao(calendario.ClassificacaoLibertadoresGrupos, classificacaoLibertadoresGrupos);
        }

        calendario.BrasileiraoCursor = orquestracao.BrasileiraoCursor;
        calendario.FaseCopaDoBrasilAtualIndice = orquestracao.FaseCopaDoBrasilAtualIndice;
        calendario.CopaDoBrasilCursor = orquestracao.CopaDoBrasilCursor;
        calendario.LibertadoresGruposCursor = orquestracao.LibertadoresGruposCursor;
        calendario.LibertadoresGruposResolvidos = orquestracao.LibertadoresGruposResolvidos;
        calendario.FaseMataMataLibertadoresAtualIndice = orquestracao.FaseMataMataLibertadoresAtualIndice;
        calendario.LibertadoresMataMataCursor = orquestracao.LibertadoresMataMataCursor;
        calendario.CampeaoCopaDoBrasil = orquestracao.CampeaoCopaDoBrasil;
        calendario.CampeaoLibertadores = orquestracao.CampeaoLibertadores;

        var idsFasesCopaDoBrasil = fasesCopaDoBrasil.Select(f => f.Id).ToHashSet();

        foreach (var confronto in confrontosMataMata)
        {
            var destino = idsFasesCopaDoBrasil.Contains(confronto.FaseId)
                ? calendario._confrontosMataMataCopaDoBrasil
                : calendario._confrontosMataMataLibertadores;

            ObterOuCriarLista(destino, confronto.FaseId).Add(confronto);
        }

        return calendario;
    }

    /// <summary>
    /// Todas as fases dos três torneios, na forma esperada por
    /// <see cref="Persistence.SeasonSaveService.Salvar"/> — inverso de
    /// <see cref="ReconstruirDeSnapshot"/>.
    /// </summary>
    public IReadOnlyList<Fase> ObterTodasAsFases() =>
        new[] { Brasileirao }
            .Concat(_fasesCopaDoBrasil)
            .Concat(new[] { LibertadoresGrupos })
            .Concat(_fasesMataMataLibertadores)
            .ToList();

    /// <summary>
    /// Todos os <see cref="ConfrontoMataMata"/> (Copa do Brasil + Libertadores),
    /// na forma esperada por <see cref="Persistence.SeasonSaveService.Salvar"/>.
    /// </summary>
    public IReadOnlyList<ConfrontoMataMata> ObterTodosOsConfrontosMataMata() =>
        _confrontosMataMataCopaDoBrasil.Values
            .SelectMany(lista => lista)
            .Concat(_confrontosMataMataLibertadores.Values.SelectMany(lista => lista))
            .ToList();

    /// <summary>
    /// Estado de orquestração/cursores deste calendário, na forma esperada
    /// por <see cref="Persistence.SeasonSaveService.Salvar"/> — inverso da
    /// parte de cursores de <see cref="ReconstruirDeSnapshot"/>.
    /// </summary>
    public CalendarioOrquestracaoSnapshot ParaOrquestracaoSnapshot() =>
        new(
            BrasileiraoCursor,
            FaseCopaDoBrasilAtualIndice,
            CopaDoBrasilCursor,
            LibertadoresGruposCursor,
            LibertadoresGruposResolvidos,
            FaseMataMataLibertadoresAtualIndice,
            LibertadoresMataMataCursor,
            CampeaoCopaDoBrasil,
            CampeaoLibertadores,
            GruposLibertadores);

    /// <summary>
    /// Copia os valores de <see cref="Classificacao"/> já computados em
    /// <paramref name="origem"/> (tipicamente reconstruído por
    /// <c>SeasonLoadService</c> a partir do save) para dentro de
    /// <paramref name="destino"/> (recém-criado, vazio, pelo construtor deste
    /// tipo). Via reflexão sobre o campo interno <c>_calculator</c> de
    /// <see cref="ClassificacaoFase"/> — mesmo padrão já estabelecido em
    /// <c>Persistence.SeasonLoadService.ReconstruirClassificacaoFase</c>, pois
    /// <see cref="ClassificacaoFase"/> não expõe nenhum ponto de extensão
    /// público para semear uma classificação já calculada (apenas
    /// <see cref="ClassificacaoFase.RegistrarConfrontoEncerrado"/>, que exige
    /// um <c>MatchResult</c> por gol, o que recalcular do zero a partir do
    /// save evitaria desnecessariamente refazer).
    /// </summary>
    private static void SemearClassificacao(ClassificacaoFase destino, ClassificacaoFase origem)
    {
        var calculatorField = typeof(ClassificacaoFase).GetField("_calculator", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("ClassificacaoFase não possui o campo interno '_calculator' esperado.");
        var calculatorDestino = calculatorField.GetValue(destino)
            ?? throw new InvalidOperationException("O campo interno '_calculator' de ClassificacaoFase (destino) está nulo.");

        var classificacoesField = calculatorDestino.GetType().GetField("_classificacoes", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("ClassificacaoCalculator não possui o campo interno '_classificacoes' esperado.");
        var dicionarioDestino = (Dictionary<ClubeParticipanteId, Classificacao>)(classificacoesField.GetValue(calculatorDestino)
            ?? throw new InvalidOperationException("O campo interno '_classificacoes' de ClassificacaoCalculator (destino) está nulo."));

        foreach (var (clubeId, classificacao) in origem.Classificacoes)
        {
            dicionarioDestino[clubeId] = classificacao;
        }
    }
}
