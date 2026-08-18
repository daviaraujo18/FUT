using FutSimulator.Core;
using FutSimulator.Season;

namespace FutSimulator.MatchEngine;

internal enum SetPieceTipo
{
    Nenhum,
    Escanteio,
    Lateral,
    TiroDeMeta
}

internal sealed class SetPieceResolver
{
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;

    private static int? EncontrarIndice(JogadorId? id, PlayerState[] jogadores)
    {
        if (id is null) return null;
        for (int i = 0; i < 22; i++)
            if (jogadores[i].EmCampo && jogadores[i].Id == id)
                return i;
        return null;
    }

    /// <summary>
    /// Sobrecarga sem metadados de debug (modo normal). Mantida para compatibilidade
    /// de assinatura com o contrato original (T5.7).
    /// </summary>
    public (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) Resolver(
        PlayerState[] jogadores,
        BallState bola,
        Clock relogio,
        long timestamp)
    {
        return Resolver(jogadores, bola, relogio, timestamp, modoDebug: false, matchId: 0);
    }

    /// <summary>
    /// Sobrecarga com debug e <c>matchId</c> (contrato original T5.12/Bug Fixes
    /// Round 2) — sem identificação de clube nos eventos (BF9-5 é aplicado
    /// apenas quando <paramref name="mandanteId"/>/<paramref name="visitanteId"/>
    /// são informados). Mantida para compatibilidade de assinatura (testes de
    /// reflexão refletem exatamente estes 6 parâmetros).
    /// </summary>
    public (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) Resolver(
        PlayerState[] jogadores,
        BallState bola,
        Clock relogio,
        long timestamp,
        bool modoDebug,
        ulong matchId)
    {
        return Resolver(jogadores, bola, relogio, timestamp, modoDebug, matchId, mandanteId: null, visitanteId: null);
    }

    public (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) Resolver(
        PlayerState[] jogadores,
        BallState bola,
        Clock relogio,
        long timestamp,
        bool modoDebug,
        ulong matchId,
        ClubeParticipanteId? mandanteId,
        ClubeParticipanteId? visitanteId)
    {
        var eventos = new List<EventoDePartida>();

        bool dentro = bola.X > CampoXMin && bola.X < CampoXMax
                     && bola.Y > CampoYMin && bola.Y < CampoYMax;
        if (dentro)
            return (SetPieceTipo.Nenhum, bola, Possession.Nenhum, eventos);

        bool primeiroTempo = relogio.PrimeiroTempo;
        bool mandanteAtacaDireita = primeiroTempo;

        if (bola.Y <= CampoYMin || bola.Y >= CampoYMax)
            return ResolverLateral(jogadores, bola, timestamp, eventos, modoDebug, matchId, mandanteId, visitanteId);

        return ResolverFundo(jogadores, bola, mandanteAtacaDireita, timestamp, eventos, modoDebug, matchId, mandanteId, visitanteId);
    }

    private (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) ResolverLateral(
        PlayerState[] jogadores,
        BallState bola,
        long timestamp,
        List<EventoDePartida> eventos,
        bool modoDebug,
        ulong matchId,
        ClubeParticipanteId? mandanteId,
        ClubeParticipanteId? visitanteId)
    {
        double posY = bola.Y <= CampoYMin ? CampoYMin : CampoYMax;
        double posX = Math.Clamp(bola.X, CampoXMin, CampoXMax);

        var novaBola = new BallState(posX, posY, 0, 0, false, null);

        int? indiceUltimoToque = EncontrarIndice(bola.UltimoToque, jogadores);

        bool outroTime = indiceUltimoToque.HasValue
            ? indiceUltimoToque.Value < 11 // mandante touched last -> visitante gets it
            : false;

        Possession novaPosse = outroTime ? Possession.Visitante : Possession.Mandante;

        eventos.Add(new EventoDePartida(
            timestamp,
            TipoEvento.Lateral,
            autorId: null,
            alvoId: null,
            clubeId: novaPosse == Possession.Mandante ? mandanteId : visitanteId,
            posX: posX,
            posY: posY,
            descricao: $"Lateral para o {(novaPosse == Possession.Mandante ? "mandante" : "visitante")}.",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["pos_x"] = posX,
                ["pos_y"] = posY,
                ["time_cobra"] = novaPosse == Possession.Mandante ? "mandante" : "visitante",
                ["tipo_reinicio"] = "lateral"
            } : null,
            matchId: matchId));

        return (SetPieceTipo.Lateral, novaBola, novaPosse, eventos);
    }

    private (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) ResolverFundo(
        PlayerState[] jogadores,
        BallState bola,
        bool mandanteAtacaDireita,
        long timestamp,
        List<EventoDePartida> eventos,
        bool modoDebug,
        ulong matchId,
        ClubeParticipanteId? mandanteId,
        ClubeParticipanteId? visitanteId)
    {
        int? indiceUltimoToque = EncontrarIndice(bola.UltimoToque, jogadores);

        if (!indiceUltimoToque.HasValue)
            return (SetPieceTipo.Nenhum, bola, Possession.Nenhum, eventos);

        bool ultimoToqueMandante = indiceUltimoToque.Value < 11;
        bool bolaNoLadoDireito = bola.X >= CampoXMax;

        // The team defending THIS goal line
        bool defensorMandante = bolaNoLadoDireito != mandanteAtacaDireita;
        // Did the attacking team for THIS line touch last?
        bool ultimoToqueEAtaque = ultimoToqueMandante == !defensorMandante;

        if (ultimoToqueEAtaque)
        {
            // IFAB Leis 16/17: último toque do ATACANTE na linha de fundo do ataque
            // → TIRO DE META cobrado pelo defensor da linha.
            return ResolverTiroDeMeta(bolaNoLadoDireito, defensorMandante, timestamp, eventos, modoDebug, matchId, mandanteId, visitanteId);
        }
        else
        {
            // Último toque do DEFENSOR → ESCANTEIO para o time atacante da linha.
            return ResolverEscanteio(bola, !defensorMandante, mandanteAtacaDireita,
                timestamp, eventos, modoDebug, matchId, mandanteId, visitanteId);
        }
    }

    private (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) ResolverEscanteio(
        BallState bola,
        bool atacanteMandante,
        bool mandanteAtacaDireita,
        long timestamp,
        List<EventoDePartida> eventos,
        bool modoDebug,
        ulong matchId,
        ClubeParticipanteId? mandanteId,
        ClubeParticipanteId? visitanteId)
    {
        // Escanteio é do time ATACANTE da linha de fundo onde a bola saiu (IFAB Lei 17),
        // no canto do lado que esse time ataca, no quadrante de onde a bola saiu.
        bool atacaDireita = atacanteMandante ? mandanteAtacaDireita : !mandanteAtacaDireita;
        double posX = atacaDireita ? CampoXMax : CampoXMin;
        double posY = bola.Y >= 34 ? CampoYMax : CampoYMin;

        var novaBola = new BallState(posX, posY, 0, 0, false, null);
        Possession novaPosse = atacanteMandante ? Possession.Mandante : Possession.Visitante;

        eventos.Add(new EventoDePartida(
            timestamp,
            TipoEvento.Escanteio,
            autorId: null,
            alvoId: null,
            clubeId: novaPosse == Possession.Mandante ? mandanteId : visitanteId,
            posX: posX,
            posY: posY,
            descricao: $"Escanteio para o {(novaPosse == Possession.Mandante ? "mandante" : "visitante")}.",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["pos_x"] = posX,
                ["pos_y"] = posY,
                ["time_cobra"] = novaPosse == Possession.Mandante ? "mandante" : "visitante",
                ["tipo_reinicio"] = "escanteio"
            } : null,
            matchId: matchId));

        return (SetPieceTipo.Escanteio, novaBola, novaPosse, eventos);
    }

    private (SetPieceTipo Tipo, BallState NovaBola, Possession NovaPosse,
            List<EventoDePartida> Eventos) ResolverTiroDeMeta(
        bool bolaNoLadoDireito,
        bool defensorMandante,
        long timestamp,
        List<EventoDePartida> eventos,
        bool modoDebug,
        ulong matchId,
        ClubeParticipanteId? mandanteId,
        ClubeParticipanteId? visitanteId)
    {
        // O defensor cobra da própria linha de fundo (a linha onde a bola saiu).
        double posX = bolaNoLadoDireito ? 95.0 : 5.0;
        double posY = 34.0;

        var novaBola = new BallState(posX, posY, 0, 0, false, null);
        Possession novaPosse = defensorMandante ? Possession.Mandante : Possession.Visitante;

        eventos.Add(new EventoDePartida(
            timestamp,
            TipoEvento.TiroDeMeta,
            autorId: null,
            alvoId: null,
            clubeId: novaPosse == Possession.Mandante ? mandanteId : visitanteId,
            posX: posX,
            posY: posY,
            descricao: $"Tiro de meta para o {(novaPosse == Possession.Mandante ? "mandante" : "visitante")}.",
            metadata: modoDebug ? new Dictionary<string, object>
            {
                ["pos_x"] = posX,
                ["pos_y"] = posY,
                ["time_cobra"] = novaPosse == Possession.Mandante ? "mandante" : "visitante",
                ["tipo_reinicio"] = "tiro_de_meta"
            } : null,
            matchId: matchId));

        return (SetPieceTipo.TiroDeMeta, novaBola, novaPosse, eventos);
    }
}
