using FutSimulator.Core;

namespace FutSimulator.Season;

/// <summary>
/// Comando estrutural que representa a intenção do treinador de substituir um
/// jogador titular por um reserva durante uma partida.
///
/// <para>
/// Ver nota de escopo em <see cref="IMatchCommand"/>: este tipo apenas valida a
/// intenção contra a <see cref="Season.Escalacao"/> vigente (RN-06) — nunca
/// aplica a substituição a nenhuma partida real. O wiring tick-a-tick que
/// consumiria este comando durante a execução é débito formal da Sprint 11.
/// </para>
/// </summary>
public readonly record struct SubstituicaoCommand : IMatchCommand
{
    /// <summary>Minuto (ou contexto equivalente) mínimo aceito para a solicitação.</summary>
    public const int MinutoMinimo = 0;

    /// <summary>
    /// Minuto máximo aceito — cobre os 90 minutos regulamentares mais os dois
    /// tempos de prorrogação (RN de mata-mata, <see cref="Season"/>/Match Engine
    /// Sprint 5), sem exigir conhecimento do estado real da partida.
    /// </summary>
    public const int MinutoMaximo = 120;

    public JogadorId JogadorQueSai { get; }
    public JogadorId JogadorQueEntra { get; }
    public int Minuto { get; }

    private SubstituicaoCommand(JogadorId jogadorQueSai, JogadorId jogadorQueEntra, int minuto)
    {
        JogadorQueSai = jogadorQueSai;
        JogadorQueEntra = jogadorQueEntra;
        Minuto = minuto;
    }

    /// <summary>
    /// Cria e valida estruturalmente um comando de substituição contra a
    /// <paramref name="escalacaoAtual"/> — pura função de validação, sem
    /// exigir nenhuma partida em execução (RN-06).
    /// </summary>
    public static Result<SubstituicaoCommand> Criar(
        Escalacao escalacaoAtual,
        JogadorId jogadorQueSai,
        JogadorId jogadorQueEntra,
        int minuto)
    {
        if (jogadorQueSai == default)
            return Error.From("JOGADOR_QUE_SAI_DEFAULT",
                "O jogador que sai deve ter um JogadorId válido.");

        if (jogadorQueEntra == default)
            return Error.From("JOGADOR_QUE_ENTRA_DEFAULT",
                "O jogador que entra deve ter um JogadorId válido.");

        if (jogadorQueSai == jogadorQueEntra)
            return Error.From("SUBSTITUICAO_MESMO_JOGADOR",
                "O jogador que sai não pode ser o mesmo que entra.");

        if (!escalacaoAtual.Titulares.Contains(jogadorQueSai))
            return Error.From("JOGADOR_QUE_SAI_FORA_TITULARES",
                "O jogador que sai deve estar entre os titulares da escalação.");

        if (!escalacaoAtual.Reservas.Contains(jogadorQueEntra))
            return Error.From("JOGADOR_QUE_ENTRA_FORA_RESERVAS",
                "O jogador que entra deve estar entre os reservas do elenco.");

        if (minuto < MinutoMinimo || minuto > MinutoMaximo)
            return Error.From("MINUTO_FORA_DO_DOMINIO",
                $"O minuto deve estar entre {MinutoMinimo} e {MinutoMaximo}, mas foi informado {minuto}.");

        return new SubstituicaoCommand(jogadorQueSai, jogadorQueEntra, minuto);
    }
}
