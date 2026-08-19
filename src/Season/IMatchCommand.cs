namespace FutSimulator.Season;

/// <summary>
/// Contrato estrutural para comandos de intervenção do treinador durante uma
/// partida (ex.: substituição, ajuste tático).
///
/// <para>
/// DECISÃO DE ESCOPO (débito nomeado para a Sprint 11 — mesmo padrão de nota de
/// rastreabilidade já usado em débitos anteriores, ver L17 em
/// <c>docs/governance/lessons.md</c>): um <see cref="IMatchCommand"/> representa
/// apenas a INTENÇÃO validável do treinador. Ele nunca muta a partida,
/// <see cref="Escalacao"/> ou <see cref="TeamIdentity"/> em execução — a
/// validação estrutural (RN-06) é pura e ocorre inteiramente sobre o estado já
/// existente de <see cref="Escalacao"/>/<see cref="ClubeParticipante"/>, sem
/// exigir nenhuma partida em andamento e sem depender de nenhum tipo
/// <c>internal</c> de <c>MatchEngine</c>.
/// </para>
/// <para>
/// Ainda não existe nesta sprint (Sprint 10) nenhum mecanismo de injeção
/// tick-a-tick na Match Engine que consuma este comando durante uma partida em
/// execução real — esse wiring fica formalmente atribuído à Sprint 11, que
/// precisará do mesmo contrato para a visualização 2D. O único consumidor
/// desta sprint (Tarefa 10.14, <c>Presentation.Text</c>) apenas captura e
/// valida o comando via console, exibindo ao usuário que ele será aplicado
/// somente quando o modo assistido em tempo real estiver disponível.
/// </para>
/// </summary>
public interface IMatchCommand
{
}
