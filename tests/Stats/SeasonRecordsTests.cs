using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.Stats;
using Xunit;

namespace FutSimulator.Tests.Stats;

/// <summary>
/// Testes da Tarefa 6.3 — <c>SeasonRecords</c> é uma estrutura base
/// (fundação) que atualiza recordes de temporada incrementalmente, partida
/// a partida, sem reprocessar temporadas anteriores (RF-20, RN-09).
/// Escopo limitado a estrutura de dados + atualização incremental — a
/// finalização de fim de temporada é escopo da Sprint 9.
/// </summary>
public class SeasonRecordsTests
{
    [Fact]
    public void Inicial_NaoTemNenhumRecordeRegistrado()
    {
        var records = SeasonRecords.Inicial();

        Assert.Equal(0, records.MaiorGoleadaDiferenca);
        Assert.Null(records.MaiorGoleadaVencedorId);
        Assert.Null(records.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(0, records.MaiorSequenciaVitorias);
        Assert.Null(records.ArtilheiroParcialId);
        Assert.Equal(0, records.ArtilheiroParcialGols);
    }

    [Fact]
    public void RegistrarPartida_SequenciaDeTresPartidas_AtualizaSequenciaDeVitoriasEMaiorGoleada()
    {
        var clubeA = new ClubeParticipanteId(Guid.NewGuid());
        var clubeB = new ClubeParticipanteId(Guid.NewGuid());
        var clubeC = new ClubeParticipanteId(Guid.NewGuid());

        var jogadorArtilheiro = new JogadorId(Guid.NewGuid());
        var jogadorCoadjuvante = new JogadorId(Guid.NewGuid());

        var records = SeasonRecords.Inicial();

        // Partida 1: Clube A vence Clube B por 2x0 (A inicia sequência de vitórias).
        records = records.RegistrarPartida(
            mandanteId: clubeA,
            visitanteId: clubeB,
            golsMandante: 2,
            golsVisitante: 0,
            golsPorJogadorNaPartida: new Dictionary<JogadorId, int> { [jogadorArtilheiro] = 2 });

        Assert.Equal(clubeA, records.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(1, records.MaiorSequenciaVitorias);
        Assert.Equal(2, records.MaiorGoleadaDiferenca);
        Assert.Equal(clubeA, records.MaiorGoleadaVencedorId);
        Assert.Equal(clubeB, records.MaiorGoleadaPerdedorId);
        Assert.Equal(jogadorArtilheiro, records.ArtilheiroParcialId);
        Assert.Equal(2, records.ArtilheiroParcialGols);

        // Partida 2: Clube A vence Clube C por 5x0 — nova maior goleada e sequência de vitórias sobe para 2.
        records = records.RegistrarPartida(
            mandanteId: clubeA,
            visitanteId: clubeC,
            golsMandante: 5,
            golsVisitante: 0,
            golsPorJogadorNaPartida: new Dictionary<JogadorId, int> { [jogadorArtilheiro] = 3, [jogadorCoadjuvante] = 2 });

        Assert.Equal(clubeA, records.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(2, records.MaiorSequenciaVitorias);
        Assert.Equal(5, records.MaiorGoleadaDiferenca);
        Assert.Equal(clubeA, records.MaiorGoleadaVencedorId);
        Assert.Equal(clubeC, records.MaiorGoleadaPerdedorId);
        Assert.Equal(jogadorArtilheiro, records.ArtilheiroParcialId);
        Assert.Equal(5, records.ArtilheiroParcialGols);

        // Partida 3: Clube B vence Clube A por 1x0 — sequência de vitórias de A é interrompida (zera),
        // mas o recorde MÁXIMO de sequência (2, de A) e a maior goleada (5x0) permanecem preservados
        // sem reprocessar as partidas anteriores.
        records = records.RegistrarPartida(
            mandanteId: clubeB,
            visitanteId: clubeA,
            golsMandante: 1,
            golsVisitante: 0);

        Assert.Equal(clubeA, records.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(2, records.MaiorSequenciaVitorias);
        Assert.Equal(5, records.MaiorGoleadaDiferenca);
        Assert.Equal(clubeA, records.MaiorGoleadaVencedorId);
        Assert.Equal(clubeC, records.MaiorGoleadaPerdedorId);
        // Artilheiro parcial não muda: nenhum jogador marcou nesta 3ª partida.
        Assert.Equal(jogadorArtilheiro, records.ArtilheiroParcialId);
        Assert.Equal(5, records.ArtilheiroParcialGols);
    }

    [Fact]
    public void RegistrarPartida_Empate_InterrompeSequenciaDeVitoriasMasMantemInvencibilidade()
    {
        var clubeA = new ClubeParticipanteId(Guid.NewGuid());
        var clubeB = new ClubeParticipanteId(Guid.NewGuid());

        var records = SeasonRecords.Inicial()
            .RegistrarPartida(clubeA, clubeB, golsMandante: 1, golsVisitante: 0)
            .RegistrarPartida(clubeA, clubeB, golsMandante: 1, golsVisitante: 1);

        // Sequência de vitórias de A foi interrompida pelo empate (mas o máximo de 1 é preservado).
        Assert.Equal(clubeA, records.MaiorSequenciaVitoriasClubeId);
        Assert.Equal(1, records.MaiorSequenciaVitorias);

        // Sequência de invencibilidade de A continua (vitória + empate = 2 partidas invicto).
        Assert.Equal(clubeA, records.MaiorSequenciaInvencibilidadeClubeId);
        Assert.Equal(2, records.MaiorSequenciaInvencibilidade);
    }

    [Fact]
    public void RegistrarPartida_GolsNegativos_LancaExcecao()
    {
        var clubeA = new ClubeParticipanteId(Guid.NewGuid());
        var clubeB = new ClubeParticipanteId(Guid.NewGuid());
        var records = SeasonRecords.Inicial();

        Assert.Throws<ArgumentOutOfRangeException>(() => records.RegistrarPartida(clubeA, clubeB, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => records.RegistrarPartida(clubeA, clubeB, 0, -1));
    }

    [Fact]
    public void RegistrarPartida_SemGolsPorJogador_NaoAlteraArtilheiroParcial()
    {
        var clubeA = new ClubeParticipanteId(Guid.NewGuid());
        var clubeB = new ClubeParticipanteId(Guid.NewGuid());

        var records = SeasonRecords.Inicial().RegistrarPartida(clubeA, clubeB, golsMandante: 3, golsVisitante: 1);

        Assert.Null(records.ArtilheiroParcialId);
        Assert.Equal(0, records.ArtilheiroParcialGols);
    }
}
