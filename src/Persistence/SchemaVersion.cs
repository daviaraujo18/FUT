namespace FutSimulator.Persistence;

/// <summary>
/// Versão explícita do schema de <see cref="SeasonSnapshot"/> (ADR-003,
/// RF-24): gravada no topo de todo save em JSON, permitindo que o load
/// (Tarefa 8.9) detecte incompatibilidade de forma explícita/fail-fast, em
/// vez de falhar silenciosamente ou de forma obscura durante a
/// desserialização. Nenhuma estratégia de migração entre versões é prevista
/// nesta sprint (débito técnico explícito, ver <c>iteration_8.md</c>) — o
/// contrato aqui é apenas "a versão gravada bate com a versão atual, ou o
/// load recusa o arquivo".
/// </summary>
/// <remarks>
/// <b>Versão 2 (correção pós-Sprint 8, Bug Finder):</b> <see cref="SeasonSnapshot"/>
/// ganhou os campos <c>ConfrontosMataMata</c> e <c>Orquestracao</c> para
/// cobrir o estado de mata-mata (Copa do Brasil/Libertadores, RN-22) e os
/// cursores de <c>App.SeasonCalendario</c>, que a versão 1 não persistia —
/// mudança de formato do documento, portanto incompatível com saves da
/// versão 1. Decisão confirmada com o time: como não há saves reais de
/// usuário em produção ainda (jogo não lançado), a estratégia é rejeitar
/// explicitamente qualquer save da versão 1 (mesmo comportamento de
/// fail-fast já estabelecido por <see cref="SeasonLoadService"/>), sem
/// nenhuma migração automática — aceitável apenas nesta fase pré-lançamento.
/// </remarks>
public static class SchemaVersion
{
    /// <summary>Versão atual do schema de <see cref="SeasonSnapshot"/>.</summary>
    public const int Atual = 2;
}
