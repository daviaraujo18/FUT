using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Gera deterministicamente o calendário da Libertadores: uma fase de grupos
/// (pontos corridos em turno e returno dentro de cada grupo, incluindo clubes
/// estrangeiros) seguida da estrutura das fases de mata-mata (oitavas em
/// diante), reaproveitando o mesmo modelo <see cref="Fase"/>/<see cref="Rodada"/>/
/// <see cref="Confronto"/> da Copa do Brasil (Tarefa 7.3) — RF-06, RN-20, RN-30.
/// </summary>
/// <remarks>
/// Número de grupos e clubes por grupo são derivados exclusivamente do
/// <see cref="CompetitionConfig"/> recebido — nunca hardcoded: o tamanho de
/// cada grupo é obtido a partir de <see cref="CompetitionConfig.NumeroRodadas"/>
/// (turno e returno dentro do grupo: <c>NumeroRodadas = 2 * (tamanhoGrupo - 1)</c>),
/// e o número de grupos é o pool de clubes dividido pelo tamanho do grupo. O
/// total de classificados para o mata-mata é
/// <c>numeroGrupos * CompetitionConfig.ClassificadosPorFase</c>, que deve ser
/// uma potência de 2 (exigência do modelo de mata-mata de eliminação simples,
/// mesma validação da Copa do Brasil).
///
/// A fase de mata-mata é gerada apenas estruturalmente (nome/índice/referência
/// ao <see cref="World.CompetitionConfig"/>, sem confrontos sorteados) — os
/// confrontos das oitavas em diante dependem de quem realmente se classificou
/// na fase de grupos, o que só é conhecido após a fase de grupos ser resolvida
/// (Tarefa 7.14, pós-rodada). Isso é o mesmo comportamento já adotado pelas
/// fases 2+ da Copa do Brasil (Tarefa 7.3).
///
/// A restrição de clubes estrangeiros (RN-21) não se aplica a este gerador —
/// a Libertadores é a única competição que aceita clubes estrangeiros
/// normalmente (Tarefa 7.5).
/// </remarks>
public static class CalendarioLibertadoresGenerator
{
    /// <summary>
    /// Gera o calendário completo (fase de grupos + estrutura de mata-mata) da
    /// Libertadores a partir do pool de clubes participantes.
    /// </summary>
    /// <param name="config">
    /// <see cref="CompetitionConfig"/> da Libertadores — fonte exclusiva do
    /// número de participantes, tamanho de grupo (via <c>NumeroRodadas</c>) e
    /// classificados por grupo (RN-20).
    /// </param>
    /// <param name="clubes">
    /// Pool de clubes participantes (nacionais classificados + estrangeiros),
    /// deve conter exatamente <see cref="CompetitionConfig.NumeroParticipantes"/>.
    /// </param>
    /// <param name="randomEngine">
    /// Sub-stream de <see cref="IRandomEngine"/> já derivado do seed mestre da
    /// Temporada para este contexto (ADR-006) — usado para sortear os grupos.
    /// O sorteio dos confrontos de mata-mata (quando gerados de fato, Tarefa
    /// 7.14) usará seu próprio sub-stream naquele momento.
    /// </param>
    public static CalendarioLibertadores Gerar(CompetitionConfig config, IReadOnlyList<ClubeParticipante> clubes, IRandomEngine randomEngine)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(clubes);
        ArgumentNullException.ThrowIfNull(randomEngine);

        if (clubes.Count != config.NumeroParticipantes)
        {
            throw new ArgumentException(
                $"A Libertadores exige exatamente {config.NumeroParticipantes} clubes participantes (conforme CompetitionConfig), recebido {clubes.Count}.",
                nameof(clubes));
        }

        int tamanhoGrupo = DerivarTamanhoGrupo(config.NumeroRodadas);

        if (config.NumeroParticipantes % tamanhoGrupo != 0)
        {
            throw new ArgumentException(
                $"O número de participantes ({config.NumeroParticipantes}) não é divisível pelo tamanho de grupo derivado de NumeroRodadas ({tamanhoGrupo}).",
                nameof(config));
        }

        int numeroGrupos = config.NumeroParticipantes / tamanhoGrupo;

        var ordem = clubes.Select(c => c.Id).ToList();
        randomEngine.Shuffle(ordem);

        var grupos = new List<IReadOnlyList<ClubeParticipanteId>>(numeroGrupos);
        for (int g = 0; g < numeroGrupos; g++)
        {
            grupos.Add(ordem.Skip(g * tamanhoGrupo).Take(tamanhoGrupo).ToList());
        }

        var faseDeGrupos = new Fase(FaseId.New(), "Fase de Grupos", config, indice: 0);

        int rodadasPorTurno = tamanhoGrupo - 1;
        int rodadasTotal = rodadasPorTurno * 2;

        // Round-robin (turno) por grupo — mesmo método do círculo já usado no
        // Brasileirão (Tarefa 7.2), aplicado independentemente a cada grupo.
        var paresPorGrupoTurno = grupos
            .Select(grupo => GerarParesRoundRobin(grupo))
            .ToList();

        for (int rodadaIndice = 0; rodadaIndice < rodadasPorTurno; rodadaIndice++)
        {
            var confrontosRodada = new List<Confronto>(numeroGrupos * (tamanhoGrupo / 2));

            for (int g = 0; g < numeroGrupos; g++)
            {
                foreach (var par in paresPorGrupoTurno[g][rodadaIndice])
                {
                    confrontosRodada.Add(new Confronto(
                        ConfrontoId.New(), par.Mandante, par.Visitante, config.Nome, faseDeGrupos.Id, rodadaIndice));
                }
            }

            faseDeGrupos.AdicionarRodada(new Rodada(RodadaId.New(), rodadaIndice, confrontosRodada));
        }

        for (int rodadaTurno = 0; rodadaTurno < rodadasPorTurno; rodadaTurno++)
        {
            int rodadaIndice = rodadasPorTurno + rodadaTurno;
            var confrontosRodada = new List<Confronto>(numeroGrupos * (tamanhoGrupo / 2));

            for (int g = 0; g < numeroGrupos; g++)
            {
                foreach (var par in paresPorGrupoTurno[g][rodadaTurno])
                {
                    // Returno: mesmo par, mando invertido em relação ao turno.
                    confrontosRodada.Add(new Confronto(
                        ConfrontoId.New(), par.Visitante, par.Mandante, config.Nome, faseDeGrupos.Id, rodadaIndice));
                }
            }

            faseDeGrupos.AdicionarRodada(new Rodada(RodadaId.New(), rodadaIndice, confrontosRodada));
        }

        int totalClassificados = numeroGrupos * config.ClassificadosPorFase;

        var fasesMataMata = totalClassificados >= 2
            ? EstruturaFasesMataMataGenerator.GerarFasesEstruturais(config, totalClassificados, indiceInicial: 1)
            : Array.Empty<Fase>();

        return new CalendarioLibertadores(faseDeGrupos, grupos, fasesMataMata);
    }

    /// <summary>
    /// Deriva o tamanho de cada grupo a partir de <c>NumeroRodadas</c>
    /// (turno e returno dentro do grupo: <c>NumeroRodadas = 2 * (tamanhoGrupo - 1)</c>)
    /// — nunca hardcoded.
    /// </summary>
    private static int DerivarTamanhoGrupo(int numeroRodadas)
    {
        if (numeroRodadas <= 0 || numeroRodadas % 2 != 0)
        {
            throw new ArgumentException(
                $"NumeroRodadas da Libertadores deve ser par e positivo para representar turno e returno dentro do grupo, recebido {numeroRodadas}.",
                nameof(numeroRodadas));
        }

        int tamanhoGrupo = numeroRodadas / 2 + 1;

        if (tamanhoGrupo < 2 || tamanhoGrupo % 2 != 0)
        {
            throw new ArgumentException(
                $"Tamanho de grupo derivado de NumeroRodadas deve ser par e no mínimo 2 (round-robin exige número par de clubes por grupo), obtido {tamanhoGrupo}.",
                nameof(numeroRodadas));
        }

        return tamanhoGrupo;
    }

    /// <summary>
    /// Aplica o método do círculo a um único grupo: retorna, para cada uma das
    /// (tamanho-1) rodadas do turno, a lista de pares (mandante, visitante)
    /// daquela rodada dentro do grupo.
    /// </summary>
    private static List<List<(ClubeParticipanteId Mandante, ClubeParticipanteId Visitante)>> GerarParesRoundRobin(
        IReadOnlyList<ClubeParticipanteId> grupo)
    {
        int n = grupo.Count;
        int metade = n / 2;

        var arr = grupo.ToList();
        var resultado = new List<List<(ClubeParticipanteId, ClubeParticipanteId)>>(n - 1);

        for (int rodada = 0; rodada < n - 1; rodada++)
        {
            var pares = new List<(ClubeParticipanteId, ClubeParticipanteId)>(metade);

            for (int i = 0; i < metade; i++)
            {
                var esquerda = arr[i];
                var direita = arr[n - 1 - i];

                bool inverteMando = (rodada + i) % 2 == 0;
                var (mandante, visitante) = inverteMando ? (esquerda, direita) : (direita, esquerda);

                pares.Add((mandante, visitante));
            }

            resultado.Add(pares);

            var ultimo = arr[n - 1];
            for (int i = n - 1; i > 1; i--)
            {
                arr[i] = arr[i - 1];
            }
            arr[1] = ultimo;
        }

        return resultado;
    }
}
