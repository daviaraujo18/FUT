namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.12 (RF-16, NFR-03) — velocidade de EXIBIÇÃO textual do log de
/// uma partida já concluída (modo espectador, ver <see cref="NarrativaDePartidaConsole"/>).
/// </summary>
/// <remarks>
/// Controla exclusivamente o intervalo entre a impressão de linhas já
/// formatadas por <see cref="EventLogFormatter.Formatar"/> — nunca o
/// conteúdo, a ordem ou a quantidade de linhas exibidas, e nunca a
/// simulação da Match Engine (que já rodou a partida inteira antes desta
/// exibição). Cada valor representa o divisor aplicado ao intervalo base
/// de exibição (<see cref="NarrativaDePartidaConsole"/>): <c>X1</c> = 1x
/// (intervalo base), <c>X2</c> = metade do intervalo, <c>X4</c> = um
/// quarto, <c>X8</c> = um oitavo.
/// </remarks>
public enum VelocidadeReproducao
{
    X1 = 1,
    X2 = 2,
    X4 = 4,
    X8 = 8,
}
