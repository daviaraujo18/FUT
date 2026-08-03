using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Estado mutável privado da partida. Apenas o assembly <c>MatchEngine</c>
/// pode criar ou modificar instâncias. Consumidores externos recebem
/// <see cref="MatchSnapshot"/> via <see cref="ClonarParaPercepcao"/>.
/// </summary>
internal sealed class MatchState
{
    // ---------------------------------------------------------------
    // Campos de estado — setters internal para mutação controlada
    // ---------------------------------------------------------------

    /// <summary>Estado atual da bola.</summary>
    public BallState Bola { get; internal set; }

    /// <summary>
    /// Array fixo de 22 jogadores.
    /// Índices 0-10: mandante; 11-21: visitante.
    /// </summary>
    public PlayerState[] Jogadores { get; }

    /// <summary>Placar atual.</summary>
    public Score Placar { get; internal set; }

    /// <summary>Relógio da partida.</summary>
    public Clock Relogio { get; internal set; }

    /// <summary>Clube com a posse de bola.</summary>
    public Possession Posse { get; internal set; }

    /// <summary>IDs dos reservas do mandante disponíveis para substituição.</summary>
    public JogadorId[] SubstitutosMandante { get; }

    /// <summary>IDs dos reservas do visitante disponíveis para substituição.</summary>
    public JogadorId[] SubstitutosVisitante { get; }

    /// <summary>Escalação do mandante (para consulta de cobradores, etc.).</summary>
    public Escalacao EscMandante { get; }

    /// <summary>Escalação do visitante (para consulta de cobradores, etc.).</summary>
    public Escalacao EscVisitante { get; }

    /// <summary>ID do clube mandante (para eventos e metadados de encerramento).</summary>
    public ClubeParticipanteId MandanteId { get; }

    /// <summary>ID do clube visitante (para eventos e metadados de encerramento).</summary>
    public ClubeParticipanteId VisitanteId { get; }

    /// <summary>
    /// Identificador da partida (derivado do <c>MatchSeed</c> de
    /// <see cref="MatchSetupRequest"/> — estável e independente da ordem de
    /// execução, L2), propagado a todo <see cref="EventoDePartida"/> gerado
    /// durante esta partida para permitir que assinantes de vida longa do
    /// <c>EventBus</c> (Stats/Debug) agrupem eventos corretamente por partida.
    /// </summary>
    public ulong MatchId { get; }

    /// <summary>
    /// Buffer de eventos gerados no tick corrente.
    /// É limpo a cada novo tick pelo MatchController.
    /// </summary>
    public List<EventoDePartida> EventosTickCorrente { get; }

    // ---------------------------------------------------------------
    // Construtor privado — apenas a factory Criar pode instanciar
    // ---------------------------------------------------------------

    private MatchState(
        BallState bola,
        PlayerState[] jogadores,
        Score placar,
        Clock relogio,
        Possession posse,
        JogadorId[] substitutosMandante,
        JogadorId[] substitutosVisitante,
        Escalacao escMandante,
        Escalacao escVisitante,
        ClubeParticipanteId mandanteId,
        ClubeParticipanteId visitanteId,
        ulong matchId)
    {
        Bola = bola;
        Jogadores = jogadores;
        Placar = placar;
        Relogio = relogio;
        Posse = posse;
        SubstitutosMandante = substitutosMandante;
        SubstitutosVisitante = substitutosVisitante;
        EscMandante = escMandante;
        EscVisitante = escVisitante;
        MandanteId = mandanteId;
        VisitanteId = visitanteId;
        MatchId = matchId;
        EventosTickCorrente = new List<EventoDePartida>();
    }

    // ---------------------------------------------------------------
    // Factory
    // ---------------------------------------------------------------

    /// <summary>
    /// Cria o <see cref="MatchState"/> inicial a partir do pedido de partida
    /// e das formações de cada clube.
    /// Posiciona os 22 jogadores em campo conforme sua posição tática
    /// e inicializa bola, placar, relógio e posse.
    /// </summary>
    internal static MatchState Criar(
        MatchSetupRequest request,
        Formacao formacaoMandante,
        Formacao formacaoVisitante,
        IRandomEngine random)
    {
        var jogadores = new PlayerState[22];

        // --- Posicionar mandante (índices 0-10) ---
        var slotsMandante = formacaoMandante.Slots.Take(11).ToArray();
        for (int i = 0; i < 11; i++)
        {
            var jogadorId = request.EscalacaoMandante.Titulares[i];
            var (x, y) = CalcularPosicaoInicial(slotsMandante[i].Posicao, isMandante: true, random);
            jogadores[i] = new PlayerState(jogadorId, x, y,
                velocidade: 0, direcao: 0, fadiga: 0,
                emCampo: true, suspenso: false);
        }

        // --- Posicionar visitante (índices 11-21) ---
        var slotsVisitante = formacaoVisitante.Slots.Take(11).ToArray();
        for (int i = 0; i < 11; i++)
        {
            var jogadorId = request.EscalacaoVisitante.Titulares[i];
            var (x, y) = CalcularPosicaoInicial(slotsVisitante[i].Posicao, isMandante: false, random);
            jogadores[11 + i] = new PlayerState(jogadorId, x, y,
                velocidade: 0, direcao: 0, fadiga: 0,
                emCampo: true, suspenso: false);
        }

        // Bola no centro do campo, parada, sem dono
        var bola = new BallState(
            X: 50, Y: 34,
            VelocidadeX: 0, VelocidadeY: 0,
            ComBola: false, UltimoToque: null);

        var placar = new Score(0, 0);
        var relogio = new Clock(5400, 0, 0, primeiroTempo: true);
        var posse = Possession.Nenhum;

        return new MatchState(
            bola, jogadores, placar, relogio, posse,
            request.EscalacaoMandante.Reservas,
            request.EscalacaoVisitante.Reservas,
            request.EscalacaoMandante,
            request.EscalacaoVisitante,
            request.MandanteId,
            request.VisitanteId,
            request.MatchSeed);
    }

    // ---------------------------------------------------------------
    // Snapshot público
    // ---------------------------------------------------------------

    /// <summary>
    /// Produz uma cópia imutável e pública do estado atual para consumo
    /// externo (Perception System, debug, etc.).
    /// </summary>
    internal MatchSnapshot ClonarParaPercepcao()
    {
        return new MatchSnapshot(
            Bola,
            (PlayerState[])Jogadores.Clone(),
            Placar,
            Relogio,
            Posse);
    }

    // ---------------------------------------------------------------
    // Posicionamento inicial simplificado
    // ---------------------------------------------------------------

    /// <summary>
    /// Calcula posição (X, Y) inicial de um jogador conforme sua posição
    /// tática e lado do campo.
    /// </summary>
    private static (double x, double y) CalcularPosicaoInicial(
        Posicao posicao, bool isMandante, IRandomEngine random)
    {
        // Eixo X: distribuição por posição (mais defensivo = menor X para mandante)
        double baseX = posicao switch
        {
            Posicao.Goleiro => 10.0,
            Posicao.Zagueiro => 15.0,
            Posicao.LateralDireito => 18.0,
            Posicao.LateralEsquerdo => 18.0,
            Posicao.VolanteDefensivo => 22.0,
            Posicao.Meia => 24.0,
            Posicao.MeiaAtacante => 26.0,
            Posicao.PontaDireita => 26.0,
            Posicao.PontaEsquerda => 26.0,
            Posicao.CentroAvante => 28.0,
            _ => 20.0
        };

        // Visitante espelha no eixo X (100 - baseX)
        double x = isMandante ? baseX : 100.0 - baseX;

        // Pequena variação aleatória (±2) para não parecer robótico
        x += random.NextDouble() * 4.0 - 2.0;
        x = Math.Clamp(x, isMandante ? 8.0 : 68.0, isMandante ? 32.0 : 92.0);

        // Eixo Y: faixa específica por posição
        var (yMin, yMax) = posicao switch
        {
            Posicao.Goleiro => (45.0, 55.0),
            Posicao.Zagueiro => (30.0, 70.0),
            Posicao.LateralDireito => (0.0, 15.0),
            Posicao.LateralEsquerdo => (53.0, 68.0),
            Posicao.VolanteDefensivo => (35.0, 65.0),
            Posicao.Meia => (30.0, 70.0),
            Posicao.MeiaAtacante => (35.0, 65.0),
            Posicao.PontaDireita => (0.0, 20.0),
            Posicao.PontaEsquerda => (48.0, 68.0),
            Posicao.CentroAvante => (30.0, 70.0),
            _ => (30.0, 70.0)
        };

        // Y aleatório dentro da faixa específica da posição, com ±5 de variação
        double y = yMin + random.NextDouble() * (yMax - yMin);
        y += random.NextDouble() * 10.0 - 5.0;
        y = Math.Clamp(y, 0.0, 68.0);

        return (x, y);
    }
}
