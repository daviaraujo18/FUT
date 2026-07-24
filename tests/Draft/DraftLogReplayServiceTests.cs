using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Draft;

public class DraftLogReplayServiceTests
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
        var clube = CriarClube("replayClube", "Replay Clube");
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
            default
        );
    }

    /// <summary>
    /// Cria um log completo e válido para um clube (20 slots, cada um com 5 candidatos).
    /// </summary>
    private static DraftLog CriarLogValido(int seed)
    {
        var log = new DraftLog((ulong)seed);
        var clube = CriarClube("completo", "Completo");
        var participante = CriarParticipante(clube);

        for (int slot = 0; slot < 20; slot++)
        {
            var candidatos = Enumerable.Range(0, 5)
                .Select(i => CriarJogador($"j_{slot}_{i}", $"Jogador {slot}_{i}", Posicao.Goleiro))
                .ToList();

            var escolhido = candidatos[0];
            var rejeitados = candidatos.Skip(1).ToList().AsReadOnly();

            log.AddEntry(new DraftLogEntry(
                participante.Id,
                slot,
                Posicao.Goleiro,
                candidatos.AsReadOnly(),
                escolhido,
                rejeitados,
                default
            ));
        }

        log.Complete();
        return log;
    }

    // ──────────────────────────────
    // Testes
    // ──────────────────────────────

    [Fact]
    public void VerificarDeterminismo_LogValido_RetornaSuccess()
    {
        // Arrange
        var log = CriarLogValido(42);
        var service = new DraftLogReplayService();

        // Act
        var result = service.VerificarDeterminismo(log);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value);
    }

    [Fact]
    public void VerificarDeterminismo_LogComEscolhidoForaDeCandidatos_RetornaFailure()
    {
        // Arrange
        var log = new DraftLog(42);
        var clube = CriarClube("inv", "Invalido");
        var participante = CriarParticipante(clube);

        var candidatos = Enumerable.Range(0, 5)
            .Select(i => CriarJogador($"c{i}", $"Cand {i}", Posicao.Goleiro))
            .ToList();

        var escolhido = CriarJogador("fora", "Fora", Posicao.Goleiro); // não está em candidatos
        var rejeitados = candidatos.AsReadOnly();

        log.AddEntry(new DraftLogEntry(
            participante.Id, 0, Posicao.Goleiro,
            candidatos.AsReadOnly(), escolhido, rejeitados, default));

        // Precisamos de 20 entradas para passar na contagem (vamos criar slots 1..19 válidos)
        for (int slot = 1; slot < 20; slot++)
        {
            var c = Enumerable.Range(0, 5)
                .Select(i => CriarJogador($"c{slot}_{i}", $"Cand {slot}_{i}", Posicao.Goleiro))
                .ToList();
            log.AddEntry(new DraftLogEntry(
                participante.Id, slot, Posicao.Goleiro,
                c.AsReadOnly(), c[0], c.Skip(1).ToList().AsReadOnly(), default));
        }

        log.Complete();

        var service = new DraftLogReplayService();

        // Act
        var result = service.VerificarDeterminismo(log);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("ESCOLHIDO_NOT_IN_CANDIDATOS", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogComRejeitadosCountIncorreto_RetornaFailure()
    {
        // Arrange
        var log = new DraftLog(42);
        var clube = CriarClube("inv2", "Invalido2");
        var participante = CriarParticipante(clube);

        for (int slot = 0; slot < 20; slot++)
        {
            var candidatos = Enumerable.Range(0, 5)
                .Select(i => CriarJogador($"c{slot}_{i}", $"Cand {slot}_{i}", Posicao.Goleiro))
                .ToList();

            var escolhido = candidatos[0];

            // No slot 0, coloca rejeitados com count errado (apenas 2 em vez de 4)
            var rejeitados = slot == 0
                ? candidatos.Skip(1).Take(2).ToList().AsReadOnly()
                : candidatos.Skip(1).ToList().AsReadOnly();

            log.AddEntry(new DraftLogEntry(
                participante.Id, slot, Posicao.Goleiro,
                candidatos.AsReadOnly(), escolhido, rejeitados, default));
        }

        log.Complete();

        var service = new DraftLogReplayService();

        // Act
        var result = service.VerificarDeterminismo(log);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("REJEITADOS_COUNT_MISMATCH", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogComDuplicataClubeSlot_RetornaFailure()
    {
        // Arrange
        var log = new DraftLog(42);
        var clube = CriarClube("dup", "Duplicata");
        var participante = CriarParticipante(clube);

        for (int slot = 0; slot < 20; slot++)
        {
            var candidatos = Enumerable.Range(0, 5)
                .Select(i => CriarJogador($"c{slot}_{i}", $"Cand {slot}_{i}", Posicao.Goleiro))
                .ToList();
            log.AddEntry(new DraftLogEntry(
                participante.Id, slot, Posicao.Goleiro,
                candidatos.AsReadOnly(), candidatos[0],
                candidatos.Skip(1).ToList().AsReadOnly(), default));
        }

        // Adiciona uma entrada duplicada (slot 0 novamente)
        var candidatosDup = Enumerable.Range(0, 5)
            .Select(i => CriarJogador($"dup_{i}", $"Dup {i}", Posicao.Goleiro))
            .ToList();
        log.AddEntry(new DraftLogEntry(
            participante.Id, 0, Posicao.Goleiro,
            candidatosDup.AsReadOnly(), candidatosDup[0],
            candidatosDup.Skip(1).ToList().AsReadOnly(), default));

        log.Complete();

        var service = new DraftLogReplayService();

        // Act
        var result = service.VerificarDeterminismo(log);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("DUPLICATE_ENTRY", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogComSlotGap_RetornaFailure()
    {
        // Arrange — slots 0..18 (19 entradas em vez de 20)
        var log = new DraftLog(42);
        var clube = CriarClube("gap", "Gap");
        var participante = CriarParticipante(clube);

        for (int slot = 0; slot < 19; slot++)
        {
            var candidatos = Enumerable.Range(0, 5)
                .Select(i => CriarJogador($"c{slot}_{i}", $"Cand {slot}_{i}", Posicao.Goleiro))
                .ToList();
            log.AddEntry(new DraftLogEntry(
                participante.Id, slot, Posicao.Goleiro,
                candidatos.AsReadOnly(), candidatos[0],
                candidatos.Skip(1).ToList().AsReadOnly(), default));
        }

        log.Complete();

        var service = new DraftLogReplayService();

        // Act
        var result = service.VerificarDeterminismo(log);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_ENTRY_COUNT", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogNulo_RetornaFailure()
    {
        var service = new DraftLogReplayService();

        var result = service.VerificarDeterminismo(null!);

        Assert.True(result.IsFailure);
        Assert.Equal("NULL_LOG", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogNaoCompletado_RetornaFailure()
    {
        var log = new DraftLog(42);
        log.AddEntry(CriarEntryExemplo());

        var service = new DraftLogReplayService();

        var result = service.VerificarDeterminismo(log);

        Assert.True(result.IsFailure);
        Assert.Equal("LOG_NOT_COMPLETED", result.Error.Code);
    }

    [Fact]
    public void VerificarDeterminismo_LogVazio_RetornaFailure()
    {
        var log = new DraftLog(42);
        log.Complete();

        var service = new DraftLogReplayService();

        var result = service.VerificarDeterminismo(log);

        Assert.True(result.IsFailure);
        Assert.Equal("LOG_EMPTY", result.Error.Code);
    }

    [Fact]
    public void ReconstruirSequencia_ComEntries_RetornaTextoFormatado()
    {
        var log = new DraftLog(42);
        log.AddEntry(CriarEntryExemplo());
        log.Complete();

        var service = new DraftLogReplayService();

        var resultado = service.ReconstruirSequencia(log);

        Assert.Contains("Reconstrucao do Draft", resultado);
        Assert.Contains("Seed: 42", resultado);
        Assert.Contains("Jogador 1", resultado);
        Assert.Contains("Goleiro", resultado);
    }
}
