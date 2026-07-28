using FutSimulator.Core;
using FutSimulator.World;

namespace FutSimulator.Season;

public sealed class IAEscalacaoGenerator : IIAEscalacaoGenerator
{
    public Result<Escalacao> GerarEscalacao(IReadOnlyList<Jogador> elenco, Formacao formacao)
    {
        if (elenco is null || elenco.Count != 20)
            return Error.From("ELENCO_INVALIDO",
                $"Elenco deve ter 20 jogadores, mas tem {(elenco?.Count ?? 0)}.");

        var slots = formacao.Slots;
        if (slots.Count != 20)
            return Error.From("SLOTS_INVALIDOS",
                $"Formação '{formacao.Nome}' não possui 20 slots.");

        // Bug 10: a seleção anterior era gulosa (first-fit) e tratava compatibilidade
        // exata, secundária e por tabela com a mesma prioridade — a ordem de iteração
        // do elenco (HashSet) podia consumir um jogador "compatível apenas por tabela"
        // num slot, deixando outro slot sem candidato mesmo havendo atribuição válida.
        // Corrigido com emparelhamento bipartido (algoritmo de Kuhn / augmenting path):
        // cada slot tenta, em ordem de prioridade (exato > secundária > tabela), um
        // jogador; se o jogador já estiver alocado em outro slot, tenta realocá-lo
        // recursivamente (backtracking), garantindo que uma atribuição válida seja
        // encontrada sempre que ela existir — independentemente da ordem do elenco.
        //
        // Bug 12: uma tentativa anterior de correção separava esse emparelhamento em
        // duas fases independentes (titulares contra todo o elenco, depois reservas
        // contra quem sobrou) para evitar que o backtracking "rebaixasse" um titular
        // já alocado para uma vaga de reserva. Isso quebrou a garantia de "atribuição
        // válida sempre que exista": a fase de titulares, isolada, podia consumir sem
        // necessidade um jogador de posição escassa que só a fase de reservas tinha
        // como único candidato compatível (via assimetria de `CompatibilidadePosicional`
        // — Bug 6, fora de escopo), mesmo havendo alternativa equivalente para o slot
        // titular. A correção volta a resolver o emparelhamento num único grafo
        // bipartido sobre os 20 slots (titulares processados antes das reservas apenas
        // como ordem de iteração, não como partição rígida do problema) — o que é
        // suficiente para a garantia de matching máximo do algoritmo de Kuhn e permite
        // que o backtracking cruze a fronteira titular/reserva quando necessário.
        var (atribuicao, slotFalho) = EncontrarAtribuicaoOtima(slots, elenco);
        if (atribuicao is null)
        {
            var slotComFalha = slots[slotFalho];
            var codigo = slotFalho < 11 ? "SEM_JOGADOR_PARA_SLOT" : "SEM_JOGADOR_PARA_RESERVA";
            var descricao = slotFalho < 11 ? $"slot titular {slotFalho}" : $"slot reserva {slotFalho - 11}";
            return Error.From(codigo,
                $"Não há atribuição válida de jogadores compatível com o {descricao} ({slotComFalha.Posicao}).");
        }

        var titulares = new JogadorId[11];
        var reservas = new JogadorId[9];
        for (int i = 0; i < 11; i++)
            titulares[i] = atribuicao[i]!.Id;
        for (int i = 0; i < 9; i++)
            reservas[i] = atribuicao[11 + i]!.Id;

        var capitao = SelecionarCapitao(titulares, elenco);
        var cobradores = SelecionarCobradores(titulares, reservas, elenco, capitao);

        return Escalacao.Criar(titulares, reservas, capitao,
            cobradorPenalti: cobradores.penalti,
            cobradorFaltas: cobradores.faltas,
            cobradorEscanteios: cobradores.escanteios);
    }

    /// <summary>
    /// Encontra uma atribuição válida slot→jogador para os 20 slots da formação usando
    /// emparelhamento bipartido (algoritmo de Kuhn / augmenting path). Diferente de uma
    /// busca gulosa (first-fit), este algoritmo tenta realocar jogadores já atribuídos
    /// quando necessário (backtracking), garantindo que uma atribuição válida seja
    /// encontrada sempre que ela existir, independentemente da ordem do elenco ou dos slots.
    /// </summary>
    /// <returns>
    /// A atribuição completa (slot → jogador) e -1 em caso de sucesso; ou null e o índice
    /// do primeiro slot para o qual nenhuma atribuição válida pôde ser encontrada.
    /// </returns>
    private static (Jogador?[]? atribuicao, int slotFalho) EncontrarAtribuicaoOtima(
        IReadOnlyList<SlotPosicional> slots,
        IReadOnlyList<Jogador> elenco)
    {
        // Único grafo bipartido sobre os 20 slots (ver Bug 12): os slots titulares são
        // processados antes dos slots de reserva apenas como ordem de iteração — isso
        // preserva o comportamento observado para o cenário do Bug 10 (que ocorre
        // inteiramente dentro do grupo de titulares) — mas, diferente da versão anterior,
        // o backtracking pode cruzar a fronteira titular/reserva quando necessário: se um
        // slot de reserva não tem candidato livre, o algoritmo pode tentar realocar um
        // jogador já usado em um slot titular para outro slot titular compatível,
        // liberando-o para a reserva. Essa é a garantia padrão de matching máximo do
        // algoritmo de Kuhn/augmenting path, independentemente da ordem dos slots.
        var jogadorParaSlot = new int[elenco.Count];
        Array.Fill(jogadorParaSlot, -1);

        for (int slotIndex = 0; slotIndex < slots.Count; slotIndex++)
        {
            var visitado = new bool[elenco.Count];
            if (!TentarAlocar(slotIndex, slots, elenco, jogadorParaSlot, visitado))
                return (null, slotIndex);
        }

        var atribuicao = new Jogador?[slots.Count];
        for (int i = 0; i < elenco.Count; i++)
            if (jogadorParaSlot[i] != -1)
                atribuicao[jogadorParaSlot[i]] = elenco[i];

        return (atribuicao, -1);
    }

    /// <summary>
    /// Tenta alocar (ou realocar via backtracking) um jogador compatível para o slot informado.
    /// Candidatos são tentados em ordem de prioridade decrescente: compatibilidade exata,
    /// depois posição secundária, depois compatibilidade por tabela (Bug 10).
    /// </summary>
    /// <remarks>
    /// Bug 12: ao unificar titulares e reservas num único grafo bipartido, um candidato
    /// livre e um candidato já ocupado podem ser igualmente válidos para o mesmo slot
    /// (ex.: dois jogadores exatos para a mesma posição). Tentar o backtracking antes de
    /// checar se HÁ candidato livre entre TODOS os candidatos do slot causava trocas
    /// desnecessárias — um jogador já alocado (ex.: um titular) podia ser realocado só
    /// porque apareceu primeiro na lista de prioridade, mesmo havendo outro candidato
    /// livre mais adiante na mesma lista que resolveria o slot sem qualquer troca. Por
    /// isso a busca agora ocorre em duas varreduras: (1) procura um candidato livre entre
    /// todos os candidatos do slot antes de recorrer a qualquer backtracking; (2) só então,
    /// se nenhum candidato estiver livre, tenta o augmenting path (que pode cruzar a
    /// fronteira titular/reserva quando for estritamente necessário para uma atribuição
    /// válida existir).
    /// </remarks>
    private static bool TentarAlocar(
        int slotIndex,
        IReadOnlyList<SlotPosicional> slots,
        IReadOnlyList<Jogador> elenco,
        int[] jogadorParaSlot,
        bool[] visitado)
    {
        var posicaoSlot = slots[slotIndex].Posicao;
        var candidatos = ObterCandidatosOrdenadosPorPrioridade(posicaoSlot, elenco);

        // Primeira varredura: privilegia um candidato já livre, evitando realocar
        // (via backtracking) um jogador já alocado quando não há necessidade.
        foreach (var jogadorIndex in candidatos)
        {
            if (!visitado[jogadorIndex] && jogadorParaSlot[jogadorIndex] == -1)
            {
                visitado[jogadorIndex] = true;
                jogadorParaSlot[jogadorIndex] = slotIndex;
                return true;
            }
        }

        // Segunda varredura: nenhum candidato livre — tenta o augmenting path,
        // realocando um jogador já ocupado (backtracking recursivo).
        foreach (var jogadorIndex in candidatos)
        {
            if (visitado[jogadorIndex])
                continue;

            visitado[jogadorIndex] = true;

            if (TentarAlocar(jogadorParaSlot[jogadorIndex], slots, elenco, jogadorParaSlot, visitado))
            {
                jogadorParaSlot[jogadorIndex] = slotIndex;
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<int> ObterCandidatosOrdenadosPorPrioridade(
        Posicao posicaoSlot,
        IReadOnlyList<Jogador> elenco)
    {
        var exatos = new List<int>();
        var secundarios = new List<int>();
        var porTabela = new List<int>();

        for (int i = 0; i < elenco.Count; i++)
        {
            var jogador = elenco[i];
            if (jogador.PosicaoPrincipal == posicaoSlot)
                exatos.Add(i);
            else if (jogador.PosicoesSecundarias.Contains(posicaoSlot))
                secundarios.Add(i);
            else if (CompatibilidadePosicional.SaoCompativeis(posicaoSlot, jogador.PosicaoPrincipal))
                porTabela.Add(i);
        }

        exatos.AddRange(secundarios);
        exatos.AddRange(porTabela);
        return exatos;
    }

    private static JogadorId SelecionarCapitao(JogadorId[] titulares, IReadOnlyList<Jogador> elenco)
    {
        var jogadores = elenco.Where(j => titulares.Contains(j.Id)).ToList();
        var maiorOverall = jogadores
            .OrderByDescending(j => j.Tecnicos.Passe + j.Mentais.Lideranca)
            .FirstOrDefault();

        return maiorOverall?.Id ?? titulares[0];
    }

    private static (JogadorId? penalti, JogadorId? faltas, JogadorId? escanteios) SelecionarCobradores(
        JogadorId[] titulares,
        JogadorId[] reservas,
        IReadOnlyList<Jogador> elenco,
        JogadorId capitao)
    {
        var todosIds = titulares.Concat(reservas).ToHashSet();
        var jogadores = elenco.Where(j => todosIds.Contains(j.Id)).ToList();

        var melhorPenalti = jogadores
            .OrderByDescending(j => j.Tecnicos.Finalizacao)
            .FirstOrDefault();

        var melhorFaltas = jogadores
            .OrderByDescending(j => j.Tecnicos.Passe)
            .FirstOrDefault();

        var melhorEscanteios = jogadores
            .OrderByDescending(j => j.Tecnicos.Cruzamento)
            .FirstOrDefault();

        return (
            melhorPenalti?.Id ?? capitao,
            melhorFaltas?.Id ?? capitao,
            melhorEscanteios?.Id ?? capitao);
    }
}
