using FutSimulator.CompetitionSystem;
using FutSimulator.MatchEngine;
using FutSimulator.Season;
using Xunit;

namespace FutSimulator.Tests.CompetitionSystem;

/// <summary>
/// Testes de aceite da Tarefa 7.8 (Sprint 7): <c>ClassificacaoFase.RecalcularClassificacao</c>
/// como função pura, recalculável a qualquer momento a partir do conjunto de
/// <c>Confronto</c>s encerrados de uma fase — sem depender de cache mutável
/// nem de todas as rodadas estarem completas.
/// </summary>
public class RecalcularClassificacaoTests
{
    private static Confronto CriarConfrontoEncerrado(
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        FaseId faseId,
        int rodadaIndice,
        int placarMandante,
        int placarVisitante)
    {
        var confronto = new Confronto(ConfrontoId.New(), mandanteId, visitanteId, "Brasileirão", faseId, rodadaIndice);
        var resultado = CriarResultado(placarMandante, placarVisitante);
        confronto.RegistrarResultado(resultado);
        return confronto;
    }

    private static MatchResult CriarResultado(int placarMandante, int placarVisitante) => new(
        placarFinal: new Score(placarMandante, placarVisitante),
        eventos: new List<EventoDePartida>(),
        motivoEncerramento: MotivoEncerramento.TempoNormal,
        totalTicksExecutados: 5400,
        duracaoReal: TimeSpan.FromMinutes(90));

    /// <summary>
    /// Gera um calendário determinístico de turno único (round-robin) para N
    /// clubes, retornando a lista de confrontos já encerrados com um placar
    /// fixo (mandante vence 1x0) e o índice de rodada correspondente — usado
    /// para simular "10 de 38 rodadas jogadas" sem depender do gerador real
    /// de calendário (fora do escopo desta tarefa).
    /// </summary>
    private static List<Confronto> GerarConfrontosRoundRobin(
        FaseId faseId,
        IReadOnlyList<ClubeParticipanteId> clubes,
        int quantidadeRodadas)
    {
        var confrontos = new List<Confronto>();
        for (var rodada = 0; rodada < quantidadeRodadas; rodada++)
        {
            for (var i = 0; i < clubes.Count; i += 2)
            {
                if (i + 1 >= clubes.Count) continue;

                // Alterna mandante/visitante por rodada para variar o resultado.
                var mandante = rodada % 2 == 0 ? clubes[i] : clubes[i + 1];
                var visitante = rodada % 2 == 0 ? clubes[i + 1] : clubes[i];

                confrontos.Add(CriarConfrontoEncerrado(mandante, visitante, faseId, rodada, placarMandante: 1, placarVisitante: 0));
            }
        }

        return confrontos;
    }

    [Fact]
    public void RecalcularClassificacao_ChamadoDuasVezesComMesmosConfrontos_ProduzResultadoIdentico_Idempotente()
    {
        var faseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();
        var clubeD = ClubeParticipanteId.New();

        var confrontos = new List<Confronto>
        {
            CriarConfrontoEncerrado(clubeA, clubeB, faseId, 0, 2, 0),
            CriarConfrontoEncerrado(clubeC, clubeD, faseId, 0, 1, 1),
            CriarConfrontoEncerrado(clubeB, clubeA, faseId, 1, 0, 3),
        };

        var primeiraExecucao = ClassificacaoFase.RecalcularClassificacao(faseId, confrontos);
        var segundaExecucao = ClassificacaoFase.RecalcularClassificacao(faseId, confrontos);

        Assert.Equal(primeiraExecucao[clubeA], segundaExecucao[clubeA]);
        Assert.Equal(primeiraExecucao[clubeB], segundaExecucao[clubeB]);
        Assert.Equal(primeiraExecucao[clubeC], segundaExecucao[clubeC]);
        Assert.Equal(primeiraExecucao[clubeD], segundaExecucao[clubeD]);

        Assert.Equal(6, primeiraExecucao[clubeA].Pontos);
        Assert.Equal(1, primeiraExecucao[clubeC].Pontos);
        Assert.Equal(1, primeiraExecucao[clubeD].Pontos);
    }

    [Fact]
    public void RecalcularClassificacao_ConfrontosDeOutraFaseOuNaoEncerrados_SaoIgnorados()
    {
        var faseId = FaseId.New();
        var outraFaseId = FaseId.New();
        var clubeA = ClubeParticipanteId.New();
        var clubeB = ClubeParticipanteId.New();
        var clubeC = ClubeParticipanteId.New();

        var confrontoDestaFase = CriarConfrontoEncerrado(clubeA, clubeB, faseId, 0, 2, 1);
        var confrontoDeOutraFase = CriarConfrontoEncerrado(clubeA, clubeC, outraFaseId, 0, 5, 0);
        var confrontoAindaNaoEncerrado = new Confronto(ConfrontoId.New(), clubeB, clubeC, "Brasileirão", faseId, 1);

        var classificacao = ClassificacaoFase.RecalcularClassificacao(
            faseId,
            new[] { confrontoDestaFase, confrontoDeOutraFase, confrontoAindaNaoEncerrado });

        Assert.True(classificacao.ContainsKey(clubeA));
        Assert.True(classificacao.ContainsKey(clubeB));
        Assert.False(classificacao.ContainsKey(clubeC)); // Só apareceria via confronto de outra fase.
        Assert.Equal(3, classificacao[clubeA].Pontos);
    }

    [Fact]
    public void RecalcularClassificacao_RecalculoParcial_DezDeTrintaEOitoRodadas_ProduzClassificacaoParcialCorreta()
    {
        var faseId = FaseId.New();
        var clubes = Enumerable.Range(0, 20).Select(_ => ClubeParticipanteId.New()).ToList();

        var confrontosParciais = GerarConfrontosRoundRobin(faseId, clubes, quantidadeRodadas: 10);
        var classificacaoParcial = ClassificacaoFase.RecalcularClassificacao(faseId, confrontosParciais);

        // 20 clubes / 10 partidas por rodada * 10 rodadas = 100 partidas, todos os 20 clubes participam.
        Assert.Equal(20, classificacaoParcial.Count);

        // Cada clube jogou exatamente 10 partidas até aqui (uma por rodada) —
        // clássico caso de "meio da temporada", sem exigir as 38 rodadas completas.
        foreach (var clube in clubes)
        {
            var jogos = classificacaoParcial[clube].Vitorias + classificacaoParcial[clube].Empates + classificacaoParcial[clube].Derrotas;
            Assert.Equal(10, jogos);
        }
    }

    [Fact]
    public void RecalcularClassificacao_RecalculoCompleto_EIdenticoAoAcumuladoIncrementalmenteRodadaARodada()
    {
        var faseId = FaseId.New();
        var clubes = Enumerable.Range(0, 6).Select(_ => ClubeParticipanteId.New()).ToList();

        var todosOsConfrontos = GerarConfrontosRoundRobin(faseId, clubes, quantidadeRodadas: 5);

        // Modo 1: recalculado do zero, de uma vez, a partir de todos os confrontos.
        var classificacaoRecalculada = ClassificacaoFase.RecalcularClassificacao(faseId, todosOsConfrontos);

        // Modo 2: acumulado incrementalmente, confronto a confronto, via ClassificacaoFase
        // (mesmo caminho de produção usado pela Tarefa 7.7 — RegistrarConfrontoEncerrado).
        var classificacaoFase = new ClassificacaoFase(faseId);
        foreach (var confronto in todosOsConfrontos)
        {
            // Recupera o MatchResult a partir do placar já registrado no confronto —
            // no fluxo real, o mesmo MatchResult usado em RegistrarResultado é reaproveitado aqui.
            var resultado = CriarResultado(confronto.Placar!.Value.Mandante, confronto.Placar.Value.Visitante);
            classificacaoFase.RegistrarConfrontoEncerrado(confronto, resultado);
        }

        var classificacaoIncremental = classificacaoFase.Classificacoes;

        Assert.Equal(classificacaoIncremental.Count, classificacaoRecalculada.Count);
        foreach (var clube in clubes)
        {
            Assert.Equal(classificacaoIncremental[clube], classificacaoRecalculada[clube]);
        }
    }
}
