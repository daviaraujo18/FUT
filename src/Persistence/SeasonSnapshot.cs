using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;

namespace FutSimulator.Persistence;

/// <summary>
/// Estado completo e auto-suficiente de uma temporada em andamento (Season +
/// Competitions + Standings + Stats + Elencos + TeamIdentity + Escalações),
/// versionado explicitamente via <see cref="SchemaVersion"/> (RF-23, NFR-08,
/// NFR-09, ADR-003).
/// </summary>
/// <remarks>
/// <para>
/// <b>Modelo de dados dedicado, não os tipos de domínio diretamente:</b>
/// vários tipos de domínio consumidos aqui (<see cref="Formacao"/>,
/// <see cref="TeamIdentity"/>, <see cref="Escalacao"/>) têm construtores
/// privados e só são criados via factories que validam invariantes (ex.:
/// <c>Escalacao.Criar</c> exige exatamente 11 titulares) — o
/// <c>System.Text.Json</c> não consegue desserializar diretamente para esses
/// tipos (não há construtor público correspondente). Por isso, este arquivo
/// define um conjunto de records de snapshot próprios, com construtores
/// públicos e apenas dados (sem validação de invariante de negócio), que
/// espelham a forma desses tipos — a validação/reconstrução do agregado de
/// domínio a partir do snapshot é responsabilidade do save/load (Tarefas
/// 8.8/8.9), não deste modelo.
/// </para>
/// <para>
/// Tipos de identidade fortemente tipados (<see cref="ClubeParticipanteId"/>,
/// <see cref="TemporadaId"/>, <see cref="FaseId"/>, <see cref="RodadaId"/>,
/// <see cref="ConfrontoId"/>, <see cref="JogadorId"/>, <see cref="ClubeId"/>)
/// e tipos de dado de mundo já comprovadamente serializáveis pelo
/// <c>DataLoader</c> (<see cref="Clube"/>, <see cref="Jogador"/>,
/// <see cref="CompetitionConfig"/>) são reutilizados diretamente — nenhuma
/// duplicação desnecessária. Já <see cref="Classificacao"/>,
/// <see cref="EstatisticaJogador"/> e <see cref="EstatisticaClube"/> (de
/// <c>Stats</c>) são <c>readonly record struct</c> e, apesar de terem
/// construtor público, o <c>System.Text.Json</c> não os desserializa de
/// forma confiável (ambiguidade entre o construtor com parâmetros e o
/// construtor sem parâmetros implícito de todo <c>struct</c>) — por isso têm
/// snapshots próprios (<see cref="ClassificacaoSnapshot"/>,
/// <see cref="EstatisticaJogadorSnapshot"/>, <see cref="EstatisticaClubeSnapshot"/>),
/// mesmo padrão já usado para <see cref="Formacao"/>/<see cref="TeamIdentity"/>/<see cref="Escalacao"/>.
/// </para>
/// <para>
/// <b>Nunca referencia a Match Engine (RN-06, ADR-003):</b> nenhum tipo deste
/// arquivo, direto ou indiretamente, referencia <c>MatchState</c>,
/// <c>BallState</c>, <c>PlayerStates</c> ou qualquer tipo <c>internal</c> do
/// assembly <c>MatchEngine</c> — o placar de um confronto encerrado é
/// representado por dois inteiros simples (<see cref="ConfrontoSnapshot.GolsMandante"/>/
/// <see cref="ConfrontoSnapshot.GolsVisitante"/>), nunca pelo tipo
/// <c>MatchEngine.Score</c>. O assembly <c>Persistence</c> nem sequer possui
/// uma referência de projeto para <c>MatchEngine</c> — a única forma de um
/// tipo do <c>MatchEngine</c> aparecer aqui seria por acidente de assinatura,
/// o que o teste de reflexão de <c>SeasonSnapshotTests</c> confirma que não
/// ocorre.
/// </para>
/// </remarks>
public sealed record SeasonSnapshot(
    int SchemaVersion,
    TemporadaSnapshot Temporada,
    IReadOnlyList<ClubeParticipanteSnapshot> Clubes,
    IReadOnlyList<FaseSnapshot> Fases,
    IReadOnlyList<ClassificacaoFaseSnapshot> Classificacoes,
    IReadOnlyList<EstatisticaJogadorSnapshot> EstatisticasJogadores,
    IReadOnlyList<EstatisticaClubeSnapshot> EstatisticasClubes,
    IReadOnlyList<ConfrontoMataMataSnapshot> ConfrontosMataMata,
    CalendarioOrquestracaoSnapshot? Orquestracao,
    IReadOnlyList<EventoDePartidaSnapshot> EventosAcumulados,
    SeasonRecordsSnapshot? Records);

/// <summary>
/// Snapshot de um <c>EventoDePartida</c> do log acumulado de uma temporada
/// (correção pós-Sprint 9, Bug Finder BF9-12): permite persistir o log
/// completo até o save para que, após o load, rankings/estatísticas derivadas
/// (Tarefa 9.2/9.3) e o estado da Match Engine-independente continuem exatos
/// (RF-25). <b>Nunca referencia a Match Engine (RN-06, ADR-003):</b> o tipo
/// do evento é representado pelo <see cref="string"/> <c>Tipo</c> (nome do
/// enum <c>TipoEvento</c> do <c>MatchEngine</c>, reconvertido via
/// <c>Enum.Parse</c> pelo consumidor) e o metadata é achatado em
/// <c>Dictionary&lt;string,string&gt;</c> (valores via <c>ToString()</c> —
/// os consumidores de Stats leem apenas strings, ex.: <c>"jogador_entrada"</c>
/// e <c>"tipo"=="penalti_disputa"</c>; evita a conversão ambígua de
/// <c>JsonElement</c> no round-trip).
/// </summary>
public sealed record EventoDePartidaSnapshot(
    long TimestampTick,
    string Tipo,
    JogadorId? AutorId,
    JogadorId? AlvoId,
    ClubeParticipanteId? ClubeId,
    ulong MatchId,
    double PosX,
    double PosY,
    string Descricao,
    IReadOnlyDictionary<string, string>? Metadata);

/// <summary>
/// Snapshot de <see cref="Stats.SeasonRecords"/> (correção pós-Sprint 9,
/// Bug Finder BF9-12): persistir os recordes de temporada em andamento
/// (RF-25) exige capturar não apenas os recordes derivados, mas também os
/// dicionários internos de acumulação incremental (<c>RegistrarPartida</c>
/// nunca reprocessa partidas anteriores — RN-09). Os dicionários são
/// achatados em listas de pares (<see cref="SequenciaClubeSnapshot"/>/
/// <see cref="GolsJogadorSnapshot"/>), pois o <c>System.Text.Json</c> não
/// serializa dicionários com chave de identidade fortemente tipada sem
/// conversores customizados (mesmo critério de aceite da Tarefa 8.7).
/// </summary>
public sealed record SeasonRecordsSnapshot(
    int MaiorGoleadaDiferenca,
    ClubeParticipanteId? MaiorGoleadaVencedorId,
    ClubeParticipanteId? MaiorGoleadaPerdedorId,
    int MaiorGoleadaGolsVencedor,
    int MaiorGoleadaGolsPerdedor,
    ClubeParticipanteId? MaiorSequenciaVitoriasClubeId,
    int MaiorSequenciaVitorias,
    ClubeParticipanteId? MaiorSequenciaInvencibilidadeClubeId,
    int MaiorSequenciaInvencibilidade,
    JogadorId? ArtilheiroParcialId,
    int ArtilheiroParcialGols,
    IReadOnlyList<SequenciaClubeSnapshot> SequenciasVitoriasEmAndamento,
    IReadOnlyList<SequenciaClubeSnapshot> SequenciasInvencibilidadeEmAndamento,
    IReadOnlyList<GolsJogadorSnapshot> GolsPorJogador);

/// <summary>Par (clube, valor) de uma sequência em andamento de <see cref="SeasonRecords"/>.</summary>
public sealed record SequenciaClubeSnapshot(ClubeParticipanteId ClubeId, int Valor);

/// <summary>Par (jogador, gols) da acumulação de artilharia de <see cref="SeasonRecords"/>.</summary>
public sealed record GolsJogadorSnapshot(JogadorId JogadorId, int Gols);

/// <summary>Snapshot dos dados de <see cref="Temporada"/> (RF-23).</summary>
public sealed record TemporadaSnapshot(
    TemporadaId Id,
    ulong Seed,
    SeasonState Estado,
    DateTime DataDeCriacao);

/// <summary>
/// Snapshot de um <see cref="ClubeParticipante"/>: elenco, formação,
/// TeamIdentity e escalação (quando já definidas).
/// </summary>
public sealed record ClubeParticipanteSnapshot(
    ClubeParticipanteId Id,
    Clube Clube,
    string FormacaoNome,
    IReadOnlyList<Jogador> Elenco,
    TeamIdentitySnapshot? TeamIdentity,
    EscalacaoSnapshot? Escalacao);

/// <summary>
/// Snapshot de <see cref="Season.TeamIdentity"/> — mesmos campos, sem a
/// validação/normalização (clamp 0-100) feita pela factory
/// <c>TeamIdentity.Criar</c>, que é reaplicada na reconstrução (Tarefa 8.9).
/// </summary>
public sealed record TeamIdentitySnapshot(
    VisaoTatica VisaoTatica,
    IReadOnlyDictionary<int, FuncaoIndividual> FuncoesIndividuais,
    int Pressao,
    int LinhaDefensiva,
    int Amplitude,
    int Ritmo,
    Construcao Construcao,
    Transicao Transicao);

/// <summary>
/// Snapshot de <see cref="Season.Escalacao"/> — mesmos campos, sem a
/// validação de invariantes (11 titulares, 9 reservas, etc.) feita pela
/// factory <c>Escalacao.Criar</c>, que é reaplicada na reconstrução (Tarefa 8.9).
/// </summary>
public sealed record EscalacaoSnapshot(
    IReadOnlyList<JogadorId> Titulares,
    IReadOnlyList<JogadorId> Reservas,
    JogadorId Capitao,
    JogadorId? CobradorPenalti,
    JogadorId? CobradorFaltas,
    JogadorId? CobradorEscanteios);

/// <summary>
/// Snapshot de uma <see cref="Fase"/> do calendário, com todas as suas
/// <see cref="RodadaSnapshot"/> já geradas.
/// </summary>
public sealed record FaseSnapshot(
    FaseId Id,
    string Nome,
    CompetitionConfig CompetitionConfig,
    int Indice,
    IReadOnlyList<RodadaSnapshot> Rodadas);

/// <summary>Snapshot de uma <see cref="Rodada"/>: seus confrontos simultâneos.</summary>
public sealed record RodadaSnapshot(
    RodadaId Id,
    int Indice,
    IReadOnlyList<ConfrontoSnapshot> Confrontos);

/// <summary>
/// Snapshot de um <see cref="Confronto"/>, com o placar já registrado (quando
/// <see cref="Status"/> for <see cref="StatusConfronto.Encerrado"/>)
/// representado por dois inteiros simples — nunca pelo tipo
/// <c>MatchEngine.Score</c> (RN-06, ADR-003).
/// </summary>
public sealed record ConfrontoSnapshot(
    ConfrontoId Id,
    ClubeParticipanteId MandanteId,
    ClubeParticipanteId VisitanteId,
    string CompeticaoNome,
    FaseId FaseId,
    int RodadaIndice,
    int? GolsMandante,
    int? GolsVisitante,
    StatusConfronto Status);

/// <summary>
/// Snapshot da classificação de pontos corridos de uma fase
/// (<see cref="ClassificacaoFase"/>), como uma lista simples de
/// <see cref="ClassificacaoSnapshot"/> — nunca um dicionário indexado por
/// <see cref="ClubeParticipanteId"/> (que exigiria um conversor de chave de
/// dicionário customizado no <c>System.Text.Json</c>, o critério de aceite
/// da Tarefa 8.7 pede o oposto: serializável sem conversores complexos).
/// </summary>
public sealed record ClassificacaoFaseSnapshot(
    FaseId FaseId,
    IReadOnlyList<ClassificacaoSnapshot> Classificacoes);

/// <summary>
/// Snapshot de <see cref="Stats.Classificacao"/>. Não reutiliza o tipo de
/// <c>Stats</c> diretamente: é um <c>readonly record struct</c> e, por ser
/// <c>struct</c>, o <c>System.Text.Json</c> não seleciona de forma confiável
/// o construtor público com parâmetros em vez do construtor sem parâmetros
/// implícito de todo <c>struct</c> — na prática, a desserialização silenciosamente
/// produzia uma instância zerada em vez de invocar o construtor com os
/// valores do JSON. Records de classe (como este) não têm essa ambiguidade.
/// </summary>
public sealed record ClassificacaoSnapshot(
    ClubeParticipanteId ClubeId,
    int Pontos,
    int Vitorias,
    int Empates,
    int Derrotas,
    int GolsPro,
    int GolsContra);

/// <summary>
/// Snapshot de <see cref="Stats.EstatisticaJogador"/> — mesmo motivo de
/// <see cref="ClassificacaoSnapshot"/> (o tipo de origem é <c>readonly record
/// struct</c>, sujeito à mesma ambiguidade de construtor na desserialização).
/// </summary>
public sealed record EstatisticaJogadorSnapshot(
    JogadorId JogadorId,
    int Gols,
    int Assistencias,
    int CartoesAmarelos,
    int CartoesVermelhos,
    int FaltasCometidas,
    int FaltasSofridas,
    int MinutosJogados);

/// <summary>
/// Snapshot de <see cref="Stats.EstatisticaClube"/> — mesmo motivo de
/// <see cref="ClassificacaoSnapshot"/> (o tipo de origem é <c>readonly record
/// struct</c>, sujeito à mesma ambiguidade de construtor na desserialização).
/// </summary>
public sealed record EstatisticaClubeSnapshot(
    ClubeParticipanteId ClubeId,
    int GolsPro,
    int GolsContra,
    int Finalizacoes,
    int Escanteios,
    int Faltas,
    long PosseTicksAcumulados,
    double PosseAproximadaPercentual);

/// <summary>
/// Snapshot de um <see cref="ConfrontoMataMata"/> (Correção pós-Sprint 8,
/// Bug Finder — débito crítico de fechamento): captura o agrupamento
/// ida/volta (via os <see cref="ConfrontoId"/> dos jogos, nunca os objetos
/// <see cref="Confronto"/> diretamente — evita duplicar dados já cobertos por
/// <see cref="ConfrontoSnapshot"/> em <see cref="FaseSnapshot"/>) e, acima de
/// tudo, <see cref="ConfrontoMataMata.ClassificadoPorDesempate"/> (RN-22) —
/// o único dado deste tipo que não é derivável de nenhum outro lugar do
/// snapshot, pois é produzido por uma partida de desempate separada
/// (<c>MataMataOrquestrador</c>) cujo resultado nunca é escrito de volta no
/// <see cref="Confronto"/> original.
/// </summary>
public sealed record ConfrontoMataMataSnapshot(
    FaseId FaseId,
    ClubeParticipanteId ClubeAId,
    ClubeParticipanteId ClubeBId,
    bool JogoUnico,
    ConfrontoId Jogo1Id,
    ConfrontoId? Jogo2Id,
    ClubeParticipanteId? ClassificadoPorDesempate);

/// <summary>
/// Snapshot do estado de orquestração/cursores de <c>App.SeasonCalendario</c>
/// (Correção pós-Sprint 8, Bug Finder — débito crítico de fechamento):
/// quais rodadas/fases de cada um dos três torneios já foram processadas.
/// Definido em <c>Persistence</c> exclusivamente com tipos primitivos e de
/// domínio já conhecidos (nunca referenciando o tipo <c>App.SeasonCalendario</c>
/// em si — <c>Persistence</c> não tem, e não deve ganhar, uma referência de
/// projeto para <c>App</c>, que é quem consome/produz este snapshot através
/// de um mapeamento próprio) — mero contêiner de dados, mesmo espírito dos
/// demais snapshots deste arquivo.
/// </summary>
public sealed record CalendarioOrquestracaoSnapshot(
    int BrasileiraoCursor,
    int FaseCopaDoBrasilAtualIndice,
    int CopaDoBrasilCursor,
    int LibertadoresGruposCursor,
    bool LibertadoresGruposResolvidos,
    int FaseMataMataLibertadoresAtualIndice,
    int LibertadoresMataMataCursor,
    ClubeParticipanteId? CampeaoCopaDoBrasil,
    ClubeParticipanteId? CampeaoLibertadores,
    IReadOnlyList<IReadOnlyList<ClubeParticipanteId>> GruposLibertadores);
