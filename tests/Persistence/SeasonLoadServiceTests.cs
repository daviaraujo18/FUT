using System.Text.Json;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Persistence;

/// <summary>
/// Testes da Tarefa 8.9 (Sprint 8): <see cref="SeasonLoadService"/> —
/// desserialização de um save (Tarefa 8.8) e reconstrução exata do estado de
/// domínio (RF-24, RF-25, NFR-08, NFR-09). Cobre os critérios de aceite:
/// round-trip completo save → load produz `Temporada`/`ClubeParticipante`s/
/// calendário/classificações estruturalmente idênticos ao estado original;
/// `schemaVersion` incompatível lança exceção explícita e legível; estado
/// reconstruído permite identificar corretamente rodadas já encerradas vs.
/// pendentes.
/// </summary>
public class SeasonLoadServiceTests
{
    private static (Clube clube, Formacao formacao) CriarClubeMundo(string nome)
    {
        var clube = new Clube(
            ClubeId.New(), nome, "Brasil", nome[..Math.Min(3, nome.Length)].ToUpperInvariant(),
            "Verde e Branco", EstadioId.New(), new[] { "Brasileirao" });

        var formacaoResult = Formacao.Criar("4-3-3");
        Assert.True(formacaoResult.IsSuccess);

        return (clube, formacaoResult.Value);
    }

    private static IReadOnlyList<Jogador> CriarElencoDe20(ClubeId clubeOrigem)
    {
        var atributosTecnicos = new AtributosTecnicos(70, 72, 65, 60, 58, 55);
        var atributosFisicos = new AtributosFisicos(75, 70, 80, 68);
        var atributosMentais = new AtributosMentais(66, 64, 55, 60);

        return Enumerable.Range(0, 20)
            .Select(i => new Jogador(
                JogadorId.New(), $"Jogador {i}", 24, "Brasil",
                i == 0 ? Posicao.Goleiro : Posicao.CentroAvante,
                Array.Empty<Posicao>(), atributosTecnicos, atributosFisicos, atributosMentais, clubeOrigem))
            .ToList();
    }

    private static ClubeParticipante CriarClubeParticipanteCompleto(string nome)
    {
        var (clube, formacao) = CriarClubeMundo(nome);
        var clubeParticipante = new ClubeParticipante(clube, formacao);

        var elenco = CriarElencoDe20(clube.Id);
        var preencherResult = clubeParticipante.PreencherElenco(elenco);
        Assert.True(preencherResult.IsSuccess);

        clubeParticipante.TeamIdentity = TeamIdentity.Criar(
            VisaoTatica.Ofensiva, pressao: 70, linhaDefensiva: 55, amplitude: 60, ritmo: 65,
            construcao: Construcao.Curta, transicao: Transicao.Rapida,
            funcoesIndividuais: new Dictionary<int, FuncaoIndividual> { [9] = FuncaoIndividual.Falso9 });

        var titulares = elenco.Take(11).Select(j => j.Id).ToArray();
        var reservas = elenco.Skip(11).Take(9).Select(j => j.Id).ToArray();
        var escalacaoResult = Escalacao.Criar(titulares, reservas, titulares[0]);
        Assert.True(escalacaoResult.IsSuccess);
        clubeParticipante.Escalacao = escalacaoResult.Value;

        return clubeParticipante;
    }

    private static (Temporada temporada, List<ClubeParticipante> clubes, List<Fase> fases, List<ClassificacaoFase> classificacoes) CriarFixturePadrao()
    {
        var temporada = new Temporada(seed: 999UL);
        var avancarResult = temporada.AvancarParaEmAndamento();
        Assert.True(avancarResult.IsSuccess);

        var mandante = CriarClubeParticipanteCompleto("Clube Mandante");
        var visitante = CriarClubeParticipanteCompleto("Clube Visitante");
        var clubes = new List<ClubeParticipante> { mandante, visitante };

        var competitionConfig = new CompetitionConfig(
            "Brasileirao", FormatoCompeticao.PontosCorridos, NumeroRodadas: 2, NumeroParticipantes: 2,
            CriteriosDesempate: new[] { "Pontos", "SaldoDeGols" },
            KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
            ClassificadosPorFase: 0);

        var faseId = FaseId.New();
        var fase = new Fase(faseId, "Turno Unico", competitionConfig, indice: 0);

        // Rodada 0: confronto já encerrado (2x1).
        var confrontoEncerrado = new Confronto(
            ConfrontoId.New(), mandante.Id, visitante.Id, "Brasileirao", faseId, rodadaIndice: 0);
        confrontoEncerrado.IniciarPartida();
        var resultado = new MatchResult(
            new Score(2, 1), Array.Empty<EventoDePartida>(), MotivoEncerramento.TempoNormal, 0, TimeSpan.Zero);
        confrontoEncerrado.RegistrarResultado(resultado);
        var rodada0 = new Rodada(RodadaId.New(), indice: 0, new[] { confrontoEncerrado });
        fase.AdicionarRodada(rodada0);

        // Rodada 1: confronto ainda agendado (pendente) — não deve ser
        // re-simulado nem pulado ao retomar o loop após o load.
        var confrontoAgendado = new Confronto(
            ConfrontoId.New(), visitante.Id, mandante.Id, "Brasileirao", faseId, rodadaIndice: 1);
        var rodada1 = new Rodada(RodadaId.New(), indice: 1, new[] { confrontoAgendado });
        fase.AdicionarRodada(rodada1);

        var classificacaoFase = new ClassificacaoFase(faseId);
        classificacaoFase.RegistrarConfrontoEncerrado(confrontoEncerrado, resultado);

        return (temporada, clubes, new List<Fase> { fase }, new List<ClassificacaoFase> { classificacaoFase });
    }

    private static IReadOnlyDictionary<JogadorId, EstatisticaJogador> CriarEstatisticasJogadores(ClubeParticipante clube)
    {
        var jogador = clube.Elenco[0];
        return new Dictionary<JogadorId, EstatisticaJogador>
        {
            [jogador.Id] = new EstatisticaJogador(jogador.Id, gols: 1, assistencias: 0, cartoesAmarelos: 1, minutosJogados: 90),
        };
    }

    private static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> CriarEstatisticasClubes(ClubeParticipante clube)
    {
        return new Dictionary<ClubeParticipanteId, EstatisticaClube>
        {
            [clube.Id] = new EstatisticaClube(clube.Id, golsPro: 2, golsContra: 1, finalizacoes: 10, escanteios: 3, faltas: 5,
                posseTicksAcumulados: 1000, posseAproximadaPercentual: 55.5),
        };
    }

    private static string SalvarFixtureEmArquivoTemporario(
        Temporada temporada, List<ClubeParticipante> clubes, List<Fase> fases, List<ClassificacaoFase> classificacoes)
    {
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_load_{Guid.NewGuid():N}.json");
        SeasonSaveService.Salvar(
            temporada, clubes, fases, classificacoes,
            CriarEstatisticasJogadores(clubes[0]), CriarEstatisticasClubes(clubes[0]), caminho,
            eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null);
        return caminho;
    }

    [Fact]
    public void Carregar_SaveDeFixture_ReconstroiTemporadaComMesmoIdSeedEstado()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var resultado = SeasonLoadService.Carregar(caminho);

            Assert.Equal(temporada.Id, resultado.Temporada.Id);
            Assert.Equal(temporada.Seed, resultado.Temporada.Seed);
            Assert.Equal(temporada.Estado, resultado.Temporada.Estado);
            Assert.Equal(temporada.DataDeCriacao, resultado.Temporada.DataDeCriacao);
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_SaveDeFixture_ReconstroiClubesComMesmoIdElencoTeamIdentityEscalacao()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var resultado = SeasonLoadService.Carregar(caminho);

            Assert.Equal(clubes.Count, resultado.Clubes.Count);

            foreach (var original in clubes)
            {
                var reconstruido = resultado.Clubes.Single(c => c.Id == original.Id);

                Assert.Equal(original.Clube.Nome, reconstruido.Clube.Nome);
                Assert.Equal(original.Formacao.Nome, reconstruido.Formacao.Nome);

                Assert.Equal(original.Elenco.Count, reconstruido.Elenco.Count);
                Assert.Equal(original.Elenco.Select(j => j.Id).OrderBy(id => id.Value), reconstruido.Elenco.Select(j => j.Id).OrderBy(id => id.Value));

                Assert.NotNull(reconstruido.TeamIdentity);
                Assert.Equal(original.TeamIdentity!.Value.VisaoTatica, reconstruido.TeamIdentity!.Value.VisaoTatica);
                Assert.Equal(original.TeamIdentity.Value.Pressao, reconstruido.TeamIdentity.Value.Pressao);
                Assert.Equal(original.TeamIdentity.Value.FuncoesIndividuais, reconstruido.TeamIdentity.Value.FuncoesIndividuais);

                Assert.NotNull(reconstruido.Escalacao);
                Assert.Equal(original.Escalacao!.Value.Titulares, reconstruido.Escalacao!.Value.Titulares);
                Assert.Equal(original.Escalacao.Value.Reservas, reconstruido.Escalacao.Value.Reservas);
                Assert.Equal(original.Escalacao.Value.Capitao, reconstruido.Escalacao.Value.Capitao);
            }
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_SaveDeFixture_ReconstroiCalendarioComRodadaEncerradaEPendenteDistinguiveis()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var resultado = SeasonLoadService.Carregar(caminho);

            Assert.Single(resultado.Fases);
            var fase = resultado.Fases[0];
            Assert.Equal(fases[0].Id, fase.Id);
            Assert.Equal(2, fase.Rodadas.Count);

            var rodada0 = fase.Rodadas.Single(r => r.Indice == 0);
            var confronto0 = Assert.Single(rodada0.Confrontos);
            Assert.Equal(StatusConfronto.Encerrado, confronto0.Status);
            Assert.NotNull(confronto0.Placar);
            Assert.Equal(2, confronto0.Placar!.Value.Mandante);
            Assert.Equal(1, confronto0.Placar.Value.Visitante);

            var rodada1 = fase.Rodadas.Single(r => r.Indice == 1);
            var confronto1 = Assert.Single(rodada1.Confrontos);
            Assert.Equal(StatusConfronto.Agendado, confronto1.Status);
            Assert.Null(confronto1.Placar);
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_SaveDeFixture_ReconstroiClassificacaoComValoresIdenticos()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var resultado = SeasonLoadService.Carregar(caminho);

            Assert.Single(resultado.Classificacoes);
            var classificacaoOriginal = classificacoes[0].Classificacoes[clubes[0].Id];
            var classificacaoReconstruida = resultado.Classificacoes[0].Classificacoes[clubes[0].Id];

            Assert.Equal(classificacaoOriginal.Pontos, classificacaoReconstruida.Pontos);
            Assert.Equal(classificacaoOriginal.Vitorias, classificacaoReconstruida.Vitorias);
            Assert.Equal(classificacaoOriginal.Empates, classificacaoReconstruida.Empates);
            Assert.Equal(classificacaoOriginal.Derrotas, classificacaoReconstruida.Derrotas);
            Assert.Equal(classificacaoOriginal.GolsPro, classificacaoReconstruida.GolsPro);
            Assert.Equal(classificacaoOriginal.GolsContra, classificacaoReconstruida.GolsContra);
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_SaveDeFixture_ReconstroiEstatisticasIdenticas()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var resultado = SeasonLoadService.Carregar(caminho);

            var jogadorId = clubes[0].Elenco[0].Id;
            Assert.True(resultado.EstatisticasJogadores.ContainsKey(jogadorId));
            Assert.Equal(1, resultado.EstatisticasJogadores[jogadorId].Gols);
            Assert.Equal(90, resultado.EstatisticasJogadores[jogadorId].MinutosJogados);

            var clubeId = clubes[0].Id;
            Assert.True(resultado.EstatisticasClubes.ContainsKey(clubeId));
            Assert.Equal(2, resultado.EstatisticasClubes[clubeId].GolsPro);
            Assert.Equal(55.5, resultado.EstatisticasClubes[clubeId].PosseAproximadaPercentual);
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_SchemaVersionIncompativel_LancaInvalidOperationExceptionExplicita()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = SalvarFixtureEmArquivoTemporario(temporada, clubes, fases, classificacoes);

        try
        {
            var conteudoOriginal = File.ReadAllText(caminho);
            using var documento = JsonDocument.Parse(conteudoOriginal);
            var raiz = documento.RootElement;

            // Reescreve o arquivo com um schemaVersion incompatível (999),
            // preservando o restante do documento.
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteNumber("SchemaVersion", 999);
                foreach (var propriedade in raiz.EnumerateObject())
                {
                    if (propriedade.NameEquals(nameof(SeasonSnapshot.SchemaVersion)))
                    {
                        continue;
                    }
                    propriedade.WriteTo(writer);
                }
                writer.WriteEndObject();
            }

            File.WriteAllBytes(caminho, stream.ToArray());

            var excecao = Assert.Throws<InvalidOperationException>(() => SeasonLoadService.Carregar(caminho));
            Assert.Contains("incompat", excecao.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("999", excecao.Message);
        }
        finally
        {
            File.Delete(caminho);
        }
    }

    [Fact]
    public void Carregar_CaminhoVazio_LancaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SeasonLoadService.Carregar("   "));
    }

    [Fact]
    public void Carregar_ArquivoInexistente_LancaFileNotFoundException()
    {
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_load_inexistente_{Guid.NewGuid():N}.json");
        Assert.Throws<FileNotFoundException>(() => SeasonLoadService.Carregar(caminho));
    }
}
