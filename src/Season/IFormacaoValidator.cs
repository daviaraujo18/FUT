using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public interface IFormacaoValidator
{
    Result<bool> ValidarFormacao(Formacao formacao);
    Result<bool> ValidarPreDraft(Formacao formacao);
    Result<bool> ValidarElencoCompativel(Formacao formacao, IReadOnlyList<Jogador> elenco);
    bool ValidarCompatibilidadePosicional(Posicao requerida, Posicao candidata);
}
