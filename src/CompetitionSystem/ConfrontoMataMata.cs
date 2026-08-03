using FutSimulator.Season;

namespace FutSimulator.CompetitionSystem;

/// <summary>
/// Agrega os um ou dois <see cref="Confronto"/>s (ida e, quando aplicável,
/// volta) que compõem um confronto de mata-mata entre dois clubes dentro de
/// uma <see cref="Fase"/>, e calcula o placar agregado (RF-19).
/// </summary>
/// <remarks>
/// O mando de campo do jogo de volta é sempre invertido em relação ao jogo de
/// ida — o clube mandante do jogo de ida (<see cref="ClubeAId"/>) é o
/// visitante do jogo de volta, e vice-versa (<see cref="ClubeBId"/>). Fases
/// configuradas como jogo único (<see cref="JogoUnico"/> = <c>true</c>, ex.:
/// final da Copa do Brasil) dispensam o jogo de volta — o placar agregado é
/// simplesmente o placar do jogo único.
///
/// Gol marcado fora de casa nunca é usado como critério de desempate do
/// agregado (RN-22) — este tipo expõe apenas o placar agregado bruto e a
/// constatação de empate (<see cref="EmpateAgregado"/>); a resolução de
/// empate via prorrogação/pênaltis é responsabilidade da Tarefa 7.11
/// (<c>MataMataOrquestrador</c>), que consome <see cref="EmpateAgregado"/>
/// para acionar a Match Engine.
/// </remarks>
public sealed class ConfrontoMataMata
{
    /// <summary>Fase a que este confronto de mata-mata pertence.</summary>
    public FaseId FaseId { get; }

    /// <summary>Clube mandante do jogo de ida (visitante do jogo de volta, se houver).</summary>
    public ClubeParticipanteId ClubeAId { get; }

    /// <summary>Clube visitante do jogo de ida (mandante do jogo de volta, se houver).</summary>
    public ClubeParticipanteId ClubeBId { get; }

    /// <summary>
    /// <c>true</c> quando esta fase é configurada como jogo único (ex.: final)
    /// — dispensa o jogo de volta e não força o modelo de ida/volta.
    /// </summary>
    public bool JogoUnico { get; }

    /// <summary>Jogo de ida (ou o único jogo, quando <see cref="JogoUnico"/>).</summary>
    public Confronto Jogo1 { get; }

    /// <summary>Jogo de volta, mando invertido. <c>null</c> quando <see cref="JogoUnico"/> ou ainda não registrado.</summary>
    public Confronto? Jogo2 { get; private set; }

    public ConfrontoMataMata(FaseId faseId, Confronto jogo1, bool jogoUnico)
    {
        ArgumentNullException.ThrowIfNull(jogo1);

        if (jogo1.FaseId != faseId)
        {
            throw new ArgumentException(
                "O jogo de ida deve pertencer à mesma fase informada.", nameof(jogo1));
        }

        FaseId = faseId;
        Jogo1 = jogo1;
        JogoUnico = jogoUnico;
        ClubeAId = jogo1.MandanteId;
        ClubeBId = jogo1.VisitanteId;
    }

    /// <summary>
    /// Registra o jogo de volta, com mando de campo invertido em relação ao
    /// jogo de ida. Não permitido quando <see cref="JogoUnico"/>.
    /// </summary>
    public void RegistrarJogoDeVolta(Confronto jogo2)
    {
        ArgumentNullException.ThrowIfNull(jogo2);

        if (JogoUnico)
        {
            throw new InvalidOperationException(
                "Fase configurada como jogo único não possui jogo de volta.");
        }

        if (jogo2.FaseId != FaseId)
        {
            throw new ArgumentException(
                "O jogo de volta deve pertencer à mesma fase do jogo de ida.", nameof(jogo2));
        }

        if (jogo2.MandanteId != ClubeBId || jogo2.VisitanteId != ClubeAId)
        {
            throw new ArgumentException(
                "O jogo de volta deve ter o mando de campo invertido em relação ao jogo de ida.",
                nameof(jogo2));
        }

        if (Jogo2 is not null)
        {
            throw new InvalidOperationException("Jogo de volta já registrado.");
        }

        Jogo2 = jogo2;
    }

    /// <summary>
    /// <c>true</c> quando todos os jogos necessários (apenas o jogo de ida, se
    /// <see cref="JogoUnico"/>; ida e volta, caso contrário) estão
    /// <see cref="StatusConfronto.Encerrado"/> e o placar agregado pode ser calculado.
    /// </summary>
    public bool ProntoParaApuracao =>
        Jogo1.Status == StatusConfronto.Encerrado
        && (JogoUnico || (Jogo2 is not null && Jogo2.Status == StatusConfronto.Encerrado));

    /// <summary>
    /// Placar agregado (gols de <see cref="ClubeAId"/>, gols de <see cref="ClubeBId"/>).
    /// Soma o placar do jogo de ida ao do jogo de volta (mando já invertido) —
    /// nunca considera gol marcado fora de casa como critério à parte (RN-22).
    /// </summary>
    public (int GolsClubeA, int GolsClubeB) PlacarAgregado()
    {
        if (!ProntoParaApuracao)
        {
            throw new InvalidOperationException(
                "Placar agregado só pode ser apurado após todos os jogos necessários estarem encerrados.");
        }

        var placar1 = Jogo1.Placar!.Value;
        int golsA = placar1.Mandante;
        int golsB = placar1.Visitante;

        if (!JogoUnico)
        {
            var placar2 = Jogo2!.Placar!.Value;
            // Jogo2: ClubeBId é mandante, ClubeAId é visitante (mando invertido).
            golsA += placar2.Visitante;
            golsB += placar2.Mandante;
        }

        return (golsA, golsB);
    }

    /// <summary>
    /// <c>true</c> quando o placar agregado termina empatado — aciona o fluxo
    /// de prorrogação/pênaltis (Tarefa 7.11), nunca resolvido por gol fora (RN-22).
    /// </summary>
    public bool EmpateAgregado()
    {
        var (golsA, golsB) = PlacarAgregado();
        return golsA == golsB;
    }

    /// <summary>
    /// Clube classificado pelo placar agregado. <c>null</c> quando o agregado
    /// está empatado — nesse caso, o classificado só é conhecido após a
    /// prorrogação/pênaltis (Tarefa 7.11), nunca por gol fora (RN-22).
    /// </summary>
    public ClubeParticipanteId? Classificado()
    {
        var (golsA, golsB) = PlacarAgregado();

        if (golsA == golsB)
        {
            return null;
        }

        return golsA > golsB ? ClubeAId : ClubeBId;
    }

    /// <summary>
    /// Clube classificado por prorrogação/pênaltis (<c>MataMataOrquestrador</c>,
    /// Tarefa 7.11), registrado quando <see cref="EmpateAgregado"/> é
    /// <c>true</c> e a Match Engine (<c>KnockoutRulesHandler</c>, Sprint 5)
    /// já resolveu a partida de desempate. <c>null</c> enquanto não registrado.
    /// </summary>
    public ClubeParticipanteId? ClassificadoPorDesempate { get; private set; }

    /// <summary>
    /// Registra o clube classificado pela partida de desempate (prorrogação
    /// e/ou pênaltis), já resolvida pela Match Engine (<c>MataMataOrquestrador</c>,
    /// Tarefa 7.11). Só é permitido quando <see cref="EmpateAgregado"/> é
    /// <c>true</c> — este tipo nunca decide sozinho quem avança em caso de
    /// empate, apenas registra o resultado já publicado pela Match Engine
    /// (RN-22: nenhuma lógica de desempate duplicada aqui).
    /// </summary>
    /// <param name="classificado">
    /// Clube classificado, obrigatoriamente <see cref="ClubeAId"/> ou
    /// <see cref="ClubeBId"/> — nunca um terceiro clube.
    /// </param>
    public void RegistrarClassificadoPorDesempate(ClubeParticipanteId classificado)
    {
        if (!EmpateAgregado())
        {
            throw new InvalidOperationException(
                "Classificado por desempate só pode ser registrado quando o placar agregado está empatado.");
        }

        if (classificado != ClubeAId && classificado != ClubeBId)
        {
            throw new ArgumentException(
                "O classificado por desempate deve ser um dos dois clubes deste confronto de mata-mata.",
                nameof(classificado));
        }

        if (ClassificadoPorDesempate is not null)
        {
            throw new InvalidOperationException("Classificado por desempate já foi registrado.");
        }

        ClassificadoPorDesempate = classificado;
    }

    /// <summary>
    /// Clube classificado deste confronto de mata-mata, considerando tanto o
    /// placar agregado (<see cref="Classificado"/>) quanto, em caso de
    /// empate, o classificado já resolvido pela partida de desempate
    /// (<see cref="ClassificadoPorDesempate"/>). Lança exceção se o agregado
    /// está empatado e a partida de desempate ainda não foi registrada.
    /// </summary>
    public ClubeParticipanteId ClassificadoFinal()
    {
        var classificadoPeloAgregado = Classificado();
        if (classificadoPeloAgregado is not null)
        {
            return classificadoPeloAgregado.Value;
        }

        return ClassificadoPorDesempate
            ?? throw new InvalidOperationException(
                "Placar agregado empatado e nenhum classificado por desempate foi registrado ainda.");
    }
}
