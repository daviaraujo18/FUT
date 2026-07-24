using FutSimulator.Core;
using FutSimulator.Season;
using FutSimulator.World;

namespace FutSimulator.Tests.Season;

public class EscalacaoValidatorTests
{
    private static Jogador CriarJogador(string id, Posicao posicao)
    {
        return new Jogador(
            JogadorId.From(id),
            $"Jogador {id}",
            25,
            "Brasil",
            posicao,
            new List<Posicao>(),
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("cTest")
        );
    }

    private static Jogador CriarJogadorComSecundaria(string id, Posicao principal, Posicao secundaria)
    {
        return new Jogador(
            JogadorId.From(id),
            $"Jogador {id}",
            25,
            "Brasil",
            principal,
            new List<Posicao> { secundaria },
            new AtributosTecnicos(70, 65, 60, 55, 50, 75),
            new AtributosFisicos(70, 65, 60, 55),
            new AtributosMentais(70, 65, 60, 55),
            ClubeId.From("cTest")
        );
    }

    private static List<Jogador> CriarElenco442()
    {
        var slots = FormacaoHelper.ObterSlots("4-4-2").Value;
        var elenco = new List<Jogador>(20);
        for (int i = 0; i < 20; i++)
            elenco.Add(CriarJogador($"j{i:D2}", slots[i].Posicao));
        return elenco;
    }

    private static (JogadorId[] titulares, JogadorId[] reservas) ExtrairIds(List<Jogador> elenco)
    {
        var titulares = elenco.Take(11).Select(j => j.Id).ToArray();
        var reservas = elenco.Skip(11).Take(9).Select(j => j.Id).ToArray();
        return (titulares, reservas);
    }

    [Fact]
    public void ValidarEscalacao_EscalacaoValida442_RetornaSuccess()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        var escalacao = Escalacao.Criar(tits, ress, tits[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarEscalacao_TitularForaDoElenco_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        tits[3] = JogadorId.From("fora_do_elenco");
        var escalacao = Escalacao.Criar(tits, ress, tits[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("TITULAR_FORA_DO_ELENCO", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_ReservaForaDoElenco_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        ress[4] = JogadorId.From("fora_reserva");
        var escalacao = Escalacao.Criar(tits, ress, tits[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("RESERVA_FORA_DO_ELENCO", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_TitularPosicaoIncompativel_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);

        // Troca o goleiro (slot 0) por um atacante
        var atacante = CriarJogador("atacante", Posicao.CentroAvante);
        elenco[0] = atacante;
        tits[0] = atacante.Id;

        var escalacao = Escalacao.Criar(tits, ress, tits[1]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("TITULAR_POSICAO_INCOMPATIVEL", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_ReservaPosicaoIncompativel_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);

        // Troca o goleiro reserva (slot 11) por um atacante
        var atacante = CriarJogador("atacante_res", Posicao.CentroAvante);
        elenco[11] = atacante;
        ress[0] = atacante.Id;

        var escalacao = Escalacao.Criar(tits, ress, tits[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("RESERVA_POSICAO_INCOMPATIVEL", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_CapitaoForaDosTitulares_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        var escalacao = Escalacao.Criar(tits, ress, ress[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("CAPITAO_FORA_DOS_TITULARES", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_TitularComSecundariaCompativel_RetornaSuccess()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);

        // Slot 1 e 13 sao LD: coloca um ZG com secundaria LD
        var zagComLD = CriarJogadorComSecundaria("zag_ld", Posicao.Zagueiro, Posicao.LateralDireito);
        elenco[1] = zagComLD;
        tits[1] = zagComLD.Id;

        var escalacao = Escalacao.Criar(tits, ress, tits[0]).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidarEscalacao_CobradorPenaltiFora_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        var fora = JogadorId.From("fora_penalti");
        var escalacao = Escalacao.Criar(tits, ress, tits[0],
            cobradorPenalti: fora).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_PENALTI_FORA", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_CobradorFaltasFora_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        var fora = JogadorId.From("fora_faltas");
        var escalacao = Escalacao.Criar(tits, ress, tits[0],
            cobradorFaltas: fora).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_FALTAS_FORA", result.Error.Code);
    }

    [Fact]
    public void ValidarEscalacao_CobradorEscanteiosFora_RetornaFailure()
    {
        var elenco = CriarElenco442();
        var (tits, ress) = ExtrairIds(elenco);
        var fora = JogadorId.From("fora_escanteios");
        var escalacao = Escalacao.Criar(tits, ress, tits[0],
            cobradorEscanteios: fora).Value;
        var formacao = new Formacao("4-4-2");

        var validator = new EscalacaoValidator();
        var result = validator.ValidarEscalacao(escalacao, formacao, elenco);

        Assert.True(result.IsFailure);
        Assert.Equal("COBRADOR_ESCANTEIOS_FORA", result.Error.Code);
    }
}
