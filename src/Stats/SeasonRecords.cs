using System.Collections.Immutable;
using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.Stats;

/// <summary>
/// Estrutura base (fundação) dos recordes de temporada: maior goleada,
/// maior sequência de vitórias e artilheiro parcial. Tipo imutável e
/// incremental — cada partida encerrada é aplicada via
/// <see cref="RegistrarPartida"/>, que retorna uma nova instância sem
/// jamais reprocessar as partidas anteriores (RF-20, RN-09).
/// </summary>
/// <remarks>
/// Escopo desta tarefa (6.3) é deliberadamente limitado à estrutura de
/// dados e à atualização incremental. A finalização de fim de temporada
/// (exibição, ranking completo, desempate) é escopo da Sprint 9 — não
/// implementada aqui. Assim como <see cref="Classificacao"/> e
/// <see cref="EstatisticaJogador"/>, deriva exclusivamente dos resultados
/// de partidas encerradas (<c>MatchResult</c>/agregações de <c>EventoDePartida</c>
/// já produzidas por <see cref="ClassificacaoCalculator"/>/<c>EstatisticaAggregator</c>),
/// nunca de acesso direto ao <c>MatchState</c> interno da Match Engine (RN-09, RN-06).
/// </remarks>
public readonly record struct SeasonRecords
{
    /// <summary>Maior diferença de gols já registrada em uma única partida (goleada).</summary>
    public int MaiorGoleadaDiferenca { get; }

    /// <summary>Clube vencedor da partida com a maior goleada registrada (nulo se nenhuma partida registrada ainda).</summary>
    public ClubeParticipanteId? MaiorGoleadaVencedorId { get; }

    /// <summary>Clube perdedor da partida com a maior goleada registrada.</summary>
    public ClubeParticipanteId? MaiorGoleadaPerdedorId { get; }

    /// <summary>Gols do vencedor na partida de maior goleada.</summary>
    public int MaiorGoleadaGolsVencedor { get; }

    /// <summary>Gols do perdedor na partida de maior goleada.</summary>
    public int MaiorGoleadaGolsPerdedor { get; }

    /// <summary>Clube com a maior sequência de vitórias consecutivas já registrada na temporada.</summary>
    public ClubeParticipanteId? MaiorSequenciaVitoriasClubeId { get; }

    /// <summary>Tamanho da maior sequência de vitórias consecutivas já registrada na temporada.</summary>
    public int MaiorSequenciaVitorias { get; }

    /// <summary>Clube com a maior sequência de invencibilidade (vitórias + empates) já registrada na temporada.</summary>
    public ClubeParticipanteId? MaiorSequenciaInvencibilidadeClubeId { get; }

    /// <summary>Tamanho da maior sequência de invencibilidade já registrada na temporada.</summary>
    public int MaiorSequenciaInvencibilidade { get; }

    /// <summary>Jogador artilheiro parcial (maior número de gols acumulados) da temporada até o momento.</summary>
    public JogadorId? ArtilheiroParcialId { get; }

    /// <summary>Gols acumulados do artilheiro parcial da temporada até o momento.</summary>
    public int ArtilheiroParcialGols { get; }

    /// <summary>Sequência de vitórias consecutivas em andamento, por clube (estado interno de acumulação incremental).</summary>
    private readonly ImmutableDictionary<ClubeParticipanteId, int> _sequenciasVitoriasEmAndamento;

    /// <summary>Sequência de invencibilidade em andamento, por clube (estado interno de acumulação incremental).</summary>
    private readonly ImmutableDictionary<ClubeParticipanteId, int> _sequenciasInvencibilidadeEmAndamento;

    /// <summary>Gols acumulados na temporada, por jogador (estado interno de acumulação incremental).</summary>
    private readonly ImmutableDictionary<JogadorId, int> _golsPorJogador;

    private SeasonRecords(
        int maiorGoleadaDiferenca,
        ClubeParticipanteId? maiorGoleadaVencedorId,
        ClubeParticipanteId? maiorGoleadaPerdedorId,
        int maiorGoleadaGolsVencedor,
        int maiorGoleadaGolsPerdedor,
        ClubeParticipanteId? maiorSequenciaVitoriasClubeId,
        int maiorSequenciaVitorias,
        ClubeParticipanteId? maiorSequenciaInvencibilidadeClubeId,
        int maiorSequenciaInvencibilidade,
        JogadorId? artilheiroParcialId,
        int artilheiroParcialGols,
        ImmutableDictionary<ClubeParticipanteId, int> sequenciasVitoriasEmAndamento,
        ImmutableDictionary<ClubeParticipanteId, int> sequenciasInvencibilidadeEmAndamento,
        ImmutableDictionary<JogadorId, int> golsPorJogador)
    {
        MaiorGoleadaDiferenca = maiorGoleadaDiferenca;
        MaiorGoleadaVencedorId = maiorGoleadaVencedorId;
        MaiorGoleadaPerdedorId = maiorGoleadaPerdedorId;
        MaiorGoleadaGolsVencedor = maiorGoleadaGolsVencedor;
        MaiorGoleadaGolsPerdedor = maiorGoleadaGolsPerdedor;
        MaiorSequenciaVitoriasClubeId = maiorSequenciaVitoriasClubeId;
        MaiorSequenciaVitorias = maiorSequenciaVitorias;
        MaiorSequenciaInvencibilidadeClubeId = maiorSequenciaInvencibilidadeClubeId;
        MaiorSequenciaInvencibilidade = maiorSequenciaInvencibilidade;
        ArtilheiroParcialId = artilheiroParcialId;
        ArtilheiroParcialGols = artilheiroParcialGols;
        _sequenciasVitoriasEmAndamento = sequenciasVitoriasEmAndamento;
        _sequenciasInvencibilidadeEmAndamento = sequenciasInvencibilidadeEmAndamento;
        _golsPorJogador = golsPorJogador;
    }

    /// <summary>Cria uma <see cref="SeasonRecords"/> zerada, sem nenhuma partida registrada.</summary>
    public static SeasonRecords Inicial() => new(
        maiorGoleadaDiferenca: 0,
        maiorGoleadaVencedorId: null,
        maiorGoleadaPerdedorId: null,
        maiorGoleadaGolsVencedor: 0,
        maiorGoleadaGolsPerdedor: 0,
        maiorSequenciaVitoriasClubeId: null,
        maiorSequenciaVitorias: 0,
        maiorSequenciaInvencibilidadeClubeId: null,
        maiorSequenciaInvencibilidade: 0,
        artilheiroParcialId: null,
        artilheiroParcialGols: 0,
        sequenciasVitoriasEmAndamento: ImmutableDictionary<ClubeParticipanteId, int>.Empty,
        sequenciasInvencibilidadeEmAndamento: ImmutableDictionary<ClubeParticipanteId, int>.Empty,
        golsPorJogador: ImmutableDictionary<JogadorId, int>.Empty);

    /// <summary>
    /// Reconstrói um estado completo de <see cref="SeasonRecords"/> a partir de
    /// valores planos (correção pós-Sprint 9, BF9-12): devolve exatamente o
    /// estado incremental que seria produzido pelas <c>RegistrarPartida</c>
    /// aplicadas até o save — recordes derivados (goleada, sequências, artilharia
    /// parcial) e dicionários internos de acumulação (<c>SequenciasVitoriasEmAndamento</c>,
    /// <c>SequenciasInvencibilidadeEmAndamento</c>, <c>GolsPorJogador</c>).
    /// É a contraparte de <see cref="Inicial"/> para o load de save (RF-25):
    /// o <c>SeasonLoopOrquestrador</c>/consumidores continuam aplicando
    /// <see cref="RegistrarPartida"/> sobre o estado restaurado, sem reprocessar
    /// nenhuma partida anterior (RN-09). Dicionários nulos/vazios equivalem ao
    /// estado inicial (nenhuma partida registrada até o momento).
    /// </summary>
    public static SeasonRecords Restaurar(
        int maiorGoleadaDiferenca,
        ClubeParticipanteId? maiorGoleadaVencedorId,
        ClubeParticipanteId? maiorGoleadaPerdedorId,
        int maiorGoleadaGolsVencedor,
        int maiorGoleadaGolsPerdedor,
        ClubeParticipanteId? maiorSequenciaVitoriasClubeId,
        int maiorSequenciaVitorias,
        ClubeParticipanteId? maiorSequenciaInvencibilidadeClubeId,
        int maiorSequenciaInvencibilidade,
        JogadorId? artilheiroParcialId,
        int artilheiroParcialGols,
        IReadOnlyDictionary<ClubeParticipanteId, int>? sequenciasVitoriasEmAndamento = null,
        IReadOnlyDictionary<ClubeParticipanteId, int>? sequenciasInvencibilidadeEmAndamento = null,
        IReadOnlyDictionary<JogadorId, int>? golsPorJogador = null)
    {
        if (maiorGoleadaDiferenca < 0)
            throw new ArgumentOutOfRangeException(nameof(maiorGoleadaDiferenca), "MaiorGoleadaDiferenca não pode ser negativo.");
        if (maiorGoleadaGolsVencedor < 0)
            throw new ArgumentOutOfRangeException(nameof(maiorGoleadaGolsVencedor), "MaiorGoleadaGolsVencedor não pode ser negativo.");
        if (maiorGoleadaGolsPerdedor < 0)
            throw new ArgumentOutOfRangeException(nameof(maiorGoleadaGolsPerdedor), "MaiorGoleadaGolsPerdedor não pode ser negativo.");
        if (maiorSequenciaVitorias < 0)
            throw new ArgumentOutOfRangeException(nameof(maiorSequenciaVitorias), "MaiorSequenciaVitorias não pode ser negativo.");
        if (maiorSequenciaInvencibilidade < 0)
            throw new ArgumentOutOfRangeException(nameof(maiorSequenciaInvencibilidade), "MaiorSequenciaInvencibilidade não pode ser negativo.");
        if (artilheiroParcialGols < 0)
            throw new ArgumentOutOfRangeException(nameof(artilheiroParcialGols), "ArtilheiroParcialGols não pode ser negativo.");

        return new SeasonRecords(
            maiorGoleadaDiferenca,
            maiorGoleadaVencedorId,
            maiorGoleadaPerdedorId,
            maiorGoleadaGolsVencedor,
            maiorGoleadaGolsPerdedor,
            maiorSequenciaVitoriasClubeId,
            maiorSequenciaVitorias,
            maiorSequenciaInvencibilidadeClubeId,
            maiorSequenciaInvencibilidade,
            artilheiroParcialId,
            artilheiroParcialGols,
            sequenciasVitoriasEmAndamento?.ToImmutableDictionary() ?? ImmutableDictionary<ClubeParticipanteId, int>.Empty,
            sequenciasInvencibilidadeEmAndamento?.ToImmutableDictionary() ?? ImmutableDictionary<ClubeParticipanteId, int>.Empty,
            golsPorJogador?.ToImmutableDictionary() ?? ImmutableDictionary<JogadorId, int>.Empty);
    }

    /// <summary>
    /// Aplica o resultado de mais uma partida encerrada aos recordes acumulados,
    /// retornando uma nova instância. Não reprocessa nenhuma partida anterior —
    /// apenas combina o resultado desta partida com o estado já acumulado.
    /// </summary>
    /// <param name="mandanteId">Clube mandante da partida.</param>
    /// <param name="visitanteId">Clube visitante da partida.</param>
    /// <param name="golsMandante">Gols marcados pelo mandante nesta partida.</param>
    /// <param name="golsVisitante">Gols marcados pelo visitante nesta partida.</param>
    /// <param name="golsPorJogadorNaPartida">
    /// Gols marcados por jogador nesta partida (derivado do log de eventos, ex.:
    /// via agregação de <c>EstatisticaJogador.Gols</c>), usado para atualizar o
    /// artilheiro parcial sem reprocessar partidas anteriores. Pode ser vazio.
    /// </param>
    public SeasonRecords RegistrarPartida(
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        int golsMandante,
        int golsVisitante,
        IReadOnlyDictionary<JogadorId, int>? golsPorJogadorNaPartida = null)
    {
        if (golsMandante < 0)
            throw new ArgumentOutOfRangeException(nameof(golsMandante), "GolsMandante não pode ser negativo.");
        if (golsVisitante < 0)
            throw new ArgumentOutOfRangeException(nameof(golsVisitante), "GolsVisitante não pode ser negativo.");

        var (
            maiorGoleadaDiferenca,
            maiorGoleadaVencedorId,
            maiorGoleadaPerdedorId,
            maiorGoleadaGolsVencedor,
            maiorGoleadaGolsPerdedor) = AtualizarMaiorGoleada(mandanteId, visitanteId, golsMandante, golsVisitante);

        var sequenciasVitorias = AtualizarSequencia(
            _sequenciasVitoriasEmAndamento, mandanteId, visitanteId, golsMandante, golsVisitante, apenasVitoria: true);
        var sequenciasInvencibilidade = AtualizarSequencia(
            _sequenciasInvencibilidadeEmAndamento, mandanteId, visitanteId, golsMandante, golsVisitante, apenasVitoria: false);

        var (maiorSequenciaVitoriasClubeId, maiorSequenciaVitorias) = MaiorValor(
            sequenciasVitorias, MaiorSequenciaVitoriasClubeId, MaiorSequenciaVitorias);
        var (maiorSequenciaInvencibilidadeClubeId, maiorSequenciaInvencibilidade) = MaiorValor(
            sequenciasInvencibilidade, MaiorSequenciaInvencibilidadeClubeId, MaiorSequenciaInvencibilidade);

        var golsPorJogador = AtualizarGolsPorJogador(_golsPorJogador, golsPorJogadorNaPartida);
        var (artilheiroParcialId, artilheiroParcialGols) = MaiorValor(golsPorJogador, ArtilheiroParcialId, ArtilheiroParcialGols);

        return new SeasonRecords(
            maiorGoleadaDiferenca,
            maiorGoleadaVencedorId,
            maiorGoleadaPerdedorId,
            maiorGoleadaGolsVencedor,
            maiorGoleadaGolsPerdedor,
            maiorSequenciaVitoriasClubeId,
            maiorSequenciaVitorias,
            maiorSequenciaInvencibilidadeClubeId,
            maiorSequenciaInvencibilidade,
            artilheiroParcialId,
            artilheiroParcialGols,
            sequenciasVitorias,
            sequenciasInvencibilidade,
            golsPorJogador);
    }

    private (int diferenca, ClubeParticipanteId? vencedorId, ClubeParticipanteId? perdedorId, int golsVencedor, int golsPerdedor)
        AtualizarMaiorGoleada(ClubeParticipanteId mandanteId, ClubeParticipanteId visitanteId, int golsMandante, int golsVisitante)
    {
        var diferencaPartida = Math.Abs(golsMandante - golsVisitante);
        if (diferencaPartida <= MaiorGoleadaDiferenca)
            return (MaiorGoleadaDiferenca, MaiorGoleadaVencedorId, MaiorGoleadaPerdedorId, MaiorGoleadaGolsVencedor, MaiorGoleadaGolsPerdedor);

        return golsMandante > golsVisitante
            ? (diferencaPartida, mandanteId, visitanteId, golsMandante, golsVisitante)
            : (diferencaPartida, visitanteId, mandanteId, golsVisitante, golsMandante);
    }

    private static ImmutableDictionary<ClubeParticipanteId, int> AtualizarSequencia(
        ImmutableDictionary<ClubeParticipanteId, int> sequenciasAtuais,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        int golsMandante,
        int golsVisitante,
        bool apenasVitoria)
    {
        var resultado = sequenciasAtuais;

        var mandanteContinua = apenasVitoria ? golsMandante > golsVisitante : golsMandante >= golsVisitante;
        var visitanteContinua = apenasVitoria ? golsVisitante > golsMandante : golsVisitante >= golsMandante;

        resultado = resultado.SetItem(mandanteId, mandanteContinua ? resultado.GetValueOrDefault(mandanteId) + 1 : 0);
        resultado = resultado.SetItem(visitanteId, visitanteContinua ? resultado.GetValueOrDefault(visitanteId) + 1 : 0);

        return resultado;
    }

    private static (ClubeParticipanteId? clubeId, int valor) MaiorValor(
        ImmutableDictionary<ClubeParticipanteId, int> sequencias,
        ClubeParticipanteId? melhorClubeIdAtual,
        int melhorValorAtual)
    {
        var melhorClubeId = melhorClubeIdAtual;
        var melhorValor = melhorValorAtual;

        foreach (var (clubeId, valor) in sequencias)
        {
            if (valor > melhorValor)
            {
                melhorValor = valor;
                melhorClubeId = clubeId;
            }
        }

        return (melhorClubeId, melhorValor);
    }

    private static ImmutableDictionary<JogadorId, int> AtualizarGolsPorJogador(
        ImmutableDictionary<JogadorId, int> golsAcumulados,
        IReadOnlyDictionary<JogadorId, int>? golsPorJogadorNaPartida)
    {
        if (golsPorJogadorNaPartida is null || golsPorJogadorNaPartida.Count == 0)
            return golsAcumulados;

        var resultado = golsAcumulados;
        foreach (var (jogadorId, golsNaPartida) in golsPorJogadorNaPartida)
        {
            if (golsNaPartida <= 0)
                continue;

            resultado = resultado.SetItem(jogadorId, resultado.GetValueOrDefault(jogadorId) + golsNaPartida);
        }

        return resultado;
    }

    private static (JogadorId? jogadorId, int valor) MaiorValor(
        ImmutableDictionary<JogadorId, int> golsPorJogador,
        JogadorId? melhorJogadorIdAtual,
        int melhorValorAtual)
    {
        var melhorJogadorId = melhorJogadorIdAtual;
        var melhorValor = melhorValorAtual;

        foreach (var (jogadorId, valor) in golsPorJogador)
        {
            if (valor > melhorValor)
            {
                melhorValor = valor;
                melhorJogadorId = jogadorId;
            }
        }

        return (melhorJogadorId, melhorValor);
    }
}
