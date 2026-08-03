using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Compõe <see cref="RodadaOrquestrador"/> (Tarefa 7.13), <see cref="ClassificacaoFase"/>
/// (Tarefas 7.7/7.8) e <see cref="ConfrontoMataMata"/>/<c>MataMataOrquestrador</c>
/// (Tarefas 7.10/7.11) no fluxo de pós-rodada (RF-22, RF-07): ao final de cada
/// rodada simulada, atualiza automaticamente a <see cref="Stats.Classificacao"/>
/// das fases de pontos corridos afetadas, e permite avançar uma fase de
/// mata-mata para a etapa seguinte assim que todos os seus
/// <see cref="ConfrontoMataMata"/>s estiverem resolvidos (status
/// <see cref="StatusConfronto.Encerrado"/> e classificado definido).
/// </summary>
/// <remarks>
/// Nunca reimplementa lógica já existente nos módulos que compõe: a execução
/// da partida é inteiramente delegada a <see cref="RodadaOrquestrador"/>, o
/// cálculo de pontos/V/E/D/saldo é inteiramente delegado a
/// <see cref="ClassificacaoFase"/> (que por sua vez delega a
/// <c>Stats.ClassificacaoCalculator</c>), e a resolução de empate agregado do
/// mata-mata (prorrogação/pênaltis) é inteiramente responsabilidade de
/// <c>MataMataOrquestrador</c> (Tarefa 7.11), consumida aqui apenas através do
/// resultado já registrado em <see cref="ConfrontoMataMata.ClassificadoFinal"/>.
/// Nunca acessa <c>MatchState</c> ou qualquer tipo <c>internal</c> da
/// <c>MatchEngine</c> (RN-06/RN-09).
/// </remarks>
public sealed class CompetitionOrquestrador
{
    private readonly RodadaOrquestrador _rodadaOrquestrador;

    public CompetitionOrquestrador(RodadaOrquestrador rodadaOrquestrador)
    {
        _rodadaOrquestrador = rodadaOrquestrador ?? throw new ArgumentNullException(nameof(rodadaOrquestrador));
    }

    /// <summary>
    /// Executa todos os confrontos de uma <see cref="Rodada"/> (sequencial ou
    /// paralelamente, via <see cref="RodadaOrquestrador"/>, RF-21) e, em
    /// seguida, atualiza automaticamente a <paramref name="classificacaoFase"/>
    /// a partir de cada confronto encerrado que pertença a ela — nenhum
    /// recálculo de pontos/V/E/D/saldo é feito aqui, apenas repasse a
    /// <see cref="ClassificacaoFase.RegistrarConfrontoEncerrado"/> (Tarefa 7.7/7.8).
    /// </summary>
    /// <param name="rodada">Rodada a executar.</param>
    /// <param name="classificacaoFase">
    /// Classificação da fase de pontos corridos a atualizar após a rodada, ou
    /// <c>null</c> quando a rodada pertence a uma fase de mata-mata (sem
    /// classificação de pontos corridos a atualizar — ver
    /// <see cref="FaseMataMataCompleta"/>/<see cref="AvancarFaseMataMata"/> para o
    /// fluxo de mata-mata).
    /// </param>
    /// <param name="clubesParticipantes">Mapa de clubes participantes, repassado a <see cref="RodadaOrquestrador"/>.</param>
    /// <param name="seasonEngine">Motor de aleatoriedade mestre da temporada (ADR-006).</param>
    /// <param name="eventBus">Barramento de eventos compartilhado da rodada (ADR-007).</param>
    /// <param name="paralelo">
    /// <c>true</c> para executar a rodada via <see cref="RodadaOrquestrador.ExecutarParalela"/>;
    /// <c>false</c> (padrão) para <see cref="RodadaOrquestrador.ExecutarSequencial"/>.
    /// </param>
    /// <param name="contextoId">Repassado sem alteração a <see cref="RodadaOrquestrador"/> (ADR-009).</param>
    /// <param name="modoDebug">Repassado sem alteração a <see cref="RodadaOrquestrador"/> (RF-28).</param>
    public IReadOnlyList<RodadaOrquestrador.ResultadoConfronto> ExecutarRodadaEAtualizarClassificacao(
        Rodada rodada,
        ClassificacaoFase? classificacaoFase,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IRandomEngine seasonEngine,
        IEventBus eventBus,
        bool paralelo = false,
        string contextoId = "",
        bool modoDebug = false)
    {
        ArgumentNullException.ThrowIfNull(rodada);

        var resultados = paralelo
            ? _rodadaOrquestrador.ExecutarParalela(rodada, clubesParticipantes, seasonEngine, eventBus, contextoId, modoDebug)
            : _rodadaOrquestrador.ExecutarSequencial(rodada, clubesParticipantes, seasonEngine, eventBus, contextoId, modoDebug);

        if (classificacaoFase is not null)
        {
            foreach (var resultado in resultados)
            {
                if (resultado.Confronto.FaseId == classificacaoFase.FaseId)
                {
                    classificacaoFase.RegistrarConfrontoEncerrado(resultado.Confronto, resultado.Resultado);
                }
            }
        }

        return resultados;
    }

    /// <summary>
    /// <c>true</c> quando todos os <see cref="ConfrontoMataMata"/> informados
    /// (todos os confrontos da fase atual) já têm um classificado final
    /// disponível — via placar agregado decisivo (<see cref="ConfrontoMataMata.Classificado"/>)
    /// ou, em caso de empate agregado, via desempate já resolvido
    /// (<see cref="ConfrontoMataMata.ClassificadoPorDesempate"/>, Tarefa 7.11).
    /// Uma lista vazia nunca é considerada completa (nada para avançar).
    /// </summary>
    public static bool FaseMataMataCompleta(IReadOnlyList<ConfrontoMataMata> confrontosFaseAtual)
    {
        ArgumentNullException.ThrowIfNull(confrontosFaseAtual);

        return confrontosFaseAtual.Count > 0 && confrontosFaseAtual.All(TemClassificadoFinalDisponivel);
    }

    private static bool TemClassificadoFinalDisponivel(ConfrontoMataMata confronto)
    {
        if (!confronto.ProntoParaApuracao)
        {
            return false;
        }

        return !confronto.EmpateAgregado() || confronto.ClassificadoPorDesempate is not null;
    }

    /// <summary>
    /// Avança a fase de mata-mata para a etapa seguinte: gera os
    /// <see cref="Confronto"/>s da <paramref name="proximaFase"/> a partir dos
    /// classificados reais de <paramref name="confrontosFaseAtual"/> (nunca de
    /// um sorteio pré-definido no calendário inicial, diferente da fase de
    /// grupos — Tarefas 7.3/7.4). Só é permitido quando
    /// <see cref="FaseMataMataCompleta"/> é <c>true</c> para
    /// <paramref name="confrontosFaseAtual"/> — caso contrário, lança
    /// <see cref="InvalidOperationException"/> (nunca avança fase incompleta).
    /// </summary>
    /// <param name="proximaFase">
    /// Fase seguinte, já estruturalmente criada (nome/índice/referência ao
    /// <see cref="World.CompetitionConfig"/>) pelo gerador de calendário
    /// (Tarefas 7.3/7.4), ainda sem rodadas.
    /// </param>
    /// <param name="confrontosFaseAtual">
    /// Todos os <see cref="ConfrontoMataMata"/> da fase atual, na ordem do
    /// chaveamento (bracket) original — os classificados são pareados
    /// sequencialmente nessa mesma ordem (classificado do confronto 0 x
    /// classificado do confronto 1, confronto 2 x confronto 3, ...).
    /// </param>
    /// <returns>A <see cref="Rodada"/> recém-criada e já associada a <paramref name="proximaFase"/>.</returns>
    public static Rodada AvancarFaseMataMata(
        Fase proximaFase,
        IReadOnlyList<ConfrontoMataMata> confrontosFaseAtual)
    {
        ArgumentNullException.ThrowIfNull(proximaFase);
        ArgumentNullException.ThrowIfNull(confrontosFaseAtual);

        if (!FaseMataMataCompleta(confrontosFaseAtual))
        {
            throw new InvalidOperationException(
                "A fase atual de mata-mata ainda não está completamente resolvida " +
                "(todos os confrontos precisam estar encerrados e com classificado definido) — não é possível avançar de fase.");
        }

        var classificados = confrontosFaseAtual.Select(c => c.ClassificadoFinal()).ToList();

        if (classificados.Count % 2 != 0)
        {
            throw new InvalidOperationException(
                $"Número ímpar de classificados ({classificados.Count}) — não é possível formar os confrontos da próxima fase.");
        }

        string competicaoNome = proximaFase.CompetitionConfig.Nome;
        var confrontos = new List<Confronto>(classificados.Count / 2);

        for (int i = 0; i < classificados.Count; i += 2)
        {
            confrontos.Add(new Confronto(
                ConfrontoId.New(),
                classificados[i],
                classificados[i + 1],
                competicaoNome,
                proximaFase.Id,
                rodadaIndice: 0));
        }

        var rodada = new Rodada(RodadaId.New(), indice: 0, confrontos);
        proximaFase.AdicionarRodada(rodada);

        return rodada;
    }
}
