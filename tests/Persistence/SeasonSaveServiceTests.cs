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
/// Testes da Tarefa 8.8 (Sprint 8): <see cref="SeasonSaveService"/> — save de
/// um <see cref="SeasonSnapshot"/> montado a partir do estado corrente da
/// temporada, escrito em disco como JSON formatado. Cobre os critérios de
/// aceite: arquivo JSON válido produzido no disco; save recusado durante
/// partida em andamento (NFR-08); <c>schemaVersion</c> no topo do documento.
/// </summary>
public class SeasonSaveServiceTests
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

    private static ClubeParticipante CriarClubeParticipante(string nome)
    {
        var (clube, formacao) = CriarClubeMundo(nome);
        return new ClubeParticipante(clube, formacao);
    }

    private static (Temporada temporada, List<ClubeParticipante> clubes, List<Fase> fases, List<ClassificacaoFase> classificacoes) CriarFixturePadrao()
    {
        var temporada = new Temporada(seed: 999UL);

        var mandante = CriarClubeParticipante("Clube Mandante");
        var visitante = CriarClubeParticipante("Clube Visitante");
        var clubes = new List<ClubeParticipante> { mandante, visitante };

        var competitionConfig = new CompetitionConfig(
            "Brasileirao", FormatoCompeticao.PontosCorridos, NumeroRodadas: 1, NumeroParticipantes: 2,
            CriteriosDesempate: new[] { "Pontos", "SaldoDeGols" },
            KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
            ClassificadosPorFase: 0);

        var faseId = FaseId.New();
        var fase = new Fase(faseId, "Turno Unico", competitionConfig, indice: 0);

        var confrontoEncerrado = new Confronto(
            ConfrontoId.New(), mandante.Id, visitante.Id, "Brasileirao", faseId, rodadaIndice: 0);
        confrontoEncerrado.IniciarPartida();
        var resultado = new MatchResult(
            new Score(2, 1), Array.Empty<EventoDePartida>(), MotivoEncerramento.TempoNormal, 0, TimeSpan.Zero);
        confrontoEncerrado.RegistrarResultado(resultado);

        var rodada = new Rodada(RodadaId.New(), indice: 0, new[] { confrontoEncerrado });
        fase.AdicionarRodada(rodada);

        var classificacaoFase = new ClassificacaoFase(faseId);
        classificacaoFase.RegistrarConfrontoEncerrado(confrontoEncerrado, resultado);

        return (temporada, clubes, new List<Fase> { fase }, new List<ClassificacaoFase> { classificacaoFase });
    }

    private static IReadOnlyDictionary<JogadorId, EstatisticaJogador> EstatisticasJogadoresVazias() =>
        new Dictionary<JogadorId, EstatisticaJogador>();

    private static IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> EstatisticasClubesVazias() =>
        new Dictionary<ClubeParticipanteId, EstatisticaClube>();

    [Fact]
    public void Salvar_TemporadaDeFixture_ProduzArquivoJsonValidoNoDisco()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_{Guid.NewGuid():N}.json");

        try
        {
            SeasonSaveService.Salvar(
                temporada, clubes, fases, classificacoes,
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null);

            Assert.True(File.Exists(caminho));

            var conteudo = File.ReadAllText(caminho);
            using var documento = JsonDocument.Parse(conteudo); // Não lança se for JSON válido.

            Assert.Equal(JsonValueKind.Object, documento.RootElement.ValueKind);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    [Fact]
    public void Salvar_ConteudoContemSchemaVersionNoTopo()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_{Guid.NewGuid():N}.json");

        try
        {
            SeasonSaveService.Salvar(
                temporada, clubes, fases, classificacoes,
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null);

            var conteudo = File.ReadAllText(caminho);
            using var documento = JsonDocument.Parse(conteudo);

            Assert.True(documento.RootElement.TryGetProperty("schemaVersion", out var schemaVersionElement)
                || documento.RootElement.TryGetProperty("SchemaVersion", out schemaVersionElement));
            Assert.Equal(SchemaVersion.Atual, schemaVersionElement.GetInt32());
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    [Fact]
    public void Salvar_ArquivoEhFormatadoNaoMinificado()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_{Guid.NewGuid():N}.json");

        try
        {
            SeasonSaveService.Salvar(
                temporada, clubes, fases, classificacoes,
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null);

            var conteudo = File.ReadAllText(caminho);

            // JSON formatado (WriteIndented) contém quebras de linha; minificado não.
            Assert.Contains('\n', conteudo);
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    [Fact]
    public void Salvar_ComConfrontoEmAndamento_LancaExplicitamente()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();

        var mandante = clubes[0];
        var visitante = clubes[1];
        var faseId = FaseId.New();
        var fase = new Fase(faseId, "Turno Unico", fases[0].CompetitionConfig, indice: 0);
        var confrontoEmAndamento = new Confronto(
            ConfrontoId.New(), mandante.Id, visitante.Id, "Brasileirao", faseId, rodadaIndice: 0);
        confrontoEmAndamento.IniciarPartida();

        var rodada = new Rodada(RodadaId.New(), indice: 0, new[] { confrontoEmAndamento });
        fase.AdicionarRodada(rodada);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_{Guid.NewGuid():N}.json");

        try
        {
            var excecao = Assert.Throws<InvalidOperationException>(() =>
                SeasonSaveService.Salvar(
                    temporada, clubes, new List<Fase> { fase }, classificacoes,
                    EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho,
                    eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null));

            Assert.Contains("andamento", excecao.Message, StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(caminho));
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    [Fact]
    public void Salvar_ParametrosNulos_LancaArgumentNullException()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();
        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_{Guid.NewGuid():N}.json");

        Assert.Throws<ArgumentNullException>(() =>
            SeasonSaveService.Salvar(null!, clubes, fases, classificacoes, EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho, eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null));
        Assert.Throws<ArgumentNullException>(() =>
            SeasonSaveService.Salvar(temporada, null!, fases, classificacoes, EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho, eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null));
        Assert.Throws<ArgumentNullException>(() =>
            SeasonSaveService.Salvar(temporada, clubes, null!, classificacoes, EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho, eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null));
    }

    [Fact]
    public void Salvar_CaminhoVazio_LancaArgumentException()
    {
        var (temporada, clubes, fases, classificacoes) = CriarFixturePadrao();

        Assert.Throws<ArgumentException>(() =>
            SeasonSaveService.Salvar(
                temporada, clubes, fases, classificacoes,
                EstatisticasJogadoresVazias(), EstatisticasClubesVazias(), caminho: "   ",
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(), records: null));
    }
}
