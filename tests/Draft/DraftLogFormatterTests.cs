using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftLogFormatterTests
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
        return new ClubeParticipante(clube, new Formacao("4-4-2"));
    }

    private static DraftLogEntry CriarEntryExemplo()
    {
        var clube = CriarClube("fmtClube", "Format Clube");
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
            rejeitados,
            new DateTimeOffset(2026, 7, 23, 10, 0, 0, TimeSpan.Zero)
        );
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void Format_LogVazio_RetornaCabecalho()
    {
        var log = new DraftLog(42);
        var resultado = DraftLogFormatter.Format(log);

        Assert.Contains("Draft Log", resultado);
        Assert.Contains("Seed: 42", resultado);
        Assert.Contains("Total de escolhas: 0", resultado);
        Assert.Contains("Finalizado: False", resultado);
    }

    [Fact]
    public void Format_ComEntries_RetornaTextoFormatado()
    {
        var log = new DraftLog(42);
        log.AddEntry(CriarEntryExemplo());

        var resultado = DraftLogFormatter.Format(log);

        Assert.Contains("Seed: 42", resultado);
        Assert.Contains("Total de escolhas: 1", resultado);
        Assert.Contains("Jogador 1", resultado);
        Assert.Contains("Goleiro", resultado);
    }

    [Fact]
    public void FormatEntry_RetornaStringLegivel()
    {
        var entry = CriarEntryExemplo();

        var resultado = DraftLogFormatter.FormatEntry(entry);

        Assert.Contains("Slot 0", resultado);
        Assert.Contains("Goleiro", resultado);
        Assert.Contains("Jogador 1", resultado);
        Assert.Contains("Jogador 2", resultado);
        Assert.Contains("Jogador 3", resultado);
        Assert.Contains("Jogador 4", resultado);
        Assert.Contains("Jogador 5", resultado);
    }

    [Fact]
    public void Format_ComClubes_UsaNomeDoClube()
    {
        var log = new DraftLog(42);
        var clube = CriarClube("fmtClube2", "Meu Clube");
        var participante = CriarParticipante(clube);

        var candidatos = new List<Jogador>
        {
            CriarJogador("j10", "Jogador 10", Posicao.Goleiro),
            CriarJogador("j11", "Jogador 11", Posicao.Goleiro),
            CriarJogador("j12", "Jogador 12", Posicao.Goleiro),
            CriarJogador("j13", "Jogador 13", Posicao.Goleiro),
            CriarJogador("j14", "Jogador 14", Posicao.Goleiro),
        };

        var entry = new DraftLogEntry(
            participante.Id,
            0,
            Posicao.Goleiro,
            candidatos.AsReadOnly(),
            candidatos[0],
            candidatos.Skip(1).ToList().AsReadOnly()
        );

        log.AddEntry(entry);

        var resultado = DraftLogFormatter.Format(log, new List<ClubeParticipante> { participante });

        Assert.Contains("Meu Clube", resultado);
        Assert.Contains("Jogador 10", resultado);
    }
}
