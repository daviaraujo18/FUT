using FutSimulator.Core;

namespace FutSimulator.Season;

public interface IIAEscalacaoGenerator
{
    Result<Escalacao> GerarEscalacao(IReadOnlyList<Jogador> elenco, Formacao formacao);
}
