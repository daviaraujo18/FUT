using FutSimulator.Core;

namespace FutSimulator.MatchEngine;

/// <summary>
/// Sistema de decisão placeholder (Sprint 4) que usa <see cref="IRandomEngine"/>
/// para sortear ações com base em probabilidades fixas.
/// <para>
/// Jogador COM a bola: 40% passe, 30% conduzir, 20% finalizar (se ≤35u do gol), 10% virar.
/// Jogador SEM a bola: 50% mover à bola, 30% ocupar espaço, 20% marcar.
/// </para>
/// </summary>
internal sealed class PlaceholderDecisionSystem : IDecisionSystem
{
    private const double CampoXMin = 0.0;
    private const double CampoXMax = 100.0;
    private const double CampoYMin = 0.0;
    private const double CampoYMax = 68.0;
    private const double GolCentroY = 50.0;
    private const double DistanciaMaximaFinalizacao = 35.0;

    public DecisaoJogador Decidir(PerceptionContext contexto, IRandomEngine random)
    {
        if (contexto.BolaEstaPropriaPosse)
            return DecidirComBola(contexto, random);
        else
            return DecidirSemBola(contexto, random);
    }

    private DecisaoJogador DecidirComBola(PerceptionContext contexto, IRandomEngine random)
    {
        double sorteio = random.NextDouble();

        if (sorteio < 0.40)
            return DecidirPasse(contexto, random);
        else if (sorteio < 0.70)
            return DecidirConduzir(contexto, random);
        else if (sorteio < 0.90)
        {
            if (contexto.DistanciaGolAdversario <= DistanciaMaximaFinalizacao)
                return DecidirFinalizar(contexto, random);
            else
                return DecidirConduzir(contexto, random);
        }
        else
            return DecidirVirar(contexto);
    }

    private DecisaoJogador DecidirSemBola(PerceptionContext contexto, IRandomEngine random)
    {
        double sorteio = random.NextDouble();

        if (sorteio < 0.50)
            return DecidirMoverBola(contexto, random);
        else if (sorteio < 0.80)
            return DecidirOcuparEspaco(contexto, random);
        else
            return DecidirMarcar(contexto, random);
    }

    private DecisaoJogador DecidirPasse(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = contexto.AtacaDireita ? CampoXMax : CampoXMin;
        double dx = golAdvX - contexto.PosX;
        double dy = GolCentroY - contexto.PosY;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double fracao = 0.4 + random.NextDouble() * 0.2;
        double desvioY = (random.NextDouble() - 0.5) * 20.0;
        double alvoX = contexto.PosX + dx * fracao;
        double alvoY = contexto.PosY + dy * fracao + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Passe, alvoX, alvoY, 0.7);
    }

    private DecisaoJogador DecidirConduzir(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = contexto.AtacaDireita ? CampoXMax : CampoXMin;
        double desvioY = (random.NextDouble() - 0.5) * 10.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Conduzir, golAdvX, alvoY, 0.8);
    }

    private DecisaoJogador DecidirFinalizar(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = contexto.AtacaDireita ? CampoXMax : CampoXMin;
        double desvioY = (random.NextDouble() - 0.5) * 8.0;
        double alvoY = Math.Clamp(GolCentroY + desvioY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Finalizar, golAdvX, alvoY, 1.0);
    }

    private DecisaoJogador DecidirVirar(PerceptionContext contexto)
    {
        return new DecisaoJogador(TipoAcao.Virar, contexto.PosX, contexto.PosY, 0.0);
    }

    private DecisaoJogador DecidirMoverBola(PerceptionContext contexto, IRandomEngine random)
    {
        double direcao = contexto.DirecaoBola;
        double distancia = Math.Min(contexto.DistanciaBola, 15.0);
        double alvoX = contexto.PosX + Math.Cos(direcao) * distancia;
        double alvoY = contexto.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        double intensidade = 0.6 + random.NextDouble() * 0.3;
        return new DecisaoJogador(TipoAcao.MoverBola, alvoX, alvoY, intensidade);
    }

    private DecisaoJogador DecidirOcuparEspaco(PerceptionContext contexto, IRandomEngine random)
    {
        double golAdvX = contexto.AtacaDireita ? CampoXMax : CampoXMin;
        double fracao = 0.3 + random.NextDouble() * 0.2;
        double dx = golAdvX - contexto.PosX;
        double desvioY = (random.NextDouble() - 0.5) * 15.0;
        double alvoX = contexto.PosX + dx * fracao;
        double alvoY = contexto.PosY + desvioY;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.OcuparEspaco, alvoX, alvoY, 0.5);
    }

    private DecisaoJogador DecidirMarcar(PerceptionContext contexto, IRandomEngine random)
    {
        double direcao = contexto.DirecaoBola;
        double distancia = Math.Min(contexto.DistanciaBola, 12.0);
        double alvoX = contexto.PosX + Math.Cos(direcao) * distancia;
        double alvoY = contexto.PosY + Math.Sin(direcao) * distancia;
        alvoX = Math.Clamp(alvoX, CampoXMin, CampoXMax);
        alvoY = Math.Clamp(alvoY, CampoYMin, CampoYMax);
        return new DecisaoJogador(TipoAcao.Marcar, alvoX, alvoY, 0.7);
    }

}
