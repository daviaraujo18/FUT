using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftLogTests
{
    private static Clube CriarClube(string id, string nome = "Clube")
    {
        return new Clube(
            ClubeId.From(id),
            nome,
            "Brasil",
            "XXX",
            "#FFF",
            EstadioId.From($"estadio_{id}"),
            new List<string> { "Brasileirao" }
        );
    }

    private static Jogador CriarJogador(string id, string nome, Posicao posicao)
    {
        return new Jogador(
            JogadorId.From(id),
            nome,
            25,
            "Brasil",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("origem")
        );
    }

    private static ClubeParticipante CriarParticipante(Clube clube)
    {
        return new ClubeParticipante(clube, Formacao.Criar("4-4-2").Value);
    }

    private static DraftLogEntry CriarEntryExemplo()
    {
        var clube = CriarClube("logClube", "Log Clube");
        var participante = CriarParticipante(clube);

        var candidatos = new List<Jogador>
        {
            CriarJogador("j1", "Jogador 1", Posicao.Goleiro),
            CriarJogador("j2", "Jogador 2", Posicao.Goleiro),
            CriarJogador("j3", "Jogador 3", Posicao.Goleiro),
            CriarJogador("j4", "Jogador 4", Posicao.Goleiro),
            CriarJogador("j5", "Jogador 5", Posicao.Goleiro),
        };

        var escolhido = candidatos[0];
        var rejeitados = candidatos.Skip(1).ToList().AsReadOnly();

        return new DraftLogEntry(
            participante.Id,
            0,
            Posicao.Goleiro,
            candidatos.AsReadOnly(),
            escolhido,
            rejeitados
        );
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void LogEntry_Criada_ExpoePropriedades()
    {
        var clube = CriarClube("logProp", "Prop Clube");
        var participante = CriarParticipante(clube);

        var candidatos = new List<Jogador>
        {
            CriarJogador("j10", "Jogador 10", Posicao.Goleiro),
            CriarJogador("j11", "Jogador 11", Posicao.Goleiro),
            CriarJogador("j12", "Jogador 12", Posicao.Goleiro),
            CriarJogador("j13", "Jogador 13", Posicao.Goleiro),
            CriarJogador("j14", "Jogador 14", Posicao.Goleiro),
        };

        var escolhido = candidatos[2];
        var rejeitados = candidatos.Where(j => j.Id != escolhido.Id).ToList().AsReadOnly();

        var entry = new DraftLogEntry(
            participante.Id,
            3,
            Posicao.Goleiro,
            candidatos.AsReadOnly(),
            escolhido,
            rejeitados
        );

        Assert.Equal(participante.Id, entry.ClubeId);
        Assert.Equal(3, entry.SlotIndex);
        Assert.Equal(Posicao.Goleiro, entry.Posicao);
        Assert.Equal(5, entry.Candidatos.Count);
        Assert.Equal(escolhido.Id, entry.Escolhido.Id);
        Assert.Equal(4, entry.Rejeitados.Count);
        Assert.DoesNotContain(entry.Rejeitados, j => j.Id == escolhido.Id);
    }

    [Fact]
    public void DraftLog_CriadoComSeed_ExpoeSeed()
    {
        var log = new DraftLog(42);

        Assert.Equal(42ul, log.Seed);
    }

    [Fact]
    public void DraftLog_CriadoComSeed_EntriesVazio()
    {
        var log = new DraftLog(99);

        Assert.Empty(log.Entries);
        Assert.False(log.IsCompleted);
        Assert.Equal(99ul, log.Seed);
    }

    [Fact]
    public void DraftLog_AddEntry_AdicionaComSucesso()
    {
        var log = new DraftLog(42);
        var entry = CriarEntryExemplo();

        var result = log.AddEntry(entry);

        Assert.True(result.IsSuccess);
        Assert.Single(log.Entries);
        Assert.Equal(entry, log.Entries[0]);
    }

    [Fact]
    public void DraftLog_AddEntry_LogCompleto_RetornaFailure()
    {
        var log = new DraftLog(42);
        var entry = CriarEntryExemplo();

        log.Complete();
        var result = log.AddEntry(entry);

        Assert.True(result.IsFailure);
        Assert.Equal("DRAFT_LOG_COMPLETED", result.Error.Code);
    }

    [Fact]
    public void DraftLog_Complete_LogJaCompleto_RetornaFailure()
    {
        var log = new DraftLog(42);

        log.Complete();
        var result = log.Complete();

        Assert.True(result.IsFailure);
        Assert.Equal("ALREADY_COMPLETED", result.Error.Code);
    }

    [Fact]
    public void DraftLog_Complete_MudaEstado()
    {
        var log = new DraftLog(42);

        Assert.False(log.IsCompleted);

        var result = log.Complete();

        Assert.True(result.IsSuccess);
        Assert.True(log.IsCompleted);
    }

    [Fact]
    public void DraftLog_Entries_ImutavelExternamente()
    {
        var log = new DraftLog(42);
        log.AddEntry(CriarEntryExemplo());

        var entries = log.Entries;

        // Tentar modificar a lista exposta deve lançar NotSupportedException
        Assert.Throws<NotSupportedException>(() =>
        {
            if (entries is IList<DraftLogEntry> list)
                list.Clear();
        });
    }

    [Fact]
    public void DraftLog_MesmaEntry_MesmoLog_Determinismo()
    {
        var log1 = new DraftLog(42);
        var log2 = new DraftLog(42);

        var entry = CriarEntryExemplo();

        log1.AddEntry(entry);
        log2.AddEntry(entry);

        Assert.Equal(log1.Entries.Count, log2.Entries.Count);
        Assert.Equal(log1.Entries[0], log2.Entries[0]);
    }

    [Fact]
    public void DraftLog_MultiplasEntries_MantemOrdem()
    {
        var log = new DraftLog(42);
        var clube = CriarClube("ordClube", "Ordem Clube");
        var participante = CriarParticipante(clube);

        var entry1 = CriarEntryExemplo();

        var candidatos2 = new List<Jogador>
        {
            CriarJogador("j20", "Jogador 20", Posicao.Zagueiro),
            CriarJogador("j21", "Jogador 21", Posicao.Zagueiro),
            CriarJogador("j22", "Jogador 22", Posicao.Zagueiro),
            CriarJogador("j23", "Jogador 23", Posicao.Zagueiro),
            CriarJogador("j24", "Jogador 24", Posicao.Zagueiro),
        };

        var entry2 = new DraftLogEntry(
            participante.Id,
            1,
            Posicao.Zagueiro,
            candidatos2.AsReadOnly(),
            candidatos2[0],
            candidatos2.Skip(1).ToList().AsReadOnly()
        );

        log.AddEntry(entry1);
        log.AddEntry(entry2);

        Assert.Equal(2, log.Entries.Count);
        Assert.Equal(entry1, log.Entries[0]);
        Assert.Equal(entry2, log.Entries[1]);
    }
}
