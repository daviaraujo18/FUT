using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.8 — tela de classificação do Brasileirão em texto: formata
/// <see cref="SeasonCalendario.ClassificacaoBrasileirao"/> já ordenada via
/// <see cref="CriterioDesempateResolver.Ordenar"/> (RN-20) em uma tabela
/// textual (posição, clube, P, V, E, D, GP, GC, SG). Nenhum critério de
/// desempate próprio é reimplementado aqui — apenas apresentação do
/// resultado já ordenado pelo mesmo critério canônico usado para apurar o
/// campeão (<see cref="SeasonLoopOrquestrador.ObterCampeaoBrasileirao"/>).
/// </summary>
public static class ClassificacaoConsole
{
    /// <summary>
    /// Ordena a classificação do Brasileirão (via
    /// <see cref="CriterioDesempateResolver.Ordenar"/>, mesmos critérios de
    /// <paramref name="configBrasileirao"/>) e escreve a tabela textual em
    /// <paramref name="saida"/>. Clubes sem nenhum jogo disputado ainda
    /// aparecem com zeros — <see cref="Classificacao.Inicial"/> já garante
    /// essa invariante, sem lançar exceção.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro é nulo.
    /// </exception>
    public static void Exibir(
        SeasonCalendario calendario,
        CompetitionConfig configBrasileirao,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(calendario);
        ArgumentNullException.ThrowIfNull(configBrasileirao);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);
        ArgumentNullException.ThrowIfNull(saida);

        var classificacaoOrdenada = CriterioDesempateResolver.Ordenar(
            calendario.ClassificacaoBrasileirao.Classificacoes.Values,
            configBrasileirao.CriteriosDesempate);

        saida.WriteLine(Formatar(classificacaoOrdenada, clubesParticipantes));
    }

    /// <summary>
    /// Função pura de formatação (facilita testes sem <see cref="TextWriter"/>):
    /// dada uma classificação já ordenada (por
    /// <see cref="CriterioDesempateResolver.Ordenar"/> ou fixture de teste
    /// equivalente), produz a tabela textual completa.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro é nulo.
    /// </exception>
    public static string Formatar(
        IReadOnlyList<Classificacao> classificacaoOrdenada,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        ArgumentNullException.ThrowIfNull(classificacaoOrdenada);
        ArgumentNullException.ThrowIfNull(clubesParticipantes);

        var linhas = new List<string>
        {
            "=== Classificacao Brasileirao ===",
            $"{"Pos",-4}{"Clube",-25}{"P",4}{"V",4}{"E",4}{"D",4}{"GP",5}{"GC",5}{"SG",5}",
        };

        for (int i = 0; i < classificacaoOrdenada.Count; i++)
        {
            var linha = classificacaoOrdenada[i];
            var nomeClube = clubesParticipantes.TryGetValue(linha.ClubeId, out var participante)
                ? participante.Clube.Nome
                : linha.ClubeId.Value.ToString();

            linhas.Add(
                $"{i + 1,-4}{nomeClube,-25}{linha.Pontos,4}{linha.Vitorias,4}{linha.Empates,4}" +
                $"{linha.Derrotas,4}{linha.GolsPro,5}{linha.GolsContra,5}{linha.SaldoGols,5}");
        }

        return string.Join(Environment.NewLine, linhas);
    }
}
