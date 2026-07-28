using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class IAEscalacaoGeneratorTests
{
    private static Jogador CriarJogador(string id, Posicao posicao,
        int passe = 50, int finalizacao = 50, int cruzamento = 50, int lideranca = 50)
    {
        return new Jogador(
            JogadorId.From(id), $"Jog {id}", 25, "Brasil", posicao,
            new List<Posicao>(),
            new AtributosTecnicos(passe: 50, finalizacao: finalizacao, drible: 50, cruzamento: cruzamento, chuteDeLonge: 50, cabeceio: 50),
            new AtributosFisicos(50, 50, 50, 50),
            new AtributosMentais(50, lideranca, 50, 50),
            ClubeId.From("cIA"));
    }

    private static List<Jogador> CriarElencoParaFormacao(string formacaoNome)
    {
        var slots = FormacaoHelper.ObterSlots(formacaoNome).Value;
        return slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
    }

    [Fact]
    public void GerarEscalacao_ElencoCompativel_RetornaSuccess()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var formacao = Formacao.Criar("4-4-2").Value;

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void GerarEscalacao_Resultado_Tem11Titulares()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var formacao = Formacao.Criar("4-4-2").Value;

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(11, result.Value.Titulares.Length);
        Assert.Equal(9, result.Value.Reservas.Length);
    }

    [Fact]
    public void GerarEscalacao_Capitao_EhOTitularComMaiorLideranca()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        // Make Jogador 0 (Goleiro) have high leadership
        var lider = CriarJogador("lider", Posicao.Goleiro, lideranca: 99);
        elenco[0] = lider;

        var formacao = Formacao.Criar("4-4-2").Value;
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(lider.Id, result.Value.Capitao);
    }

    [Fact]
    public void GerarEscalacao_CobradorPenalti_EhOMelhorFinalizador()
    {
        var elenco = CriarElencoParaFormacao("4-4-2");
        var artilheiro = CriarJogador("artilheiro", Posicao.CentroAvante, finalizacao: 99);
        // Put the CA in the right slot
        var caSlot = elenco.FindIndex(j => j.PosicaoPrincipal == Posicao.CentroAvante);
        elenco[caSlot] = artilheiro;

        var formacao = Formacao.Criar("4-4-2").Value;
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);
        Assert.Equal(artilheiro.Id, result.Value.CobradorPenalti);
    }

    [Fact]
    public void GerarEscalacao_ValidaPeloEscalacaoValidator()
    {
        var elenco = CriarElencoParaFormacao("4-3-3");
        var formacao = Formacao.Criar("4-3-3").Value;

        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess);

        var validator = new EscalacaoValidator();
        var validacao = validator.ValidarEscalacao(result.Value, formacao, elenco);

        Assert.True(validacao.IsSuccess,
            "Escalação gerada pela IA deveria passar na validação.");
    }

    [Fact]
    public void GerarEscalacao_ElencoNulo_RetornaFailure()
    {
        var formacao = Formacao.Criar("4-4-2").Value;
        var generator = new IAEscalacaoGenerator();

        var result = generator.GerarEscalacao(null!, formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_INVALIDO", result.Error.Code);
    }

    [Fact]
    public void GerarEscalacao_Elenco19Jogadores_RetornaFailure()
    {
        var elenco = CriarElencoParaFormacao("4-4-2").Take(19).ToList();
        var formacao = Formacao.Criar("4-4-2").Value;
        var generator = new IAEscalacaoGenerator();

        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsFailure);
        Assert.Equal("ELENCO_INVALIDO", result.Error.Code);
    }

    // ── Bug 10: elenco desbalanceado (não 1:1 com os slots) deve encontrar
    // atribuição válida quando ela existir, independentemente da ordem de iteração ──

    [Fact]
    public void GerarEscalacao_ElencoSemVolanteDefensivo_ComMeiaExtraEMeiaAtacante_DeveEncontrarAtribuicaoValida()
    {
        // 4-3-3 titulares incluem, entre outros: VolanteDefensivo, Meia, MeiaAtacante.
        // Substitui o único VolanteDefensivo do elenco por um Meia extra (2 Meia no total),
        // mantendo 1 MeiaAtacante. Pela tabela de compatibilidade, o MeiaAtacante é aceito
        // no slot VolanteDefensivo, e o Meia também. Uma seleção gulosa sem prioridade pode
        // consumir o MeiaAtacante no slot VolanteDefensivo e falhar ao chegar no slot
        // MeiaAtacante (o Meia "sobra" não é aceito lá). Uma atribuição válida sempre existe:
        // Meia extra → slot VolanteDefensivo, MeiaAtacante → seu próprio slot.
        var elenco = CriarElencoParaFormacao("4-3-3")
            .Select(j => j.PosicaoPrincipal == Posicao.VolanteDefensivo
                ? CriarJogador("meia-extra", Posicao.Meia)
                : j)
            .ToList();

        var formacao = Formacao.Criar("4-3-3").Value;
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess,
            "Deveria encontrar atribuição válida (Meia extra no slot VolanteDefensivo, " +
            "MeiaAtacante no seu slot exato), independentemente da ordem de iteração do elenco.");

        var validator = new EscalacaoValidator();
        var validacao = validator.ValidarEscalacao(result.Value, formacao, elenco);
        Assert.True(validacao.IsSuccess, "Escalação gerada deveria ser válida para a formação.");
    }

    // ── Bug 12: a separação em duas fases independentes (titulares, depois
    // reservas) — adotada para corrigir o Bug 10 — não garante atribuição válida
    // na fronteira entre as duas fases: a fase de titulares podia consumir sem
    // necessidade um jogador de posição escassa que só a fase de reservas tinha
    // como único candidato compatível. Corrigido com um único emparelhamento
    // bipartido sobre os 20 slots (ver `IAEscalacaoGenerator.EncontrarAtribuicaoOtima`) ──

    [Fact]
    public void GerarEscalacao_ElencoComExcedenteDeVolanteDefensivo_TitularMeiaConsomeMeiaExatoDesnecessario_DeveEncontrarAtribuicaoValida()
    {
        // 4-3-3: titulares incluem VolanteDefensivo, Meia, MeiaAtacante;
        // reservas incluem Meia, MeiaAtacante.
        // Elenco: 3 VolanteDefensivo (excedente), 1 Meia, 1 MeiaAtacante — nas demais
        // posições, exatamente 1 jogador por slot (1:1 com a formação).
        // Atribuição válida existe: MeiaAtacante-exato → titular-MeiaAtacante;
        // Meia-exato → reserva-MeiaAtacante (MeiaAtacante aceita Meia, mas não
        // VolanteDefensivo — assimetria do Bug 6, fora de escopo); os 3
        // VolanteDefensivo cobrem titular-VolanteDefensivo, titular-Meia e
        // reserva-Meia (ambos os slots Meia aceitam VolanteDefensivo).
        // O algoritmo com duas fases independentes falhava porque a fase de
        // titulares alocava o Meia-exato ao slot titular-Meia (candidato exato,
        // livre) sem saber que ele era o único candidato possível para o slot
        // reserva-MeiaAtacante.
        // CriarElencoParaFormacao gera um elenco 1:1 com os slots (índice i == slot i).
        // Slots 15 e 16 são, respectivamente, a reserva-Meia e a reserva-MeiaAtacante da
        // 4-3-3 (ver `FormacaoHelper.QuatroTresTres`). Substituindo-os por VolanteDefensivo,
        // o elenco final passa a ter 3 VolanteDefensivo (1 original + 2 substituídos),
        // 1 Meia (titular) e 1 MeiaAtacante (titular) — exatamente a composição do relato.
        var elenco = CriarElencoParaFormacao("4-3-3");
        elenco[15] = CriarJogador("volante-extra-1", Posicao.VolanteDefensivo);
        elenco[16] = CriarJogador("volante-extra-2", Posicao.VolanteDefensivo);

        var formacao = Formacao.Criar("4-3-3").Value;
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsSuccess,
            "Deveria encontrar atribuição válida cruzando a fronteira titular/reserva " +
            "(Meia-exato reservado para o slot reserva MeiaAtacante, VolanteDefensivo " +
            "cobrindo os slots Meia), mas a separação em duas fases independentes " +
            "impedia o algoritmo de enxergar essa necessidade.");

        var validator = new EscalacaoValidator();
        var validacao = validator.ValidarEscalacao(result.Value, formacao, elenco);
        Assert.True(validacao.IsSuccess, "Escalação gerada deveria ser válida para a formação.");
    }

    [Fact]
    public void GerarEscalacao_ElencoDesbalanceadoSemAtribuicaoPossivel_RetornaFailure()
    {
        // Elenco com 20 goleiros: nenhuma atribuição válida existe para uma formação
        // que não seja 20 goleiros — deve falhar de forma explícita, sem lançar exceção.
        var elenco = Enumerable.Range(0, 20)
            .Select(i => CriarJogador($"gk{i:D2}", Posicao.Goleiro))
            .ToList();

        var formacao = Formacao.Criar("4-4-2").Value;
        var generator = new IAEscalacaoGenerator();
        var result = generator.GerarEscalacao(elenco, formacao);

        Assert.True(result.IsFailure);
        Assert.True(result.Error.Code is "SEM_JOGADOR_PARA_SLOT" or "SEM_JOGADOR_PARA_RESERVA");
    }
}
