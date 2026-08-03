using System.Reflection;
using System.Text.Json;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Persistence.JsonConverters;
using FutSimulator.Season;
using FutSimulator.Stats;

namespace FutSimulator.Persistence;

/// <summary>
/// Serializa o estado corrente de uma temporada em andamento para um arquivo
/// JSON (<see cref="SeasonSnapshot"/>), a qualquer momento entre partidas
/// (RF-23, NFR-08, NFR-09, ADR-003).
/// </summary>
/// <remarks>
/// Monta o <see cref="SeasonSnapshot"/> a partir dos agregados de domínio já
/// existentes (<see cref="Temporada"/>, <see cref="ClubeParticipante"/>,
/// <see cref="Fase"/>/<see cref="Rodada"/>/<see cref="Confronto"/>,
/// <see cref="ClassificacaoFase"/>, estatísticas de <c>Stats</c>) — nenhuma
/// lógica de negócio nova, apenas mapeamento para os records de snapshot
/// definidos na Tarefa 8.7.
/// </remarks>
public static class SeasonSaveService
{
    private static readonly JsonSerializerOptions Options = CriarOpcoesJson();

    private static JsonSerializerOptions CriarOpcoesJson()
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new GuidIdJsonConverterFactory());
        return options;
    }

    /// <summary>
    /// Monta o <see cref="SeasonSnapshot"/> do estado corrente e escreve em
    /// disco no <paramref name="caminho"/> informado, como JSON formatado
    /// (não minificado), com <see cref="SchemaVersion.Atual"/> gravado no
    /// topo do documento.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Lançada quando existe ao menos um <see cref="Confronto"/> com status
    /// <see cref="StatusConfronto.EmAndamento"/> — save só é permitido na
    /// fronteira entre partidas (NFR-08) — ou quando <paramref name="podeSalvar"/>
    /// é <c>false</c> (Tarefa 8.12, reforço no nível de orquestração do loop —
    /// cobre também o caso de rodada em execução concorrente, <c>Task.WhenAll</c>,
    /// ADR-005, não apenas o de uma partida isolada já coberto pela Tarefa 8.8).
    /// </exception>
    /// <param name="podeSalvar">
    /// Tarefa 8.12 — estado explícito de "ponto seguro para save" consultado
    /// antes de qualquer outra validação, tipicamente
    /// <see cref="App.SeasonLoopOrquestrador.PodeSalvar"/>. <c>true</c> por
    /// padrão (preserva o comportamento da Tarefa 8.8 para chamadores que
    /// ainda não têm um <c>SeasonLoopOrquestrador</c>, ex.: os testes de save
    /// isolado da Tarefa 8.8/8.9).
    /// </param>
    /// <param name="confrontosMataMata">
    /// Correção pós-Sprint 8 (Bug Finder): estado de todos os
    /// <see cref="ConfrontoMataMata"/> em andamento/resolvidos da temporada
    /// (Copa do Brasil e fase eliminatória da Libertadores), incluindo
    /// <see cref="ConfrontoMataMata.ClassificadoPorDesempate"/> (RN-22).
    /// <c>null</c>/vazio para temporadas ainda sem mata-mata em curso, ou
    /// para chamadores que não operam sobre mata-mata (ex.: fixtures de
    /// pontos corridos isoladas dos testes de save/load).
    /// </param>
    /// <param name="orquestracao">
    /// Correção pós-Sprint 8 (Bug Finder): cursores de
    /// <c>App.SeasonCalendario</c> — qual rodada/fase de cada torneio já foi
    /// processada. <c>null</c> para chamadores que não usam
    /// <c>SeasonCalendario</c> (mesmo caso de <paramref name="confrontosMataMata"/>).
    /// </param>
    public static void Salvar(
        Temporada temporada,
        IReadOnlyList<ClubeParticipante> clubes,
        IReadOnlyList<Fase> fases,
        IReadOnlyList<ClassificacaoFase> classificacoes,
        IReadOnlyDictionary<JogadorId, EstatisticaJogador> estatisticasJogadores,
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> estatisticasClubes,
        string caminho,
        bool podeSalvar = true,
        IReadOnlyList<ConfrontoMataMata>? confrontosMataMata = null,
        CalendarioOrquestracaoSnapshot? orquestracao = null)
    {
        ArgumentNullException.ThrowIfNull(temporada);
        ArgumentNullException.ThrowIfNull(clubes);
        ArgumentNullException.ThrowIfNull(fases);
        ArgumentNullException.ThrowIfNull(classificacoes);
        ArgumentNullException.ThrowIfNull(estatisticasJogadores);
        ArgumentNullException.ThrowIfNull(estatisticasClubes);

        if (string.IsNullOrWhiteSpace(caminho))
        {
            throw new ArgumentException("Caminho de save não pode ser vazio.", nameof(caminho));
        }

        if (!podeSalvar)
        {
            throw new InvalidOperationException(
                "Não é possível salvar: o loop de temporada está executando uma rodada " +
                "(ponto de save inseguro, NFR-08/Tarefa 8.12).");
        }

        GarantirNenhumaPartidaEmAndamento(fases);

        var snapshot = MontarSnapshot(
            temporada, clubes, fases, classificacoes, estatisticasJogadores, estatisticasClubes,
            confrontosMataMata ?? Array.Empty<ConfrontoMataMata>(), orquestracao);
        var json = JsonSerializer.Serialize(snapshot, Options);

        var diretorio = Path.GetDirectoryName(caminho);
        if (!string.IsNullOrEmpty(diretorio))
        {
            Directory.CreateDirectory(diretorio);
        }

        File.WriteAllText(caminho, json);
    }

    /// <summary>
    /// Reforça NFR-08 ("save apenas entre partidas") no nível do
    /// <see cref="Confronto"/> isolado (Tarefa 8.8) — qualquer confronto ainda
    /// <see cref="StatusConfronto.EmAndamento"/> em qualquer fase/rodada
    /// recusa o save explicitamente. A validação do parâmetro
    /// <c>podeSalvar</c> (Tarefa 8.12, tipicamente <c>SeasonLoopOrquestrador.PodeSalvar</c>)
    /// ocorre antes desta, cobrindo adicionalmente o cenário de execução
    /// concorrente de rodada (<c>Task.WhenAll</c>, ADR-005).
    /// </summary>
    private static void GarantirNenhumaPartidaEmAndamento(IReadOnlyList<Fase> fases)
    {
        foreach (var fase in fases)
        {
            foreach (var rodada in fase.Rodadas)
            {
                foreach (var confronto in rodada.Confrontos)
                {
                    if (confronto.Status == StatusConfronto.EmAndamento)
                    {
                        throw new InvalidOperationException(
                            $"Não é possível salvar: o confronto {confronto.Id.Value} está em andamento. " +
                            "Save só é permitido entre partidas (NFR-08).");
                    }
                }
            }
        }
    }

    private static SeasonSnapshot MontarSnapshot(
        Temporada temporada,
        IReadOnlyList<ClubeParticipante> clubes,
        IReadOnlyList<Fase> fases,
        IReadOnlyList<ClassificacaoFase> classificacoes,
        IReadOnlyDictionary<JogadorId, EstatisticaJogador> estatisticasJogadores,
        IReadOnlyDictionary<ClubeParticipanteId, EstatisticaClube> estatisticasClubes,
        IReadOnlyList<ConfrontoMataMata> confrontosMataMata,
        CalendarioOrquestracaoSnapshot? orquestracao)
    {
        var temporadaSnapshot = new TemporadaSnapshot(
            temporada.Id, temporada.Seed, temporada.Estado, temporada.DataDeCriacao);

        var clubesSnapshot = clubes.Select(MapClubeParticipante).ToList();
        var fasesSnapshot = fases.Select(MapFase).ToList();
        var classificacoesSnapshot = classificacoes.Select(MapClassificacaoFase).ToList();
        var estatisticasJogadoresSnapshot = estatisticasJogadores.Values.Select(MapEstatisticaJogador).ToList();
        var estatisticasClubesSnapshot = estatisticasClubes.Values.Select(MapEstatisticaClube).ToList();
        var confrontosMataMataSnapshot = confrontosMataMata.Select(MapConfrontoMataMata).ToList();

        return new SeasonSnapshot(
            SchemaVersion.Atual,
            temporadaSnapshot,
            clubesSnapshot,
            fasesSnapshot,
            classificacoesSnapshot,
            estatisticasJogadoresSnapshot,
            estatisticasClubesSnapshot,
            confrontosMataMataSnapshot,
            orquestracao);
    }

    /// <summary>
    /// Correção pós-Sprint 8 (Bug Finder): mapeia um <see cref="ConfrontoMataMata"/>
    /// inteiramente através de sua API pública — <see cref="ConfrontoMataMata.Jogo1"/>/
    /// <see cref="ConfrontoMataMata.Jogo2"/> já são acessíveis publicamente,
    /// nenhuma reflexão é necessária aqui (diferente de <see cref="ObterPlacar"/>,
    /// que precisa contornar uma referência estática ao tipo <c>MatchEngine.Score</c>).
    /// </summary>
    private static ConfrontoMataMataSnapshot MapConfrontoMataMata(ConfrontoMataMata confronto) =>
        new(
            confronto.FaseId,
            confronto.ClubeAId,
            confronto.ClubeBId,
            confronto.JogoUnico,
            confronto.Jogo1.Id,
            confronto.Jogo2?.Id,
            confronto.ClassificadoPorDesempate);

    private static ClubeParticipanteSnapshot MapClubeParticipante(ClubeParticipante clube) =>
        new(
            clube.Id,
            clube.Clube,
            clube.Formacao.Nome,
            clube.Elenco,
            clube.TeamIdentity.HasValue ? MapTeamIdentity(clube.TeamIdentity.Value) : null,
            clube.Escalacao.HasValue ? MapEscalacao(clube.Escalacao.Value) : null);

    private static TeamIdentitySnapshot MapTeamIdentity(TeamIdentity teamIdentity) =>
        new(
            teamIdentity.VisaoTatica,
            teamIdentity.FuncoesIndividuais,
            teamIdentity.Pressao,
            teamIdentity.LinhaDefensiva,
            teamIdentity.Amplitude,
            teamIdentity.Ritmo,
            teamIdentity.Construcao,
            teamIdentity.Transicao);

    private static EscalacaoSnapshot MapEscalacao(Escalacao escalacao) =>
        new(
            escalacao.Titulares,
            escalacao.Reservas,
            escalacao.Capitao,
            escalacao.CobradorPenalti,
            escalacao.CobradorFaltas,
            escalacao.CobradorEscanteios);

    private static FaseSnapshot MapFase(Fase fase) =>
        new(
            fase.Id,
            fase.Nome,
            fase.CompetitionConfig,
            fase.Indice,
            fase.Rodadas.Select(MapRodada).ToList());

    private static RodadaSnapshot MapRodada(Rodada rodada) =>
        new(
            rodada.Id,
            rodada.Indice,
            rodada.Confrontos.Select(MapConfronto).ToList());

    private static ConfrontoSnapshot MapConfronto(Confronto confronto)
    {
        var (golsMandante, golsVisitante) = ObterPlacar(confronto);

        return new ConfrontoSnapshot(
            confronto.Id,
            confronto.MandanteId,
            confronto.VisitanteId,
            confronto.CompeticaoNome,
            confronto.FaseId,
            confronto.RodadaIndice,
            golsMandante,
            golsVisitante,
            confronto.Status);
    }

    /// <summary>
    /// Extrai o placar (<c>Mandante</c>/<c>Visitante</c>) de <see cref="Confronto.Placar"/>
    /// (tipo <c>MatchEngine.Score</c>) exclusivamente via reflexão — nunca por
    /// referência estática ao tipo. Ler <c>confronto.Placar</c> diretamente
    /// tipado exigiria o compilador conhecer <c>Score</c> em tempo de
    /// compilação, o que emitiria uma referência de assembly de
    /// <c>Persistence</c> para <c>MatchEngine</c> mesmo sem nenhum tipo do
    /// <c>MatchEngine</c> aparecer em qualquer assinatura pública — quebrando
    /// o controle mais forte já estabelecido pela Tarefa 8.7
    /// (<c>Persistence_NaoReferenciaOAssemblyDoMatchEngine</c>, RN-06/ADR-003).
    /// Mesmo padrão de reflexão já usado em <see cref="JsonConverters.GuidIdJsonConverterFactory"/>.
    /// </summary>
    private static (int? golsMandante, int? golsVisitante) ObterPlacar(Confronto confronto)
    {
        var placarProperty = typeof(Confronto).GetProperty(nameof(Confronto.Placar), BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException("Confronto não possui a propriedade pública 'Placar'.");

        var placarBoxed = placarProperty.GetValue(confronto);
        if (placarBoxed is null)
        {
            return (null, null);
        }

        var scoreType = placarBoxed.GetType();
        var mandante = (int)scoreType.GetProperty("Mandante", BindingFlags.Public | BindingFlags.Instance)!.GetValue(placarBoxed)!;
        var visitante = (int)scoreType.GetProperty("Visitante", BindingFlags.Public | BindingFlags.Instance)!.GetValue(placarBoxed)!;

        return (mandante, visitante);
    }

    private static ClassificacaoFaseSnapshot MapClassificacaoFase(ClassificacaoFase classificacaoFase) =>
        new(
            classificacaoFase.FaseId,
            classificacaoFase.Classificacoes.Values.Select(MapClassificacao).ToList());

    private static ClassificacaoSnapshot MapClassificacao(Classificacao classificacao) =>
        new(
            classificacao.ClubeId,
            classificacao.Pontos,
            classificacao.Vitorias,
            classificacao.Empates,
            classificacao.Derrotas,
            classificacao.GolsPro,
            classificacao.GolsContra);

    private static EstatisticaJogadorSnapshot MapEstatisticaJogador(EstatisticaJogador estatistica) =>
        new(
            estatistica.JogadorId,
            estatistica.Gols,
            estatistica.Assistencias,
            estatistica.CartoesAmarelos,
            estatistica.CartoesVermelhos,
            estatistica.FaltasCometidas,
            estatistica.FaltasSofridas,
            estatistica.MinutosJogados);

    private static EstatisticaClubeSnapshot MapEstatisticaClube(EstatisticaClube estatistica) =>
        new(
            estatistica.ClubeId,
            estatistica.GolsPro,
            estatistica.GolsContra,
            estatistica.Finalizacoes,
            estatistica.Escanteios,
            estatistica.Faltas,
            estatistica.PosseTicksAcumulados,
            estatistica.PosseAproximadaPercentual);
}
