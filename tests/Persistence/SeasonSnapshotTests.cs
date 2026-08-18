using System.Reflection;
using System.Text.Json;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Persistence;
using FutSimulator.Persistence.JsonConverters;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Persistence;

/// <summary>
/// Testes da Tarefa 8.7 (Sprint 8): modelo de dados de <see cref="SeasonSnapshot"/>
/// e <see cref="SchemaVersion"/>. Cobre os dois critérios de aceite centrais:
/// (1) nenhum tipo alcançável a partir de <see cref="SeasonSnapshot"/> é
/// <c>internal</c> do <c>MatchEngine</c> ou é <c>MatchState</c>/<c>BallState</c>/
/// <c>PlayerStates</c> (RN-06, ADR-003); (2) serialização/desserialização de
/// um snapshot de fixture produz um objeto estruturalmente idêntico ao
/// original (round-trip via <c>System.Text.Json</c>).
/// </summary>
/// <remarks>
/// A comparação de round-trip é feita campo a campo, nunca via
/// <c>Assert.Equal</c> no <see cref="SeasonSnapshot"/> inteiro — L9
/// (<c>docs/governance/lessons.md</c>) documenta que a igualdade gerada pelo
/// compilador para <c>record</c>/<c>record struct</c> delega campos de
/// coleção (<c>List</c>/array/<c>IReadOnlyDictionary</c>) para a igualdade
/// por referência do tipo subjacente, não por valor — vários records deste
/// snapshot (<see cref="ClubeParticipanteSnapshot.Elenco"/>,
/// <see cref="FaseSnapshot.Rodadas"/>, <see cref="TeamIdentitySnapshot.FuncoesIndividuais"/>,
/// etc.) têm propriedades desse tipo, e após um round-trip de JSON a
/// instância da coleção é sempre nova (nunca a mesma referência), o que
/// tornaria um <c>Assert.Equal</c> ingênuo no objeto composto inteiro
/// incorretamente falso-negativo (ou falso-positivo, a depender do caminho
/// de comparação usado internamente pelo xUnit).
/// </remarks>
public class SeasonSnapshotTests
{
    private static readonly Assembly PersistenceAssembly = typeof(SeasonSnapshot).Assembly;
    private static readonly Assembly MatchEngineAssembly = typeof(FutSimulator.MatchEngine.EventoDePartida).Assembly;

    private static JsonSerializerOptions CriarOpcoesJson()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new GuidIdJsonConverterFactory());
        return options;
    }

    // ──────────────────────────────
    // Critério de aceite: RN-06/ADR-003 — nenhum tipo internal do
    // MatchEngine (nem MatchState/BallState/PlayerStates) é alcançável a
    // partir de qualquer tipo público de Persistence.
    // ──────────────────────────────

    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    private static void AssertNenhumTipoPublicoExpoeTiposProibidos(Assembly assembly, HashSet<Type> tiposProibidos)
    {
        var tiposPublicos = assembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(metodo.ReturnType, tiposProibidos);
                foreach (var parametro in metodo.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }

            foreach (var construtor in tipoPublico.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                foreach (var parametro in construtor.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }

            foreach (var propriedade in tipoPublico.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(propriedade.PropertyType, tiposProibidos);
            }

            foreach (var campo in tipoPublico.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertTipoNaoContemTipoProibido(campo.FieldType, tiposProibidos);
            }
        }
    }

    private static void AssertTipoNaoContemTipoProibido(Type tipo, HashSet<Type> tiposProibidos)
    {
        Assert.DoesNotContain(tipo, tiposProibidos);

        if (tipo.IsArray)
        {
            var tipoElemento = tipo.GetElementType();
            if (tipoElemento is not null)
            {
                AssertTipoNaoContemTipoProibido(tipoElemento, tiposProibidos);
            }
        }

        if (tipo.IsGenericType)
        {
            foreach (var argumentoGenerico in tipo.GetGenericArguments())
            {
                AssertTipoNaoContemTipoProibido(argumentoGenerico, tiposProibidos);
            }
        }

        if (typeof(Delegate).IsAssignableFrom(tipo))
        {
            var metodoInvoke = tipo.GetMethod("Invoke");
            if (metodoInvoke is not null)
            {
                AssertTipoNaoContemTipoProibido(metodoInvoke.ReturnType, tiposProibidos);
                foreach (var parametro in metodoInvoke.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }
        }
    }

    [Fact]
    public void Persistence_NenhumTipoPublicoReferenciaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(PersistenceAssembly, tiposInternos);
    }

    [Fact]
    public void Persistence_NaoReferenciaMatchStateBallStatePlayerStates()
    {
        var nomesProibidos = new[] { "MatchState", "BallState", "PlayerStates" };
        var tiposProibidos = nomesProibidos
            .Select(nome => MatchEngineAssembly.GetType($"FutSimulator.MatchEngine.{nome}"))
            .Where(t => t is not null)
            .Select(t => t!)
            .ToHashSet();

        Assert.NotEmpty(tiposProibidos); // Controle negativo: confirma que os tipos existem no MatchEngine.

        AssertNenhumTipoPublicoExpoeTiposProibidos(PersistenceAssembly, tiposProibidos);
    }

    /// <summary>
    /// Controle adicional, mais forte que os testes de reflexão acima:
    /// o assembly <c>Persistence</c> não declara nem sequer uma referência
    /// de projeto para o assembly <c>MatchEngine</c> — não há como um tipo
    /// do <c>MatchEngine</c> aparecer em qualquer assinatura pública futura
    /// sem que essa referência exista.
    /// </summary>
    [Fact]
    public void Persistence_NaoReferenciaOAssemblyDoMatchEngine()
    {
        var nomesReferenciados = PersistenceAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain(MatchEngineAssembly.GetName().Name, nomesReferenciados);
    }

    // ──────────────────────────────
    // Critério de aceite: round-trip de serialização/desserialização.
    // ──────────────────────────────

    private static SeasonSnapshot CriarSnapshotDeFixture()
    {
        var atributosTecnicos = new AtributosTecnicos(70, 72, 65, 60, 58, 55);
        var atributosFisicos = new AtributosFisicos(75, 70, 80, 68);
        var atributosMentais = new AtributosMentais(66, 64, 55, 60);

        var jogador1 = new Jogador(
            JogadorId.New(), "Jogador Um", 24, "Brasil", Posicao.CentroAvante,
            new[] { Posicao.PontaDireita }, atributosTecnicos, atributosFisicos, atributosMentais, ClubeId.New());
        var jogador2 = new Jogador(
            JogadorId.New(), "Jogador Dois", 27, "Argentina", Posicao.Goleiro,
            Array.Empty<Posicao>(), atributosTecnicos, atributosFisicos, atributosMentais, ClubeId.New());

        var clube = new Clube(
            ClubeId.New(), "Clube de Teste", "Brasil", "CDT", "Vermelho e Branco",
            EstadioId.New(), new[] { "Brasileirao" });

        var clubeParticipanteId = ClubeParticipanteId.New();

        var teamIdentity = new TeamIdentitySnapshot(
            VisaoTatica.Ofensiva,
            new Dictionary<int, FuncaoIndividual> { [9] = FuncaoIndividual.Falso9, [7] = FuncaoIndividual.PontaAberto },
            Pressao: 70,
            LinhaDefensiva: 55,
            Amplitude: 60,
            Ritmo: 65,
            Construcao: Construcao.Curta,
            Transicao: Transicao.Rapida);

        var escalacao = new EscalacaoSnapshot(
            Titulares: Enumerable.Range(0, 11).Select(_ => JogadorId.New()).ToList(),
            Reservas: Enumerable.Range(0, 9).Select(_ => JogadorId.New()).ToList(),
            Capitao: jogador1.Id,
            CobradorPenalti: jogador1.Id,
            CobradorFaltas: null,
            CobradorEscanteios: null);

        var clubeSnapshot = new ClubeParticipanteSnapshot(
            clubeParticipanteId, clube, "4-3-3", new[] { jogador1, jogador2 }, teamIdentity, escalacao);

        var faseId = FaseId.New();
        var competitionConfig = new CompetitionConfig(
            "Brasileirao", FormatoCompeticao.PontosCorridos, NumeroRodadas: 38, NumeroParticipantes: 20,
            CriteriosDesempate: new[] { "Pontos", "SaldoDeGols" },
            KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
            ClassificadosPorFase: 0);

        var confrontoEncerrado = new ConfrontoSnapshot(
            ConfrontoId.New(), clubeParticipanteId, ClubeParticipanteId.New(), "Brasileirao", faseId,
            RodadaIndice: 0, GolsMandante: 2, GolsVisitante: 1, Status: StatusConfronto.Encerrado);

        var confrontoAgendado = new ConfrontoSnapshot(
            ConfrontoId.New(), ClubeParticipanteId.New(), ClubeParticipanteId.New(), "Brasileirao", faseId,
            RodadaIndice: 1, GolsMandante: null, GolsVisitante: null, Status: StatusConfronto.Agendado);

        var rodada = new RodadaSnapshot(RodadaId.New(), Indice: 0, new[] { confrontoEncerrado });
        var rodadaSeguinte = new RodadaSnapshot(RodadaId.New(), Indice: 1, new[] { confrontoAgendado });

        var fase = new FaseSnapshot(faseId, "Turno Unico", competitionConfig, Indice: 0, new[] { rodada, rodadaSeguinte });

        var classificacao = new ClassificacaoSnapshot(
            clubeParticipanteId, Pontos: 3, Vitorias: 1, Empates: 0, Derrotas: 0, GolsPro: 2, GolsContra: 1);
        var classificacaoFase = new ClassificacaoFaseSnapshot(faseId, new[] { classificacao });

        var estatisticaJogador = new EstatisticaJogadorSnapshot(
            jogador1.Id, Gols: 1, Assistencias: 0, CartoesAmarelos: 0, CartoesVermelhos: 0,
            FaltasCometidas: 0, FaltasSofridas: 0, MinutosJogados: 90);
        var estatisticaClube = new EstatisticaClubeSnapshot(
            clubeParticipanteId, GolsPro: 1, GolsContra: 0, Finalizacoes: 0, Escanteios: 0, Faltas: 0,
            PosseTicksAcumulados: 0, PosseAproximadaPercentual: 55.5);

        var temporada = new TemporadaSnapshot(TemporadaId.New(), Seed: 12345UL, SeasonState.EmAndamento, DateTime.UtcNow);

        // BF9-12 (pós-Sprint 9): o snapshot passou a persistir o log acumulado
        // (EventosAcumulados) e os recordes de temporada (Records). A fixture
        // agora inclui um exemplo de cada para o round-trip exercitá-los.
        var eventoDePartidaSnapshot = new EventoDePartidaSnapshot(
            TimestampTick: 45000L,
            Tipo: "Gol",
            AutorId: jogador1.Id,
            AlvoId: null,
            ClubeId: clubeParticipanteId,
            MatchId: 4242UL,
            PosX: 98.5,
            PosY: 34.0,
            Descricao: "Gol de fixture.",
            Metadata: new Dictionary<string, string> { ["tipo"] = "penalti_disputa" });

        var recordsSnapshot = new SeasonRecordsSnapshot(
            MaiorGoleadaDiferenca: 2,
            MaiorGoleadaVencedorId: clubeParticipanteId,
            MaiorGoleadaPerdedorId: ClubeParticipanteId.New(),
            MaiorGoleadaGolsVencedor: 3,
            MaiorGoleadaGolsPerdedor: 1,
            MaiorSequenciaVitoriasClubeId: clubeParticipanteId,
            MaiorSequenciaVitorias: 2,
            MaiorSequenciaInvencibilidadeClubeId: clubeParticipanteId,
            MaiorSequenciaInvencibilidade: 3,
            ArtilheiroParcialId: jogador1.Id,
            ArtilheiroParcialGols: 2,
            SequenciasVitoriasEmAndamento: new[] { new SequenciaClubeSnapshot(clubeParticipanteId, 1) },
            SequenciasInvencibilidadeEmAndamento: new[] { new SequenciaClubeSnapshot(clubeParticipanteId, 2) },
            GolsPorJogador: new[] { new GolsJogadorSnapshot(jogador1.Id, 2) });

        return new SeasonSnapshot(
            SchemaVersion: SchemaVersion.Atual,
            Temporada: temporada,
            Clubes: new[] { clubeSnapshot },
            Fases: new[] { fase },
            Classificacoes: new[] { classificacaoFase },
            EstatisticasJogadores: new[] { estatisticaJogador },
            EstatisticasClubes: new[] { estatisticaClube },
            ConfrontosMataMata: Array.Empty<ConfrontoMataMataSnapshot>(),
            Orquestracao: null,
            EventosAcumulados: new[] { eventoDePartidaSnapshot },
            Records: recordsSnapshot);
    }

    [Fact]
    public void SeasonSnapshot_RoundTripJson_ProduzObjetoEstruturalmenteIdentico()
    {
        var original = CriarSnapshotDeFixture();
        var options = CriarOpcoesJson();

        var json = JsonSerializer.Serialize(original, options);
        var reconstituido = JsonSerializer.Deserialize<SeasonSnapshot>(json, options);

        Assert.NotNull(reconstituido);
        AssertSnapshotsEstruturalmenteIguais(original, reconstituido!);
    }

    [Fact]
    public void SeasonSnapshot_SchemaVersion_GravadoNoTopoDoDocumento()
    {
        var original = CriarSnapshotDeFixture();
        var options = CriarOpcoesJson();

        var json = JsonSerializer.Serialize(original, options);
        using var documento = JsonDocument.Parse(json);

        Assert.True(documento.RootElement.TryGetProperty(nameof(SeasonSnapshot.SchemaVersion), out var schemaVersionElement));
        Assert.Equal(SchemaVersion.Atual, schemaVersionElement.GetInt32());
    }

    [Fact]
    public void SeasonSnapshot_IdsFortementeTipados_SerializadosComoStringSimples()
    {
        var original = CriarSnapshotDeFixture();
        var options = CriarOpcoesJson();

        var json = JsonSerializer.Serialize(original, options);
        using var documento = JsonDocument.Parse(json);

        var temporadaElement = documento.RootElement.GetProperty(nameof(SeasonSnapshot.Temporada));
        var idElement = temporadaElement.GetProperty(nameof(TemporadaSnapshot.Id));

        // Sem o GuidIdJsonConverterFactory, o Id apareceria como objeto
        // aninhado ({"Value":"..."}); com o conversor, é uma string simples.
        Assert.Equal(JsonValueKind.String, idElement.ValueKind);
        Assert.True(Guid.TryParse(idElement.GetString(), out _));
    }

    // ──────────────────────────────
    // Comparação estrutural campo a campo (L9) — nunca Assert.Equal no
    // SeasonSnapshot inteiro.
    // ──────────────────────────────

    private static void AssertSnapshotsEstruturalmenteIguais(SeasonSnapshot esperado, SeasonSnapshot atual)
    {
        Assert.Equal(esperado.SchemaVersion, atual.SchemaVersion);
        Assert.Equal(esperado.Temporada, atual.Temporada); // TemporadaSnapshot não tem campos de coleção — Equals de record é seguro aqui.

        Assert.Equal(esperado.Clubes.Count, atual.Clubes.Count);
        for (int i = 0; i < esperado.Clubes.Count; i++)
        {
            AssertClubesIguais(esperado.Clubes[i], atual.Clubes[i]);
        }

        Assert.Equal(esperado.Fases.Count, atual.Fases.Count);
        for (int i = 0; i < esperado.Fases.Count; i++)
        {
            AssertFasesIguais(esperado.Fases[i], atual.Fases[i]);
        }

        Assert.Equal(esperado.Classificacoes.Count, atual.Classificacoes.Count);
        for (int i = 0; i < esperado.Classificacoes.Count; i++)
        {
            Assert.Equal(esperado.Classificacoes[i].FaseId, atual.Classificacoes[i].FaseId);
            Assert.Equal(esperado.Classificacoes[i].Classificacoes, atual.Classificacoes[i].Classificacoes);
        }

        Assert.Equal(esperado.EstatisticasJogadores, atual.EstatisticasJogadores);
        Assert.Equal(esperado.EstatisticasClubes, atual.EstatisticasClubes);

        // BF9-12 (pós-Sprint 9): comparação campo a campo dos novos campos,
        // pois (1) EventoDePartidaSnapshot contém dicionário Metadata (igualdade
        // de record é por referência) e (2) SeasonRecordsSnapshot contém listas
        // (idem — record equality não desce nos elementos).
        AssertEventosAcumuladosIguais(esperado.EventosAcumulados, atual.EventosAcumulados);
        AssertRecordsIguais(esperado.Records, atual.Records);
    }

    private static void AssertEventosAcumuladosIguais(
        IReadOnlyList<EventoDePartidaSnapshot> esperado,
        IReadOnlyList<EventoDePartidaSnapshot> atual)
    {
        Assert.Equal(esperado.Count, atual.Count);
        for (int i = 0; i < esperado.Count; i++)
        {
            Assert.Equal(esperado[i].TimestampTick, atual[i].TimestampTick);
            Assert.Equal(esperado[i].Tipo, atual[i].Tipo);
            Assert.Equal(esperado[i].AutorId, atual[i].AutorId);
            Assert.Equal(esperado[i].AlvoId, atual[i].AlvoId);
            Assert.Equal(esperado[i].ClubeId, atual[i].ClubeId);
            Assert.Equal(esperado[i].MatchId, atual[i].MatchId);
            Assert.Equal(esperado[i].PosX, atual[i].PosX);
            Assert.Equal(esperado[i].PosY, atual[i].PosY);
            Assert.Equal(esperado[i].Descricao, atual[i].Descricao);

            // Dicionário é comparado chave a chave (igualdade de referência
            // no record); valores são strings (ToString() no save).
            var esperadoMetadata = esperado[i].Metadata ?? new Dictionary<string, string>();
            var atualMetadata = atual[i].Metadata ?? new Dictionary<string, string>();
            Assert.Equal(esperadoMetadata.Count, atualMetadata.Count);
            foreach (var (chave, valor) in esperadoMetadata)
            {
                Assert.True(atualMetadata.TryGetValue(chave, out var valorAtual), $"Metadata não contém chave '{chave}'.");
                Assert.Equal(valor, valorAtual);
            }
        }
    }

    private static void AssertRecordsIguais(SeasonRecordsSnapshot? esperado, SeasonRecordsSnapshot? atual)
    {
        Assert.Equal(esperado is null, atual is null);
        if (esperado is null || atual is null)
            return;

        Assert.Equal(esperado.MaiorGoleadaDiferenca, atual.MaiorGoleadaDiferenca);
        Assert.Equal(esperado.MaiorGoleadaVencedorId, atual.MaiorGoleadaVencedorId);
        Assert.Equal(esperado.MaiorGoleadaPerdedorId, atual.MaiorGoleadaPerdedorId);
        Assert.Equal(esperado.MaiorGoleadaGolsVencedor, atual.MaiorGoleadaGolsVencedor);
        Assert.Equal(esperado.MaiorGoleadaGolsPerdedor, atual.MaiorGoleadaGolsPerdedor);
        Assert.Equal(esperado.MaiorSequenciaVitoriasClubeId, atual.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(esperado.MaiorSequenciaVitorias, atual.MaiorSequenciaVitorias);
        Assert.Equal(esperado.MaiorSequenciaInvencibilidadeClubeId, atual.MaiorSequenciaInvencibilidadeClubeId);
        Assert.Equal(esperado.MaiorSequenciaInvencibilidade, atual.MaiorSequenciaInvencibilidade);
        Assert.Equal(esperado.ArtilheiroParcialId, atual.ArtilheiroParcialId);
        Assert.Equal(esperado.ArtilheiroParcialGols, atual.ArtilheiroParcialGols);

        // Overload IEnumerable do xUnit compara elemento a elemento por valor
        // (SequenciaClubeSnapshot/GolsJogadorSnapshot são records sem coleções
        // internas — Equals por valor é seguro aqui).
        Assert.Equal(esperado.SequenciasVitoriasEmAndamento, atual.SequenciasVitoriasEmAndamento);
        Assert.Equal(esperado.SequenciasInvencibilidadeEmAndamento, atual.SequenciasInvencibilidadeEmAndamento);
        Assert.Equal(esperado.GolsPorJogador, atual.GolsPorJogador);
    }

    private static void AssertClubesIguais(ClubeParticipanteSnapshot esperado, ClubeParticipanteSnapshot atual)
    {
        Assert.Equal(esperado.Id, atual.Id);
        AssertClubeMundoIgual(esperado.Clube, atual.Clube);
        Assert.Equal(esperado.FormacaoNome, atual.FormacaoNome);

        Assert.Equal(esperado.Elenco.Count, atual.Elenco.Count);
        for (int i = 0; i < esperado.Elenco.Count; i++)
        {
            AssertJogadorIgual(esperado.Elenco[i], atual.Elenco[i]);
        }

        Assert.Equal(esperado.TeamIdentity?.VisaoTatica, atual.TeamIdentity?.VisaoTatica);
        Assert.Equal(esperado.TeamIdentity?.Pressao, atual.TeamIdentity?.Pressao);
        Assert.Equal(esperado.TeamIdentity?.LinhaDefensiva, atual.TeamIdentity?.LinhaDefensiva);
        Assert.Equal(esperado.TeamIdentity?.Amplitude, atual.TeamIdentity?.Amplitude);
        Assert.Equal(esperado.TeamIdentity?.Ritmo, atual.TeamIdentity?.Ritmo);
        Assert.Equal(esperado.TeamIdentity?.Construcao, atual.TeamIdentity?.Construcao);
        Assert.Equal(esperado.TeamIdentity?.Transicao, atual.TeamIdentity?.Transicao);
        Assert.Equal(
            esperado.TeamIdentity?.FuncoesIndividuais ?? new Dictionary<int, FuncaoIndividual>(),
            atual.TeamIdentity?.FuncoesIndividuais ?? new Dictionary<int, FuncaoIndividual>());

        Assert.Equal(esperado.Escalacao?.Titulares, atual.Escalacao?.Titulares);
        Assert.Equal(esperado.Escalacao?.Reservas, atual.Escalacao?.Reservas);
        Assert.Equal(esperado.Escalacao?.Capitao, atual.Escalacao?.Capitao);
        Assert.Equal(esperado.Escalacao?.CobradorPenalti, atual.Escalacao?.CobradorPenalti);
        Assert.Equal(esperado.Escalacao?.CobradorFaltas, atual.Escalacao?.CobradorFaltas);
        Assert.Equal(esperado.Escalacao?.CobradorEscanteios, atual.Escalacao?.CobradorEscanteios);
    }

    /// <summary>
    /// Compara dois <see cref="Clube"/> campo a campo — <c>Competicoes</c> é
    /// <c>IReadOnlyList&lt;string&gt;</c> e, após o round-trip de JSON, deixa
    /// de ser o mesmo tipo concreto de coleção (array vs. <c>List&lt;string&gt;</c>),
    /// o que faria um <c>Assert.Equal</c> no <see cref="Clube"/> inteiro
    /// (record gerado pelo compilador) falhar por igualdade de referência da
    /// coleção mesmo com o mesmo conteúdo (mesma classe de problema do L9).
    /// </summary>
    private static void AssertClubeMundoIgual(Clube esperado, Clube atual)
    {
        Assert.Equal(esperado.Id, atual.Id);
        Assert.Equal(esperado.Nome, atual.Nome);
        Assert.Equal(esperado.Pais, atual.Pais);
        Assert.Equal(esperado.Sigla, atual.Sigla);
        Assert.Equal(esperado.Cores, atual.Cores);
        Assert.Equal(esperado.EstadioId, atual.EstadioId);
        Assert.Equal(esperado.Competicoes, atual.Competicoes);
    }

    /// <summary>
    /// Compara dois <see cref="Jogador"/> campo a campo pelo mesmo motivo de
    /// <see cref="AssertClubeMundoIgual"/> — <c>PosicoesSecundarias</c> é uma
    /// coleção que muda de tipo concreto após o round-trip de JSON.
    /// </summary>
    private static void AssertJogadorIgual(Jogador esperado, Jogador atual)
    {
        Assert.Equal(esperado.Id, atual.Id);
        Assert.Equal(esperado.Nome, atual.Nome);
        Assert.Equal(esperado.Idade, atual.Idade);
        Assert.Equal(esperado.Nacionalidade, atual.Nacionalidade);
        Assert.Equal(esperado.PosicaoPrincipal, atual.PosicaoPrincipal);
        Assert.Equal(esperado.PosicoesSecundarias, atual.PosicoesSecundarias);
        Assert.Equal(esperado.Tecnicos, atual.Tecnicos);
        Assert.Equal(esperado.Fisicos, atual.Fisicos);
        Assert.Equal(esperado.Mentais, atual.Mentais);
        Assert.Equal(esperado.ClubeOrigem, atual.ClubeOrigem);
    }

    private static void AssertFasesIguais(FaseSnapshot esperado, FaseSnapshot atual)
    {
        Assert.Equal(esperado.Id, atual.Id);
        Assert.Equal(esperado.Nome, atual.Nome);
        Assert.Equal(esperado.Indice, atual.Indice);
        Assert.Equal(esperado.CompetitionConfig.Nome, atual.CompetitionConfig.Nome);
        Assert.Equal(esperado.CompetitionConfig.Formato, atual.CompetitionConfig.Formato);
        Assert.Equal(esperado.CompetitionConfig.NumeroRodadas, atual.CompetitionConfig.NumeroRodadas);
        Assert.Equal(esperado.CompetitionConfig.NumeroParticipantes, atual.CompetitionConfig.NumeroParticipantes);
        Assert.Equal(esperado.CompetitionConfig.CriteriosDesempate, atual.CompetitionConfig.CriteriosDesempate);
        Assert.Equal(esperado.CompetitionConfig.KnockoutRules, atual.CompetitionConfig.KnockoutRules);
        Assert.Equal(esperado.CompetitionConfig.ClassificadosPorFase, atual.CompetitionConfig.ClassificadosPorFase);

        Assert.Equal(esperado.Rodadas.Count, atual.Rodadas.Count);
        for (int i = 0; i < esperado.Rodadas.Count; i++)
        {
            AssertRodadasIguais(esperado.Rodadas[i], atual.Rodadas[i]);
        }
    }

    private static void AssertRodadasIguais(RodadaSnapshot esperado, RodadaSnapshot atual)
    {
        Assert.Equal(esperado.Id, atual.Id);
        Assert.Equal(esperado.Indice, atual.Indice);
        Assert.Equal(esperado.Confrontos.Count, atual.Confrontos.Count);

        for (int i = 0; i < esperado.Confrontos.Count; i++)
        {
            Assert.Equal(esperado.Confrontos[i], atual.Confrontos[i]);
        }
    }
}
