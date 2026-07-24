using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Pool global de jogadores disponíveis para o Draft.
/// Montado a partir dos clubes participantes da temporada (Série A + estrangeiros da Libertadores).
/// Congelado (imutável) após montado — não pode ser alterado durante o Draft (RF-09).
/// </summary>
public sealed class DraftPool
{
    private readonly IReadOnlyList<Jogador> _jogadores;
    private readonly IReadOnlyDictionary<Posicao, IReadOnlyList<Jogador>> _porPosicao;

    /// <summary>
    /// Lista plana e imutável de todos os jogadores no pool.
    /// </summary>
    public IReadOnlyList<Jogador> Jogadores => _jogadores;

    private DraftPool(IReadOnlyList<Jogador> jogadores)
    {
        _jogadores = jogadores;
        _porPosicao = new System.Collections.ObjectModel.ReadOnlyDictionary<Posicao, IReadOnlyList<Jogador>>(
            jogadores
                .GroupBy(j => j.PosicaoPrincipal)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<Jogador>)g.ToList().AsReadOnly())
        );
    }

    /// <summary>
    /// Cria o <see cref="DraftPool"/> a partir dos clubes participantes da temporada
    /// e da lista completa de jogadores do mundo.
    /// Apenas jogadores cujo <see cref="Jogador.ClubeOrigem"/> corresponda a um clube participante
    /// são incluídos no pool.
    /// </summary>
    /// <param name="clubesParticipantes">Clubes que disputam a temporada (Série A + estrangeiros da Libertadores).</param>
    /// <param name="todosJogadores">Lista completa de jogadores carregada do World.</param>
    /// <returns>Instância imutável de <see cref="DraftPool"/>.</returns>
    public static DraftPool Criar(
        IReadOnlyList<ClubeParticipante> clubesParticipantes,
        IReadOnlyList<Jogador> todosJogadores)
    {
        if (clubesParticipantes == null)
            throw new ArgumentNullException(nameof(clubesParticipantes));
        if (todosJogadores == null)
            throw new ArgumentNullException(nameof(todosJogadores));
        if (clubesParticipantes.Count == 0)
            throw new ArgumentException("Deve haver pelo menos um clube participante.", nameof(clubesParticipantes));

        var clubesIds = clubesParticipantes
            .Select(cp => cp.Clube.Id)
            .ToHashSet();

        var jogadoresDoPool = todosJogadores
            .Where(j => clubesIds.Contains(j.ClubeOrigem))
            .DistinctBy(j => j.Id)
            .ToList()
            .AsReadOnly();

        return new DraftPool(jogadoresDoPool);
    }

    /// <summary>
    /// Agrupa os jogadores do pool por posição primária, para uso no sorteio de candidatos (RF-10).
    /// </summary>
    public IReadOnlyDictionary<Posicao, IReadOnlyList<Jogador>> AgruparPorPosicao()
    {
        return _porPosicao;
    }

    /// <summary>
    /// Retorna os jogadores do pool que possuem a posição primária especificada.
    /// </summary>
    public IReadOnlyList<Jogador> ObterPorPosicao(Posicao posicao)
    {
        return _porPosicao.TryGetValue(posicao, out var jogadores)
            ? jogadores
            : Array.Empty<Jogador>();
    }

    public IReadOnlyList<Jogador> ObterPorPosicaoOuSecundaria(Posicao posicao)
    {
        return _jogadores
            .Where(j => j.PosicaoPrincipal == posicao || j.PosicoesSecundarias.Contains(posicao))
            .ToList()
            .AsReadOnly();
    }
}
