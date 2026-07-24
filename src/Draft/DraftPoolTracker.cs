using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Draft;

/// <summary>
/// Wrapper mutável ao redor do <see cref="DraftPool"/> imutável.
/// Rastreia quais jogadores já foram selecionados durante o Draft,
/// garantindo que um jogador não seja escolhido por mais de um clube (RN-19).
/// </summary>
public sealed class DraftPoolTracker
{
    private readonly object _lock = new();
    private readonly HashSet<JogadorId> _selecionados = new();
    private readonly DraftPool _pool;

    /// <summary>
    /// Cria o tracker a partir do pool imutável do Draft.
    /// </summary>
    /// <param name="pool">Pool imutável de jogadores disponíveis (não pode ser nulo).</param>
    /// <exception cref="ArgumentNullException">Se <paramref name="pool"/> for nulo.</exception>
    public DraftPoolTracker(DraftPool pool)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
    }

    /// <summary>
    /// Número de jogadores ainda disponíveis no pool (não selecionados).
    /// </summary>
    public int Disponiveis { get { lock (_lock) { return _pool.Jogadores.Count - _selecionados.Count; } } }

    /// <summary>
    /// Verifica se um jogador ainda está disponível para seleção.
    /// </summary>
    public bool EstaDisponivel(JogadorId id) { lock (_lock) { return !_selecionados.Contains(id); } }

    /// <summary>
    /// Marca um jogador como selecionado e o retorna.
    /// Retorna Failure se o jogador já tiver sido selecionado ou não for encontrado no pool.
    /// </summary>
    public Result<Jogador> Selecionar(JogadorId id)
    {
        lock (_lock)
        {
            if (_selecionados.Contains(id))
                return Error.From(
                    "JOGADOR_JA_SELECIONADO",
                    $"O jogador {id} já foi selecionado por outro clube.");

            var jogador = _pool.Jogadores.FirstOrDefault(j => j.Id == id);
            if (jogador is null)
                return Error.From(
                    "JOGADOR_NAO_ENCONTRADO",
                    $"O jogador {id} não foi encontrado no pool.");

            _selecionados.Add(id);
            return jogador;
        }
    }
}
