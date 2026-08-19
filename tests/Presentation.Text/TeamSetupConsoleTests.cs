using FutSimulator.Core;
using FutSimulator.Draft;
using FutSimulator.Presentation.Text;
using FutSimulator.Season;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Presentation.Text;

/// <summary>
/// Tarefa 10.9 (RF-14, RF-15) — tela de Team Setup (<see cref="TeamSetupConsole"/>):
/// captura de escalação/TeamIdentity a partir do elenco real do clube,
/// reaproveitando integralmente <see cref="IEscalacaoValidator.ValidarEscalacao"/>
/// e <see cref="Escalacao.Criar"/>/<see cref="TeamIdentity.Criar"/> (Sprint 3) —
/// nenhuma lógica de validação reimplementada.
/// </summary>
public class TeamSetupConsoleTests
{
    // ──────────────────────────────
    // Fixture — elenco de 20 jogadores alinhado 1:1 com os 20 slots da
    // formação "4-4-2" (mesmo padrão de tests/Season/EscalacaoValidatorTests.cs),
    // de forma que uma seleção sequencial [0..10] (titulares) / [11..19]
    // (reservas) resulte sempre em uma escalação estruturalmente válida.
    // ──────────────────────────────

    private static Jogador CriarJogador(string id, Posicao posicao) => new(
        JogadorId.From(id),
        $"Jogador {id}",
        25,
        "Brasil",
        posicao,
        new List<Posicao>(),
        new AtributosTecnicos(70, 65, 60, 55, 50, 75),
        new AtributosFisicos(70, 65, 60, 55),
        new AtributosMentais(70, 65, 60, 55),
        ClubeId.From("cTest"));

    private static ClubeParticipante CriarClubeComElenco442()
    {
        var clube = new Clube(
            ClubeId.From("cTest"), "Clube Teste", "Brasil", "XXX", "#FFF",
            EstadioId.From("estadio_cTest"), new List<string> { "Brasileirao" });
        var formacao = Formacao.Criar("4-4-2").Value;
        var participante = new ClubeParticipante(clube, formacao);

        var slots = FormacaoHelper.ObterSlots("4-4-2").Value;
        var elenco = slots.Select((s, i) => CriarJogador($"j{i:D2}", s.Posicao)).ToList();
        participante.PreencherElenco(elenco);

        return participante;
    }

    private sealed class FilaDeComandosFake : IUserInputStub
    {
        private readonly Queue<int> _fila;

        public FilaDeComandosFake(IEnumerable<int> comandos)
        {
            _fila = new Queue<int>(comandos);
        }

        public int EscolherIndice(int indiceMin, int indiceMax)
        {
            Assert.True(_fila.Count > 0, "Fila de comandos fake esgotada antes do esperado.");
            var valor = _fila.Dequeue();
            Assert.InRange(valor, indiceMin, indiceMax - 1);
            return valor;
        }
    }

    // ──────────────────────────────
    // Sequências de input reutilizáveis
    // ──────────────────────────────

    private static IEnumerable<int> TitularesSequenciaisValidos() => Enumerable.Range(0, 11);
    private static IEnumerable<int> ReservasSequenciaisValidas() => Enumerable.Range(11, 9);

    /// <summary>Capitão (índice 0 dentro dos titulares) + 3 cobradores "nenhum" (0).</summary>
    private static IEnumerable<int> CapitaoECobradoresPadrao() => new[] { 0, 0, 0, 0 };

    /// <summary>
    /// TeamIdentity mínima: visão tática [0], 4 percentuais [50], construção [0],
    /// transição [0], "customizar funções individuais" = 0 (não).
    /// </summary>
    private static IEnumerable<int> TeamIdentityPadrao() => new[] { 0, 50, 50, 50, 50, 0, 0, 0 };

    // ──────────────────────────────
    // CA — escalação inválida (titular repetido) é rejeitada com mensagem
    // clara e nova tentativa é solicitada, sem propagar exceção.
    // ──────────────────────────────

    [Fact]
    public void Executar_TitularRepetido_RejeitaComMensagemESolicitaNovaTentativa()
    {
        var clube = CriarClubeComElenco442();
        using var saida = new StringWriter();

        // Primeira tentativa: 11 "titulares", mas o índice 0 aparece duas
        // vezes (slot 1 repete o slot 0) — Escalacao.Criar rejeita como
        // JOGADOR_REPETIDO. Segunda tentativa: escalação sequencial válida.
        var titularesComRepeticao = new[] { 0, 0, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        var comandos = titularesComRepeticao
            .Concat(ReservasSequenciaisValidas())
            .Concat(CapitaoECobradoresPadrao())
            .Concat(TitularesSequenciaisValidos())
            .Concat(ReservasSequenciaisValidas())
            .Concat(CapitaoECobradoresPadrao())
            .Concat(TeamIdentityPadrao());

        var userInput = new FilaDeComandosFake(comandos);
        var validator = new EscalacaoValidator();

        var excecao = Record.Exception(() => TeamSetupConsole.Executar(clube, validator, userInput, saida));

        Assert.Null(excecao);
        Assert.Contains("Escalacao invalida", saida.ToString());
        Assert.Contains("JOGADOR_REPETIDO", saida.ToString());
        Assert.Contains("Tente novamente", saida.ToString());
        Assert.Contains("Escalacao e identidade tatica salvas com sucesso", saida.ToString());

        // A escalação finalmente persistida é a segunda tentativa (válida).
        Assert.True(clube.Escalacao.HasValue);
        Assert.Equal(11, clube.Escalacao.Value.Titulares.Distinct().Count());
    }

    // ──────────────────────────────
    // CA — escalação e TeamIdentity válidas são persistidas no
    // ClubeParticipante via os mesmos setters usados por
    // SeasonLoopOrquestrador.ExecutarTeamSetup (Sprint 8).
    // ──────────────────────────────

    [Fact]
    public void Executar_EscalacaoETeamIdentityValidas_PersisteNoClubeParticipante()
    {
        var clube = CriarClubeComElenco442();
        using var saida = new StringWriter();

        var comandos = TitularesSequenciaisValidos()
            .Concat(ReservasSequenciaisValidas())
            .Concat(CapitaoECobradoresPadrao())
            .Concat(TeamIdentityPadrao());

        var userInput = new FilaDeComandosFake(comandos);
        var validator = new EscalacaoValidator();

        TeamSetupConsole.Executar(clube, validator, userInput, saida);

        Assert.True(clube.Escalacao.HasValue);
        Assert.True(clube.TeamIdentity.HasValue);

        var escalacao = clube.Escalacao.Value;
        Assert.Equal(clube.Elenco.Take(11).Select(j => j.Id), escalacao.Titulares);
        Assert.Equal(clube.Elenco.Skip(11).Take(9).Select(j => j.Id), escalacao.Reservas);
        Assert.Equal(clube.Elenco[0].Id, escalacao.Capitao);
        Assert.Null(escalacao.CobradorPenalti);
        Assert.Null(escalacao.CobradorFaltas);
        Assert.Null(escalacao.CobradorEscanteios);

        var teamIdentity = clube.TeamIdentity.Value;
        Assert.Equal(VisaoTatica.Equilibrada, teamIdentity.VisaoTatica);
        Assert.Equal(50, teamIdentity.Pressao);
        Assert.Equal(50, teamIdentity.LinhaDefensiva);
        Assert.Equal(50, teamIdentity.Amplitude);
        Assert.Equal(50, teamIdentity.Ritmo);
        Assert.Equal(Construcao.Curta, teamIdentity.Construcao);
        Assert.Equal(Transicao.Rapida, teamIdentity.Transicao);
        Assert.Empty(teamIdentity.FuncoesIndividuais);

        // Validação estrutural cruzada: o resultado persistido também passa
        // pelo mesmo validator (reforço de que nenhuma lógica de validação
        // divergente foi usada durante a captura).
        var revalidar = validator.ValidarEscalacao(escalacao, clube.Formacao, clube.Elenco);
        Assert.True(revalidar.IsSuccess);
    }

    // ──────────────────────────────
    // CA — nenhuma exceção não tratada escapa quando o validador estrutural
    // (posição incompatível, não apenas contagem) rejeita a escalação.
    // ──────────────────────────────

    [Fact]
    public void Executar_TitularComPosicaoIncompativel_RejeitaComMensagemESolicitaNovaTentativa()
    {
        var clube = CriarClubeComElenco442();
        using var saida = new StringWriter();

        // Primeira tentativa: troca o slot 0 (Goleiro) pelo slot 9
        // (CentroAvante) — estruturalmente 11 titulares distintos, mas
        // incompatível posicionalmente com o slot 0 da formação (RN de
        // IEscalacaoValidator, não de Escalacao.Criar).
        var titularesComPosicaoIncompativel = new[] { 9, 1, 2, 3, 4, 5, 6, 7, 8, 0, 10 };

        var comandos = titularesComPosicaoIncompativel
            .Concat(ReservasSequenciaisValidas())
            .Concat(new[] { 1, 0, 0, 0 }) // capitao = titulares[1] (slot 1, LateralDireito, titular valido)
            .Concat(TitularesSequenciaisValidos())
            .Concat(ReservasSequenciaisValidas())
            .Concat(CapitaoECobradoresPadrao())
            .Concat(TeamIdentityPadrao());

        var userInput = new FilaDeComandosFake(comandos);
        var validator = new EscalacaoValidator();

        var excecao = Record.Exception(() => TeamSetupConsole.Executar(clube, validator, userInput, saida));

        Assert.Null(excecao);
        Assert.Contains("TITULAR_POSICAO_INCOMPATIVEL", saida.ToString());
        Assert.Contains("Tente novamente", saida.ToString());
        Assert.True(clube.Escalacao.HasValue);
    }

    // ──────────────────────────────
    // CA — elenco vazio não pode ser escalado.
    // ──────────────────────────────

    [Fact]
    public void Executar_ElencoVazio_LancaInvalidOperationException()
    {
        var clube = new ClubeParticipante(
            new Clube(ClubeId.From("cVazio"), "Vazio FC", "Brasil", "XXX", "#FFF",
                EstadioId.From("estadio_vazio"), new List<string>()),
            Formacao.Criar("4-4-2").Value);

        using var saida = new StringWriter();
        var userInput = new FilaDeComandosFake(Array.Empty<int>());
        var validator = new EscalacaoValidator();

        Assert.Throws<InvalidOperationException>(
            () => TeamSetupConsole.Executar(clube, validator, userInput, saida));
    }
}
