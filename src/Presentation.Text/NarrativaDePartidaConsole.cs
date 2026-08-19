using FutSimulator.Debug;
using FutSimulator.Draft;
using FutSimulator.MatchEngine;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.7 (RF-16, RF-17 estrutural) — narrativa textual de uma partida
/// já concluída (modo espectador): recebe o <see cref="MatchResult"/> já
/// produzido por <see cref="IMatchEngine.ExecutarPartida"/> e imprime o log
/// formatado via <see cref="EventLogFormatter.Formatar"/>, linha a linha, com
/// a opção de "modo sem renderização" (RF-16 — apenas o placar final).
/// </summary>
/// <remarks>
/// <b>Modo espectador (decisão de escopo da Sprint 10):</b> nenhuma exibição
/// incremental durante a execução real da partida — a Match Engine não expõe
/// pontos de pausa intra-partida nesta sprint, então esta tela sempre recebe
/// a partida já concluída e apenas reproduz o log já formatado.
/// </remarks>
/// <remarks>
/// <b>RN-06 — API pública apenas:</b> nunca acessa <c>MatchState</c> nem
/// qualquer tipo <c>internal</c> de <c>MatchEngine</c> — consome exclusivamente
/// <see cref="MatchResult"/>/<see cref="EventoDePartida"/> (API pública) e
/// delega toda a formatação a <see cref="EventLogFormatter.Formatar"/>, sem
/// duplicar nenhuma lógica de narrativa aqui.
/// </remarks>
public static class NarrativaDePartidaConsole
{
    /// <summary>
    /// Intervalo base de exibição entre linhas do log, em velocidade
    /// <see cref="VelocidadeReproducao.X1"/> (Tarefa 10.12). Velocidades
    /// maiores dividem este intervalo pelo fator do enum (X2 = metade,
    /// X4 = um quarto, X8 = um oitavo) — apenas o ritmo de exibição textual
    /// muda, nunca o conteúdo/ordem do log já produzido pela Match Engine.
    /// </summary>
    public static readonly TimeSpan IntervaloBaseEntreLinhas = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// Pergunta ao usuário, antes de cada partida, se deseja acompanhar o log
    /// completo evento a evento ou apenas o placar final (RF-16).
    /// Nenhuma validação de escolha própria — delega inteiramente a
    /// <see cref="IUserInputStub.EscolherIndice"/> (mesmo padrão das demais
    /// telas de <c>Presentation.Text</c>).
    /// </summary>
    /// <returns><c>true</c> quando o usuário escolheu o modo sem renderização.</returns>
    public static bool PerguntarModoSemRenderizacao(IUserInputStub userInput, TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        saida.WriteLine("=== Como deseja acompanhar a partida? ===");
        saida.WriteLine("[0] Log completo, evento a evento");
        saida.WriteLine("[1] Somente o placar final (modo sem renderizacao)");

        var indice = userInput.EscolherIndice(0, 2);
        return indice == 1;
    }

    /// <summary>
    /// Pergunta ao usuário, antes de cada partida (ou como preferência padrão
    /// do laço interativo, Tarefa 10.3), em qual velocidade deseja exibir o
    /// log já pronto (Tarefa 10.12, RF-16/NFR-03). Nenhuma validação própria —
    /// mesmo padrão de delegação a <see cref="IUserInputStub.EscolherIndice"/>
    /// já usado por <see cref="PerguntarModoSemRenderizacao"/>.
    /// </summary>
    /// <returns>A <see cref="VelocidadeReproducao"/> escolhida.</returns>
    public static VelocidadeReproducao PerguntarVelocidadeReproducao(IUserInputStub userInput, TextWriter saida)
    {
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);

        saida.WriteLine("=== Velocidade de exibicao da partida ===");
        saida.WriteLine("[0] 1x (normal)");
        saida.WriteLine("[1] 2x");
        saida.WriteLine("[2] 4x");
        saida.WriteLine("[3] 8x");

        var indice = userInput.EscolherIndice(0, 4);

        return indice switch
        {
            0 => VelocidadeReproducao.X1,
            1 => VelocidadeReproducao.X2,
            2 => VelocidadeReproducao.X4,
            _ => VelocidadeReproducao.X8,
        };
    }

    /// <summary>
    /// Exibe a narrativa de uma partida já concluída. No modo padrão,
    /// imprime o log completo formatado por <see cref="EventLogFormatter.Formatar"/>
    /// linha a linha (mesmo texto que o formatter produziria isoladamente —
    /// nenhuma lógica de narrativa duplicada), seguido do placar final. No
    /// modo sem renderização (<paramref name="modoSemRenderizacao"/> = <c>true</c>),
    /// imprime apenas a linha de placar final (RF-16).
    /// </summary>
    public static void Exibir(MatchResult resultado, TextWriter saida, bool modoSemRenderizacao = false)
    {
        ArgumentNullException.ThrowIfNull(saida);

        if (!modoSemRenderizacao)
        {
            var log = EventLogFormatter.Formatar(resultado.Eventos);

            if (!string.IsNullOrEmpty(log))
            {
                foreach (var linha in log.Split(Environment.NewLine))
                {
                    saida.WriteLine(linha);
                }
            }
        }

        saida.WriteLine(FormatarPlacarFinal(resultado));
    }

    /// <summary>
    /// Tarefa 10.12 (RF-16, NFR-03) — mesma exibição de <see cref="Exibir"/>,
    /// porém com um intervalo de tempo (pausa) entre cada linha já formatada,
    /// proporcional à <paramref name="velocidade"/> escolhida. Nunca altera
    /// conteúdo, ordem ou quantidade de linhas — apenas o ritmo de exibição
    /// textual, já que a Match Engine já produziu a partida inteira antes
    /// desta chamada (modo espectador, mesma decisão de escopo de <see cref="Exibir"/>).
    /// </summary>
    /// <param name="resultado">Partida já concluída.</param>
    /// <param name="saida">Destino da escrita (mesmo contrato de <see cref="Exibir"/>).</param>
    /// <param name="velocidade">Velocidade de exibição (1x/2x/4x/8x).</param>
    /// <param name="atraso">
    /// Função de atraso injetável entre linhas — recebe o intervalo já
    /// dividido pelo fator de <paramref name="velocidade"/> e retorna a
    /// <see cref="Task"/> a aguardar. Em produção, <c>null</c> usa
    /// <see cref="Task.Delay(TimeSpan)"/>; em teste, um fake substitui a
    /// espera real por apenas somar o tempo simulado (nenhum
    /// <c>Thread.Sleep</c>/<c>Task.Delay</c> real necessário para testar
    /// a proporcionalidade entre velocidades).
    /// </param>
    /// <param name="modoSemRenderizacao">Mesmo contrato de <see cref="Exibir"/> (RF-16).</param>
    public static async Task ExibirAsync(
        MatchResult resultado,
        TextWriter saida,
        VelocidadeReproducao velocidade,
        Func<TimeSpan, Task>? atraso = null,
        bool modoSemRenderizacao = false)
    {
        ArgumentNullException.ThrowIfNull(saida);

        atraso ??= Task.Delay;
        var intervalo = IntervaloBaseEntreLinhas / (int)velocidade;

        if (!modoSemRenderizacao)
        {
            var log = EventLogFormatter.Formatar(resultado.Eventos);

            if (!string.IsNullOrEmpty(log))
            {
                foreach (var linha in log.Split(Environment.NewLine))
                {
                    saida.WriteLine(linha);
                    await atraso(intervalo).ConfigureAwait(false);
                }
            }
        }

        saida.WriteLine(FormatarPlacarFinal(resultado));
    }

    private static string FormatarPlacarFinal(MatchResult resultado)
    {
        var placar = $"Placar final: {resultado.PlacarFinal.Mandante}x{resultado.PlacarFinal.Visitante}";

        return resultado.PlacarPenaltis is not null
            ? $"{placar} (penaltis: {resultado.PlacarPenaltis})"
            : placar;
    }
}
