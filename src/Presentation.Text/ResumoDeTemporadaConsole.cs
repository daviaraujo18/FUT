using FutSimulator.App;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.Presentation.Text;

/// <summary>
/// Tarefa 10.11 — tela de resumo de fim de temporada e rejogabilidade: formata
/// o <see cref="ResumoDeTemporada"/> já composto por
/// <see cref="SeasonLoopOrquestrador.ObterResumoDeTemporada"/> (Tarefa 9.9) —
/// campeões dos três torneios, classificação final do Brasileirão,
/// artilheiro/assistente/cartões, <see cref="SeasonRecords"/> e destaque da
/// temporada — em texto legível, sem recalcular nenhum dado, e oferece a
/// opção de iniciar uma nova temporada (RF-01) ao final da exibição.
/// </summary>
/// <remarks>
/// <para>
/// <b>L19/BF9-13 (reforçado pelo CA desta tarefa):</b> a rejogabilidade
/// oferecida aqui SEMPRE delega para
/// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/> a partir da MESMA
/// instância corrente do orquestrador (<c>appHost.SeasonLoopOrquestrador</c>)
/// — nunca cria um novo <see cref="SeasonLoopOrquestrador"/> à parte. Como
/// <see cref="AppHost.EventBus"/>/<see cref="AppHost.EstatisticaAggregator"/>/
/// <see cref="AppHost.InspectorDebug"/> são propriedades computadas que
/// encaminham para o orquestrador corrente, reaproveitar a mesma instância é
/// o que garante que, após a rejogabilidade, <c>Presentation.Text</c> continua
/// observando o trio correto (nunca um par paralelo desconectado).
/// </para>
/// </remarks>
public static class ResumoDeTemporadaConsole
{
    /// <summary>
    /// Escreve o resumo completo de fim de temporada em <paramref name="saida"/>
    /// e, em seguida, pergunta ao usuário se deseja iniciar uma nova temporada
    /// (RF-01). Quando o usuário aceita, delega integralmente para
    /// <see cref="SeasonLoopOrquestrador.IniciarNovaTemporada"/> a partir de
    /// <c>appHost.SeasonLoopOrquestrador</c> — nunca cria um orquestrador novo
    /// (L19/BF9-13).
    /// </summary>
    /// <returns>
    /// O <see cref="NovaTemporada"/> produzido quando o usuário aceita iniciar
    /// uma nova temporada; <c>null</c> quando o usuário opta por não
    /// rejogar.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Quando qualquer parâmetro obrigatório é nulo.
    /// </exception>
    public static NovaTemporada? Exibir(
        ResumoDeTemporada resumo,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        AppHost appHost,
        IUserInputStub userInput,
        TextWriter saida,
        int seed,
        IReadOnlyList<Clube> clubesBase,
        Formacao formacao,
        IReadOnlyList<Jogador> jogadoresDoMundo,
        Func<IReadOnlyList<ClubeParticipante>, TorneiosParticipantes> montarTorneios,
        bool modoDebug = false)
    {
        ArgumentNullException.ThrowIfNull(clubesParticipantes);
        ArgumentNullException.ThrowIfNull(appHost);
        ArgumentNullException.ThrowIfNull(userInput);
        ArgumentNullException.ThrowIfNull(saida);
        ArgumentNullException.ThrowIfNull(clubesBase);
        ArgumentNullException.ThrowIfNull(jogadoresDoMundo);
        ArgumentNullException.ThrowIfNull(montarTorneios);

        saida.WriteLine(Formatar(resumo, clubesParticipantes));

        saida.WriteLine("Escolha uma opcao: [0] Sair  [1] Iniciar nova temporada");
        int comando = userInput.EscolherIndice(0, 2);

        if (comando != 1)
        {
            return null;
        }

        // L19/BF9-13: reaproveita a MESMA instância corrente de
        // SeasonLoopOrquestrador (appHost.SeasonLoopOrquestrador) — nunca cria
        // um orquestrador novo à parte. AppHost.EventBus/EstatisticaAggregator/
        // InspectorDebug encaminham para este mesmo orquestrador (propriedades
        // computadas), então o laço volta a observar o trio correto da nova
        // temporada automaticamente, sem nenhuma fiação adicional aqui.
        return appHost.SeasonLoopOrquestrador.IniciarNovaTemporada(
            seed, clubesBase, formacao, jogadoresDoMundo, montarTorneios, modoDebug);
    }

    /// <summary>
    /// Função pura de formatação (facilita testes sem <see cref="TextWriter"/>):
    /// dado um <see cref="ResumoDeTemporada"/> já composto, produz o texto
    /// completo do resumo de fim de temporada — campeões, classificação final,
    /// artilheiro/assistente/cartões, recordes e destaque da temporada. Nenhum
    /// campo é recalculado; apenas formatado a partir do que já vem pronto.
    /// </summary>
    /// <exception cref="ArgumentNullException">
    /// Quando <paramref name="clubesParticipantes"/> é nulo.
    /// </exception>
    public static string Formatar(
        ResumoDeTemporada resumo,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores = null)
    {
        ArgumentNullException.ThrowIfNull(clubesParticipantes);

        var linhas = new List<string>
        {
            "=== TEMPORADA ENCERRADA — RESUMO FINAL ===",
            "",
            "--- Campeoes ---",
            $"Brasileirao: {NomeClube(resumo.CampeaoBrasileirao, clubesParticipantes)}",
            $"Copa do Brasil: {NomeClubeOpcional(resumo.CampeaoCopaDoBrasil, clubesParticipantes)}",
            $"Libertadores: {NomeClubeOpcional(resumo.CampeaoLibertadores, clubesParticipantes)}",
            "",
        };

        linhas.Add("--- Classificacao Final do Brasileirao ---");
        linhas.Add($"{"Pos",-4}{"Clube",-25}{"P",4}{"V",4}{"E",4}{"D",4}{"GP",5}{"GC",5}{"SG",5}");
        for (int i = 0; i < resumo.ClassificacaoFinalBrasileirao.Count; i++)
        {
            var linha = resumo.ClassificacaoFinalBrasileirao[i];
            var nomeClube = NomeClube(linha.ClubeId, clubesParticipantes);
            linhas.Add(
                $"{i + 1,-4}{nomeClube,-25}{linha.Pontos,4}{linha.Vitorias,4}{linha.Empates,4}" +
                $"{linha.Derrotas,4}{linha.GolsPro,5}{linha.GolsContra,5}{linha.SaldoGols,5}");
        }
        linhas.Add("");

        linhas.Add("--- Artilheiro e Assistente da Temporada ---");
        linhas.Add($"Artilheiro: {NomeJogadorEValor(resumo.Artilheiro, jogadores, e => e.Gols, "gols")}");
        linhas.Add($"Assistente: {NomeJogadorEValor(resumo.Assistente, jogadores, e => e.Assistencias, "assistencias")}");
        linhas.Add("");

        linhas.Add("--- Cartoes da Temporada (Top 5) ---");
        AdicionarSecaoCartoes(linhas, "Cartoes Amarelos", resumo.RankingJogadores.CartoesAmarelos, jogadores);
        AdicionarSecaoCartoes(linhas, "Cartoes Vermelhos", resumo.RankingJogadores.CartoesVermelhos, jogadores);
        linhas.Add("");

        linhas.Add("--- Recordes da Temporada ---");
        linhas.Add(FormatarMaiorGoleada(resumo.Records, clubesParticipantes));
        linhas.Add(FormatarMaiorSequencia("Maior sequencia de vitorias", resumo.Records.MaiorSequenciaVitoriasClubeId, resumo.Records.MaiorSequenciaVitorias, clubesParticipantes));
        linhas.Add(FormatarMaiorSequencia("Maior sequencia de invencibilidade", resumo.Records.MaiorSequenciaInvencibilidadeClubeId, resumo.Records.MaiorSequenciaInvencibilidade, clubesParticipantes));
        linhas.Add("");

        linhas.Add("--- Destaque da Temporada ---");
        linhas.Add(NomeJogadorEValor(resumo.DestaqueDaTemporada, jogadores, e => e.Gols, "gols"));

        return string.Join(Environment.NewLine, linhas);
    }

    private static void AdicionarSecaoCartoes(
        List<string> linhas,
        string titulo,
        IReadOnlyList<EstatisticaJogador> entradas,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores)
    {
        linhas.Add($"{titulo}:");

        if (entradas.Count == 0)
        {
            linhas.Add("  (nenhum registro)");
            return;
        }

        int quantidade = Math.Min(5, entradas.Count);
        for (int i = 0; i < quantidade; i++)
        {
            var entrada = entradas[i];
            var valor = titulo == "Cartoes Amarelos" ? entrada.CartoesAmarelos : entrada.CartoesVermelhos;
            linhas.Add($"  {i + 1}. {NomeJogador(entrada.JogadorId, jogadores)} — {valor}");
        }
    }

    private static string FormatarMaiorGoleada(
        SeasonRecords records,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        if (!records.MaiorGoleadaVencedorId.HasValue || !records.MaiorGoleadaPerdedorId.HasValue)
        {
            return "Maior goleada: (nenhum registro)";
        }

        var vencedor = NomeClube(records.MaiorGoleadaVencedorId.Value, clubesParticipantes);
        var perdedor = NomeClube(records.MaiorGoleadaPerdedorId.Value, clubesParticipantes);
        return $"Maior goleada: {vencedor} {records.MaiorGoleadaGolsVencedor} x {records.MaiorGoleadaGolsPerdedor} {perdedor}";
    }

    private static string FormatarMaiorSequencia(
        string titulo,
        ClubeParticipanteId? clubeId,
        int tamanho,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        if (!clubeId.HasValue || tamanho <= 0)
        {
            return $"{titulo}: (nenhum registro)";
        }

        return $"{titulo}: {NomeClube(clubeId.Value, clubesParticipantes)} ({tamanho})";
    }

    private static string NomeClube(
        ClubeParticipanteId clubeId,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        return clubesParticipantes.TryGetValue(clubeId, out var participante)
            ? participante.Clube.Nome
            : clubeId.Value.ToString();
    }

    private static string NomeClubeOpcional(
        ClubeParticipanteId? clubeId,
        IReadOnlyDictionary<ClubeParticipanteId, ClubeParticipante> clubesParticipantes)
    {
        return clubeId.HasValue ? NomeClube(clubeId.Value, clubesParticipantes) : "N/A";
    }

    private static string NomeJogador(JogadorId jogadorId, IReadOnlyDictionary<JogadorId, Jogador>? jogadores)
    {
        return jogadores is not null && jogadores.TryGetValue(jogadorId, out var jogador)
            ? jogador.Nome
            : jogadorId.Value.ToString();
    }

    private static string NomeJogadorEValor(
        EstatisticaJogador? estatistica,
        IReadOnlyDictionary<JogadorId, Jogador>? jogadores,
        Func<EstatisticaJogador, int> obterValor,
        string rotuloValor)
    {
        if (!estatistica.HasValue)
        {
            return "(nenhum registro)";
        }

        var entrada = estatistica.Value;
        return $"{NomeJogador(entrada.JogadorId, jogadores)} — {obterValor(entrada)} {rotuloValor}";
    }
}
