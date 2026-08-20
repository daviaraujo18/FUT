using System.Reflection;
using System.Text.Json;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Persistence.JsonConverters;
using FutSimulator.Season;
using FutSimulator.Stats;

namespace FutSimulator.Persistence;

/// <summary>
/// Estado completo de uma temporada reconstruído a partir de um
/// <see cref="SeasonSnapshot"/> carregado do disco (<see cref="SeasonLoadService.Carregar"/>),
/// no mesmo formato dos parâmetros aceitos por <see cref="SeasonSaveService.Salvar"/>
/// — permite retomar o <c>SeasonLoopOrquestrador</c> exatamente de onde parou.
/// </summary>
public sealed record SeasonLoadResult(
    Temporada Temporada,
    IReadOnlyList<ClubeParticipante> Clubes,
    IReadOnlyList<Fase> Fases,
    IReadOnlyList<ClassificacaoFase> Classificacoes,
    IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadores,
    IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> EstatisticasClubes,
    IReadOnlyList<ConfrontoMataMata> ConfrontosMataMata,
    CalendarioOrquestracaoSnapshot? Orquestracao,
    IReadOnlyList<EventoDePartidaSnapshot> EventosAcumulados,
    SeasonRecordsSnapshot? Records);

/// <summary>
/// Carrega um arquivo de save JSON (<see cref="SeasonSnapshot"/>) e reconstrói
/// o estado completo de domínio necessário para retomar a temporada
/// exatamente no ponto em que foi salva — entre partidas (RF-24, RF-25,
/// NFR-08, NFR-09, ADR-003).
/// </summary>
/// <remarks>
/// <para>
/// <b>Reconstrução exata via reflexão controlada:</b> vários tipos de domínio
/// (<see cref="Temporada"/>, <see cref="ClubeParticipante"/>) atribuem sua
/// identidade (<c>Id</c>) apenas internamente no construtor, sem nenhum ponto
/// de extensão público para reidratar uma identidade previamente existente —
/// nenhuma lógica de negócio precisa mudar para viabilizar isso, mas a
/// reconstrução exata (RF-25) exige preservar esses <c>Id</c>s (referenciados
/// por outras entidades do snapshot, ex.: <see cref="Confronto.MandanteId"/>).
/// Da mesma forma, <see cref="Confronto.Status"/>/<see cref="Confronto.Placar"/>
/// só podem ser preenchidos publicamente através de
/// <see cref="Confronto.RegistrarResultado"/>, que exige um
/// <c>MatchEngine.MatchResult</c> — um tipo que <c>Persistence</c>
/// deliberadamente nunca referencia (RN-06/ADR-003, mesma decisão já tomada
/// na Tarefa 8.8 para <c>SeasonSaveService.ObterPlacar</c>). Por isso, este
/// serviço define/atribui esses campos <c>private set</c>/somente-construtor
/// diretamente via reflexão sobre o campo de apoio (<c>DefinirCampoPrivado</c>),
/// mesmo padrão de reflexão já estabelecido no projeto — nunca contorna
/// nenhuma validação de negócio real (todas as invariantes desses tipos já
/// foram garantidas quando o estado original foi criado, antes do save).
/// </para>
/// <para>
/// Já <see cref="Formacao"/>, <see cref="TeamIdentity"/> e <see cref="Escalacao"/>
/// são reconstruídos através das próprias factories públicas
/// (<c>Criar</c>) — reaplicando as mesmas validações de invariante já
/// satisfeitas quando o estado original foi criado (Sprint 3), sem
/// reflexão. <see cref="Fase"/>, <see cref="Rodada"/> e <see cref="Confronto"/>
/// aceitam seu <c>Id</c> diretamente no construtor público, também sem
/// reflexão. <see cref="Classificacao"/>/<see cref="EstatisticaJogador"/>/
/// <see cref="EstatisticaClube"/> têm construtor público direto.
/// </para>
/// <para>
/// A classificação de cada fase (<see cref="ClassificacaoFase"/>) é
/// reidratada diretamente a partir dos valores já computados no snapshot
/// (<see cref="ClassificacaoSnapshot"/>), nunca recalculada a partir de
/// <c>MatchResult</c>s reconstruídos — os valores gravados no save já são a
/// fonte de verdade (evita depender de novo de tipos do <c>MatchEngine</c>
/// para popular o calculador interno de <see cref="ClassificacaoFase"/>,
/// também via reflexão sobre seus campos privados).
/// </para>
/// </remarks>
public static class SeasonLoadService
{
    private static readonly JsonSerializerOptions Options = CriarOpcoesJson();

    private static JsonSerializerOptions CriarOpcoesJson()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new GuidIdJsonConverterFactory());
        return options;
    }

    /// <summary>
    /// Lê o arquivo JSON em <paramref name="caminho"/>, valida a
    /// <c>schemaVersion</c> contra <see cref="SchemaVersion.Atual"/> (fail-fast
    /// explícito antes de qualquer tentativa de desserialização completa) e
    /// reconstrói o estado de domínio completo.
    /// </summary>
    /// <exception cref="ArgumentException">Caminho vazio/whitespace.</exception>
    /// <exception cref="FileNotFoundException">Arquivo inexistente.</exception>
    /// <exception cref="InvalidOperationException">
    /// Lançada com mensagem explícita quando a <c>schemaVersion</c> do
    /// arquivo é incompatível com <see cref="SchemaVersion.Atual"/> (RF-24),
    /// quando algum dado do snapshot viola uma invariante de negócio ainda
    /// válida (ex.: nome de formação desconhecido, escalação inválida), ou
    /// quando o conteúdo do arquivo não é sequer um JSON sintaticamente
    /// válido (save corrompido/truncado — <see cref="JsonException"/>
    /// original preservada em <see cref="Exception.InnerException"/>,
    /// correção pós-Bug-Finder do <c>bug_report_iteration_10_bug_finder_v3.md</c>)
    /// — nunca uma exceção genérica de desserialização propagada crua.
    /// </exception>
    public static SeasonLoadResult Carregar(string caminho)
    {
        if (string.IsNullOrWhiteSpace(caminho))
        {
            throw new ArgumentException("Caminho de load não pode ser vazio.", nameof(caminho));
        }

        if (!File.Exists(caminho))
        {
            throw new FileNotFoundException($"Arquivo de save não encontrado: '{caminho}'.", caminho);
        }

        var json = File.ReadAllText(caminho);

        GarantirSchemaVersionCompativel(json, caminho);

        var snapshot = JsonSerializer.Deserialize<SeasonSnapshot>(json, Options)
            ?? throw new InvalidOperationException($"Falha ao desserializar o save '{caminho}': conteúdo JSON resultou em snapshot nulo.");

        var temporada = ReconstruirTemporada(snapshot.Temporada);
        var clubes = snapshot.Clubes.Select(ReconstruirClubeParticipante).ToList();
        var fases = snapshot.Fases.Select(ReconstruirFase).ToList();
        var classificacoes = snapshot.Classificacoes.Select(ReconstruirClassificacaoFase).ToList();
        var estatisticasJogadores = snapshot.EstatisticasJogadores.ToDictionary(e => e.JogadorId, ReconstruirEstatisticaJogador);
        var estatisticasClubes = snapshot.EstatisticasClubes.ToDictionary(e => e.ClubeId, ReconstruirEstatisticaClube);

        var confrontosPorId = fases
            .SelectMany(f => f.Rodadas)
            .SelectMany(r => r.Confrontos)
            .ToDictionary(c => c.Id);
        var confrontosMataMata = snapshot.ConfrontosMataMata
            .Select(s => ReconstruirConfrontoMataMata(s, confrontosPorId))
            .ToList();

        return new SeasonLoadResult(
            temporada, clubes, fases, classificacoes, estatisticasJogadores, estatisticasClubes,
            confrontosMataMata, snapshot.Orquestracao, snapshot.EventosAcumulados, snapshot.Records);
    }

    // ──────────────────────────────
    // Reconstrução de ConfrontoMataMata (correção pós-Sprint 8, Bug Finder) —
    // inteiramente via API pública (construtor, RegistrarJogoDeVolta,
    // RegistrarClassificadoPorDesempate), nenhuma reflexão necessária: os
    // Confrontos de ida/volta já foram reconstruídos como parte de
    // ReconstruirFase/ReconstruirRodada/ReconstruirConfronto acima, e são
    // localizados aqui por Id.
    // ──────────────────────────────

    private static ConfrontoMataMata ReconstruirConfrontoMataMata(
        ConfrontoMataMataSnapshot snapshot, IReadOnlyDictionary<ConfrontoId, Confronto> confrontosPorId)
    {
        var jogo1 = ObterConfrontoReconstruido(confrontosPorId, snapshot.Jogo1Id);
        var confrontoMataMata = new ConfrontoMataMata(snapshot.FaseId, jogo1, snapshot.JogoUnico);

        if (snapshot.Jogo2Id is { } jogo2Id)
        {
            var jogo2 = ObterConfrontoReconstruido(confrontosPorId, jogo2Id);
            confrontoMataMata.RegistrarJogoDeVolta(jogo2);
        }

        if (snapshot.ClassificadoPorDesempate is { } classificado)
        {
            confrontoMataMata.RegistrarClassificadoPorDesempate(classificado);
        }

        return confrontoMataMata;
    }

    private static Confronto ObterConfrontoReconstruido(
        IReadOnlyDictionary<ConfrontoId, Confronto> confrontosPorId, ConfrontoId id)
    {
        if (!confrontosPorId.TryGetValue(id, out var confronto))
        {
            throw new InvalidOperationException(
                $"Save inconsistente: o confronto {id.Value} referenciado por um ConfrontoMataMataSnapshot " +
                "não foi encontrado entre os confrontos reconstruídos a partir de 'Fases'.");
        }

        return confronto;
    }

    /// <summary>
    /// Fail-fast explícito (RF-24): inspeciona apenas o campo <c>schemaVersion</c>
    /// do topo do documento via <see cref="JsonDocument"/>, sem acionar a
    /// desserialização completa (tipada) do <see cref="SeasonSnapshot"/> —
    /// se a versão for incompatível, o erro é claro e específico, não uma
    /// falha obscura de desserialização de um schema desconhecido.
    /// </summary>
    /// <remarks>
    /// Correção pós-Bug-Finder (Bug 1, <c>bug_report_iteration_10_bug_finder_v3.md</c>):
    /// <see cref="JsonDocument.Parse(string, JsonDocumentOptions)"/> lança
    /// <see cref="JsonException"/> quando o conteúdo do arquivo não é JSON
    /// sintaticamente válido (arquivo corrompido/truncado/editado à mão) —
    /// tipo que <see cref="Program"/> não capturava, resultando em stack
    /// trace crua + <c>SIGABRT</c> no processo real. Convertemos aqui para
    /// <see cref="InvalidOperationException"/> (já tratada como erro de
    /// domínio esperável por todo o restante deste método e já capturada
    /// pelo <c>try/catch</c> de <c>Program.Main</c>), preservando a exceção
    /// original em <see cref="Exception.InnerException"/>.
    /// </remarks>
    private static void GarantirSchemaVersionCompativel(string json, string caminho)
    {
        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Save '{caminho}' inválido: conteúdo não é um JSON sintaticamente válido ({ex.Message}).", ex);
        }

        using var _ = documento;

        if (!documento.RootElement.TryGetProperty(nameof(SeasonSnapshot.SchemaVersion), out var schemaVersionElement)
            && !documento.RootElement.TryGetProperty("schemaVersion", out schemaVersionElement))
        {
            throw new InvalidOperationException(
                $"Save '{caminho}' inválido: não contém o campo 'schemaVersion' no topo do documento.");
        }

        var schemaVersionDoArquivo = schemaVersionElement.GetInt32();
        if (schemaVersionDoArquivo != SchemaVersion.Atual)
        {
            throw new InvalidOperationException(
                $"Save '{caminho}' incompatível: schemaVersion do arquivo é {schemaVersionDoArquivo}, " +
                $"mas a versão suportada por esta versão do jogo é {SchemaVersion.Atual}. " +
                "Nenhuma estratégia de migração entre versões está disponível nesta sprint.");
        }
    }

    // ──────────────────────────────
    // Reconstrução de Temporada — Id/DataDeCriacao via reflexão sobre o
    // campo de apoio; Estado via a própria máquina de estados pública
    // (AvancarParaEmAndamento/Encerrar), preservando a validação real.
    // ──────────────────────────────

    private static Temporada ReconstruirTemporada(TemporadaSnapshot snapshot)
    {
        var temporada = new Temporada(snapshot.Seed);

        DefinirCampoPrivado(temporada, nameof(Temporada.Id), snapshot.Id);
        DefinirCampoPrivado(temporada, nameof(Temporada.DataDeCriacao), snapshot.DataDeCriacao);

        if (snapshot.Estado is SeasonState.EmAndamento or SeasonState.Encerrada)
        {
            var avancarResult = temporada.AvancarParaEmAndamento();
            if (avancarResult.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao reconstruir a temporada {snapshot.Id.Value}: {avancarResult.Error.Message}");
            }
        }

        if (snapshot.Estado == SeasonState.Encerrada)
        {
            var encerrarResult = temporada.Encerrar();
            if (encerrarResult.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao reconstruir a temporada {snapshot.Id.Value}: {encerrarResult.Error.Message}");
            }
        }

        return temporada;
    }

    // ──────────────────────────────
    // Reconstrução de ClubeParticipante — Id via reflexão; Elenco/TeamIdentity/
    // Escalacao via as próprias factories/métodos públicos (validação real
    // reaplicada, nenhuma lógica de negócio duplicada).
    // ──────────────────────────────

    private static ClubeParticipante ReconstruirClubeParticipante(ClubeParticipanteSnapshot snapshot)
    {
        var formacaoResult = Formacao.Criar(snapshot.FormacaoNome);
        if (formacaoResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Falha ao reconstruir o clube {snapshot.Id.Value}: formação '{snapshot.FormacaoNome}' inválida — {formacaoResult.Error.Message}");
        }

        var clube = new ClubeParticipante(snapshot.Clube, formacaoResult.Value);
        DefinirCampoPrivado(clube, nameof(ClubeParticipante.Id), snapshot.Id);

        if (snapshot.Elenco.Count > 0)
        {
            var preencherResult = clube.PreencherElenco(snapshot.Elenco);
            if (preencherResult.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao reconstruir o elenco do clube {snapshot.Id.Value}: {preencherResult.Error.Message}");
            }
        }

        if (snapshot.TeamIdentity is { } teamIdentitySnapshot)
        {
            clube.TeamIdentity = TeamIdentity.Criar(
                teamIdentitySnapshot.VisaoTatica,
                teamIdentitySnapshot.Pressao,
                teamIdentitySnapshot.LinhaDefensiva,
                teamIdentitySnapshot.Amplitude,
                teamIdentitySnapshot.Ritmo,
                teamIdentitySnapshot.Construcao,
                teamIdentitySnapshot.Transicao,
                teamIdentitySnapshot.FuncoesIndividuais);
        }

        if (snapshot.Escalacao is { } escalacaoSnapshot)
        {
            var escalacaoResult = Escalacao.Criar(
                escalacaoSnapshot.Titulares.ToArray(),
                escalacaoSnapshot.Reservas.ToArray(),
                escalacaoSnapshot.Capitao,
                escalacaoSnapshot.CobradorPenalti,
                escalacaoSnapshot.CobradorFaltas,
                escalacaoSnapshot.CobradorEscanteios);

            if (escalacaoResult.IsFailure)
            {
                throw new InvalidOperationException(
                    $"Falha ao reconstruir a escalação do clube {snapshot.Id.Value}: {escalacaoResult.Error.Message}");
            }

            clube.Escalacao = escalacaoResult.Value;
        }

        return clube;
    }

    // ──────────────────────────────
    // Reconstrução de Fase/Rodada/Confronto — Id sempre via construtor
    // público; Status/Placar de Confronto via reflexão sobre o campo de
    // apoio (nunca via Confronto.RegistrarResultado, que exigiria referenciar
    // MatchEngine.MatchResult — RN-06/ADR-003).
    // ──────────────────────────────

    private static Fase ReconstruirFase(FaseSnapshot snapshot)
    {
        var fase = new Fase(snapshot.Id, snapshot.Nome, snapshot.CompetitionConfig, snapshot.Indice);

        foreach (var rodadaSnapshot in snapshot.Rodadas)
        {
            fase.AdicionarRodada(ReconstruirRodada(rodadaSnapshot));
        }

        return fase;
    }

    private static Rodada ReconstruirRodada(RodadaSnapshot snapshot)
    {
        var confrontos = snapshot.Confrontos.Select(ReconstruirConfronto).ToList();
        return new Rodada(snapshot.Id, snapshot.Indice, confrontos);
    }

    private static Confronto ReconstruirConfronto(ConfrontoSnapshot snapshot)
    {
        var confronto = new Confronto(
            snapshot.Id, snapshot.MandanteId, snapshot.VisitanteId,
            snapshot.CompeticaoNome, snapshot.FaseId, snapshot.RodadaIndice);

        DefinirCampoPrivado(confronto, nameof(Confronto.Status), snapshot.Status);

        if (snapshot.GolsMandante.HasValue && snapshot.GolsVisitante.HasValue)
        {
            var placar = ConstruirPlacarViaReflexao(snapshot.GolsMandante.Value, snapshot.GolsVisitante.Value);
            DefinirCampoPrivado(confronto, nameof(Confronto.Placar), placar);
        }

        return confronto;
    }

    /// <summary>
    /// Constrói o valor de <see cref="Confronto.Placar"/> (tipo
    /// <c>MatchEngine.Score</c>) exclusivamente via reflexão, descobrindo o
    /// tipo em tempo de execução a partir da própria propriedade de
    /// <see cref="Confronto"/> — nunca por referência estática, que
    /// obrigaria <c>Persistence</c> a referenciar o assembly do
    /// <c>MatchEngine</c> (mesma restrição já documentada em
    /// <c>SeasonSaveService.ObterPlacar</c>, RN-06/ADR-003).
    /// </summary>
    private static object ConstruirPlacarViaReflexao(int golsMandante, int golsVisitante)
    {
        var placarProperty = typeof(Confronto).GetProperty(nameof(Confronto.Placar), BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException("Confronto não possui a propriedade pública 'Placar'.");

        var scoreType = Nullable.GetUnderlyingType(placarProperty.PropertyType)
            ?? throw new InvalidOperationException("A propriedade 'Placar' de Confronto não é um tipo Nullable<T> como esperado.");

        var construtor = scoreType.GetConstructor(new[] { typeof(int), typeof(int) })
            ?? throw new InvalidOperationException($"O tipo '{scoreType.Name}' não possui um construtor público (int, int).");

        return construtor.Invoke(new object[] { golsMandante, golsVisitante });
    }

    // ──────────────────────────────
    // Reconstrução de ClassificacaoFase — reidratada diretamente a partir
    // dos valores já computados no snapshot (nunca recalculada a partir de
    // MatchResult), via reflexão sobre o dicionário interno do calculador.
    // ──────────────────────────────

    private static ClassificacaoFase ReconstruirClassificacaoFase(ClassificacaoFaseSnapshot snapshot)
    {
        var classificacaoFase = new ClassificacaoFase(snapshot.FaseId);

        var calculatorField = typeof(ClassificacaoFase).GetField("_calculator", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("ClassificacaoFase não possui o campo interno '_calculator' esperado.");
        var calculator = calculatorField.GetValue(classificacaoFase)
            ?? throw new InvalidOperationException("O campo interno '_calculator' de ClassificacaoFase está nulo.");

        var classificacoesField = calculator.GetType().GetField("_classificacoes", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("ClassificacaoCalculator não possui o campo interno '_classificacoes' esperado.");
        var classificacoesDict = (Dictionary<ClubeParticipanteId, Classificacao>)(classificacoesField.GetValue(calculator)
            ?? throw new InvalidOperationException("O campo interno '_classificacoes' de ClassificacaoCalculator está nulo."));

        foreach (var classificacaoSnapshot in snapshot.Classificacoes)
        {
            classificacoesDict[classificacaoSnapshot.ClubeId] = new Classificacao(
                classificacaoSnapshot.ClubeId,
                classificacaoSnapshot.Pontos,
                classificacaoSnapshot.Vitorias,
                classificacaoSnapshot.Empates,
                classificacaoSnapshot.Derrotas,
                classificacaoSnapshot.GolsPro,
                classificacaoSnapshot.GolsContra);
        }

        return classificacaoFase;
    }

    // ──────────────────────────────
    // Reconstrução de estatísticas — construtor público direto, sem reflexão.
    // ──────────────────────────────

    private static EstatisticaJogador ReconstruirEstatisticaJogador(EstatisticaJogadorSnapshot snapshot) =>
        new(
            snapshot.JogadorId,
            snapshot.Gols,
            snapshot.Assistencias,
            snapshot.CartoesAmarelos,
            snapshot.CartoesVermelhos,
            snapshot.FaltasCometidas,
            snapshot.FaltasSofridas,
            snapshot.MinutosJogados);

    private static EstatisticaClube ReconstruirEstatisticaClube(EstatisticaClubeSnapshot snapshot) =>
        new(
            snapshot.ClubeId,
            snapshot.GolsPro,
            snapshot.GolsContra,
            snapshot.Finalizacoes,
            snapshot.Escanteios,
            snapshot.Faltas,
            snapshot.PosseTicksAcumulados,
            snapshot.PosseAproximadaPercentual);

    /// <summary>
    /// Tarefa 10.2 — contraparte de <see cref="SeasonSaveService.ParaSnapshotDeRecords"/>:
    /// reconstrói o estado incremental de <see cref="Stats.SeasonRecords"/> a
    /// partir de um <see cref="SeasonRecordsSnapshot"/>, via
    /// <see cref="Stats.SeasonRecords.Restaurar"/> (API pública — nenhuma
    /// reflexão necessária neste sentido, diferente do sentido save).
    /// <paramref name="snapshot"/> <c>null</c> (save sem recordes ainda, ex.:
    /// logo após o Draft) devolve <see cref="Stats.SeasonRecords.Inicial"/>.
    /// </summary>
    public static SeasonRecords ReconstruirRecords(SeasonRecordsSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return SeasonRecords.Inicial();
        }

        return SeasonRecords.Restaurar(
            snapshot.MaiorGoleadaDiferenca,
            snapshot.MaiorGoleadaVencedorId,
            snapshot.MaiorGoleadaPerdedorId,
            snapshot.MaiorGoleadaGolsVencedor,
            snapshot.MaiorGoleadaGolsPerdedor,
            snapshot.MaiorSequenciaVitoriasClubeId,
            snapshot.MaiorSequenciaVitorias,
            snapshot.MaiorSequenciaInvencibilidadeClubeId,
            snapshot.MaiorSequenciaInvencibilidade,
            snapshot.ArtilheiroParcialId,
            snapshot.ArtilheiroParcialGols,
            snapshot.SequenciasVitoriasEmAndamento.ToDictionary(s => s.ClubeId, s => s.Valor),
            snapshot.SequenciasInvencibilidadeEmAndamento.ToDictionary(s => s.ClubeId, s => s.Valor),
            snapshot.GolsPorJogador.ToDictionary(g => g.JogadorId, g => g.Gols));
    }

    /// <summary>
    /// Define o valor do campo de apoio (<c>backing field</c>) de uma
    /// propriedade auto-implementada com setter privado ou somente-construtor
    /// — mesmo padrão de reflexão já usado em <see cref="GuidIdJsonConverterFactory"/>
    /// e <c>SeasonSaveService.ObterPlacar</c>. Usado apenas para reidratar
    /// identidade/estado já validados anteriormente (nunca para contornar uma
    /// validação de negócio ainda pendente).
    /// </summary>
    private static void DefinirCampoPrivado(object alvo, string nomePropriedade, object? valor)
    {
        var campo = alvo.GetType().GetField($"<{nomePropriedade}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Não foi possível localizar o campo de apoio da propriedade '{nomePropriedade}' em '{alvo.GetType().Name}' — " +
                "o load pode estar dessincronizado da forma interna do tipo de domínio.");

        campo.SetValue(alvo, valor);
    }
}
