using System.Reflection;
using System.Text.Json;
using FutSimulator.CompetitionSystem;
using FutSimulator.Core;
using FutSimulator.MatchEngine;
using FutSimulator.Persistence;
using FutSimulator.Season;
using FutSimulator.Stats;
using FutSimulator.World;
using Xunit;

namespace FutSimulator.Tests.Persistence;

/// <summary>
/// Testes da Tarefa 8.10 (Sprint 8): validação estrutural (teste de
/// arquitetura) de que <c>MatchState</c>/<c>BallState</c>/<c>PlayerStates</c>
/// e qualquer outro tipo <c>internal</c> de <c>MatchEngine</c> nunca são
/// alcançáveis a partir do arquivo de save de <c>Persistence</c> (ADR-003,
/// RN-06). Mesmo padrão de reflexão já estabelecido em
/// <c>EncapsulamentoTests</c> (Sprint 6) e <c>CompetitionSystemEncapsulamentoTests</c>
/// (Tarefa 7.15), aplicado como suíte dedicada a <c>Persistence</c> —
/// complementa (não duplica) a cobertura já embutida em
/// <see cref="SeasonSnapshotTests"/> (Tarefa 8.7) com dois reforços novos:
/// (1) busca textual no JSON de um save real, como rede de segurança
/// independente da reflexão; (2) controle negativo que prova que o detector
/// de reflexão de fato acusaria uma violação, caso uma existisse.
/// </summary>
public class PersistenceEncapsulamentoTests
{
    private static readonly Assembly MatchEngineAssembly = typeof(EventoDePartida).Assembly;
    private static readonly Assembly PersistenceAssembly = typeof(SeasonSnapshot).Assembly;

    // ──────────────────────────────
    // Helper de reflexão (mesmo padrão de EncapsulamentoTests /
    // CompetitionSystemEncapsulamentoTests / SeasonSnapshotTests).
    // ──────────────────────────────

    private static IEnumerable<Type> TiposInternalDoMatchEngine() =>
        MatchEngineAssembly.GetTypes().Where(t => !t.IsPublic && !t.IsNestedPublic);

    private static void AssertNenhumTipoPublicoExpoeTiposProibidos(Assembly assembly, HashSet<Type> tiposProibidos)
    {
        var tiposPublicos = assembly.GetTypes().Where(t => t.IsVisible);

        foreach (var tipoPublico in tiposPublicos)
        {
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoPublico, tiposProibidos);
        }
    }

    /// <summary>
    /// Núcleo por-tipo do detector, extraído para poder ser exercitado
    /// isoladamente contra um único tipo fixture (Critério de aceite 3 —
    /// controle negativo) sem precisar varrer um assembly inteiro.
    /// </summary>
    private static void AssertTipoPublicoNaoExpoeTiposProibidos(Type tipoPublico, HashSet<Type> tiposProibidos)
    {
        foreach (var metodo in tipoPublico.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            AssertTipoNaoContemTipoProibido(metodo.ReturnType, tiposProibidos);
            foreach (var parametro in metodo.GetParameters())
            {
                AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
            }
        }

        foreach (var construtor in tipoPublico.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            foreach (var parametro in construtor.GetParameters())
            {
                AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
            }
        }

        foreach (var propriedade in tipoPublico.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            AssertTipoNaoContemTipoProibido(propriedade.PropertyType, tiposProibidos);
        }

        foreach (var campo in tipoPublico.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            AssertTipoNaoContemTipoProibido(campo.FieldType, tiposProibidos);
        }
    }

    private static void AssertTipoNaoContemTipoProibido(Type tipo, HashSet<Type> tiposProibidos)
    {
        Assert.DoesNotContain(tipo, tiposProibidos);

        if (tipo.IsArray)
        {
            var tipoElemento = tipo.GetElementType();
            if (tipoElemento is not null)
            {
                AssertTipoNaoContemTipoProibido(tipoElemento, tiposProibidos);
            }
        }

        if (tipo.IsGenericType)
        {
            foreach (var argumentoGenerico in tipo.GetGenericArguments())
            {
                AssertTipoNaoContemTipoProibido(argumentoGenerico, tiposProibidos);
            }
        }

        if (typeof(Delegate).IsAssignableFrom(tipo))
        {
            var metodoInvoke = tipo.GetMethod("Invoke");
            if (metodoInvoke is not null)
            {
                AssertTipoNaoContemTipoProibido(metodoInvoke.ReturnType, tiposProibidos);
                foreach (var parametro in metodoInvoke.GetParameters())
                {
                    AssertTipoNaoContemTipoProibido(parametro.ParameterType, tiposProibidos);
                }
            }
        }
    }

    // ──────────────────────────────
    // Critério de aceite 1: teste de reflexão/arquitetura — grafo de tipos
    // serializáveis a partir de SeasonSnapshot (aqui validado no nível do
    // assembly inteiro de Persistence, mesma cobertura efetiva, mesmo
    // padrão já usado nas outras suítes de encapsulamento do projeto).
    // ──────────────────────────────

    [Fact]
    public void Persistence_NenhumTipoPublicoAlcancaTipoInternalDoMatchEngine()
    {
        var tiposInternos = TiposInternalDoMatchEngine().ToHashSet();
        Assert.NotEmpty(tiposInternos); // Controle negativo: confirma que o MatchEngine de fato tem tipos internal.

        AssertNenhumTipoPublicoExpoeTiposProibidos(PersistenceAssembly, tiposInternos);
    }

    [Fact]
    public void MatchState_BallState_PlayerStates_NaoSaoAlcancaveisPorNenhumTipoPublicoDePersistence()
    {
        var nomesProibidos = new[] { "MatchState", "BallState", "PlayerStates", "PlayerState" };
        var tiposProibidos = nomesProibidos
            .Select(nome => MatchEngineAssembly.GetType($"FutSimulator.MatchEngine.{nome}"))
            .Where(t => t is not null)
            .Select(t => t!)
            .ToHashSet();

        // MatchState e PlayerState existem no MatchEngine; BallState/PlayerStates
        // são cobertos apenas se existirem com esse nome exato — não é um
        // controle negativo obrigatório para todos os quatro nomes.
        Assert.Contains(tiposProibidos, t => t.Name == "MatchState");

        AssertNenhumTipoPublicoExpoeTiposProibidos(PersistenceAssembly, tiposProibidos);
    }

    [Fact]
    public void Persistence_NaoReferenciaOAssemblyDoMatchEngine()
    {
        var nomesReferenciados = PersistenceAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain(MatchEngineAssembly.GetName().Name, nomesReferenciados);
    }

    // ──────────────────────────────
    // Critério de aceite 2: teste funcional — save real de uma temporada com
    // partidas já simuladas não contém, em nenhum ponto do JSON gerado,
    // marcadores textuais reconhecíveis de MatchState/BallState/PlayerState.
    // Rede de segurança adicional, independente da reflexão acima (ex.: uma
    // futura mudança que serialize um DTO paralelo com os mesmos nomes de
    // campo, sem referenciar o tipo internal diretamente, ainda seria pega
    // aqui).
    // ──────────────────────────────

    private static (Clube clube, Formacao formacao) CriarClubeMundo(string nome)
    {
        var clube = new Clube(
            ClubeId.New(), nome, "Brasil", nome[..Math.Min(3, nome.Length)].ToUpperInvariant(),
            "Verde e Branco", EstadioId.New(), new[] { "Brasileirao" });

        var formacaoResult = Formacao.Criar("4-3-3");
        Assert.True(formacaoResult.IsSuccess);

        return (clube, formacaoResult.Value);
    }

    private static ClubeParticipante CriarClubeParticipante(string nome)
    {
        var (clube, formacao) = CriarClubeMundo(nome);
        return new ClubeParticipante(clube, formacao);
    }

    [Fact]
    public void SaveReal_DeTemporadaComPartidasSimuladas_NaoContemMarcadoresTextuaisDeMatchState()
    {
        var temporada = new Temporada(seed: 4242UL);

        var mandante = CriarClubeParticipante("Clube Mandante Enc");
        var visitante = CriarClubeParticipante("Clube Visitante Enc");
        var clubes = new List<ClubeParticipante> { mandante, visitante };

        var competitionConfig = new CompetitionConfig(
            "Brasileirao", FormatoCompeticao.PontosCorridos, NumeroRodadas: 1, NumeroParticipantes: 2,
            CriteriosDesempate: new[] { "Pontos", "SaldoDeGols" },
            KnockoutRules: new KnockoutRules(TemProrrogacao: false, TemPenaltis: false, GolForaDesempata: false),
            ClassificadosPorFase: 0);

        var faseId = FaseId.New();
        var fase = new Fase(faseId, "Turno Unico", competitionConfig, indice: 0);

        var confronto = new Confronto(
            ConfrontoId.New(), mandante.Id, visitante.Id, "Brasileirao", faseId, rodadaIndice: 0);
        confronto.IniciarPartida();

        // Eventos de partida reais (públicos) — devem sobreviver ao save
        // normalmente (não são o alvo desta restrição); apenas o estado
        // transiente/interno da simulação (MatchState/BallState/PlayerState)
        // é proibido.
        var eventos = new[]
        {
            new EventoDePartida(
                timestampTick: 100,
                tipo: TipoEvento.Gol,
                autorId: null,
                alvoId: null,
                clubeId: mandante.Id,
                posX: 50,
                posY: 34,
                descricao: "Gol do mandante",
                metadata: null,
                matchId: 1),
        };
        var resultado = new MatchResult(
            new Score(2, 1), eventos, MotivoEncerramento.TempoNormal, totalTicksExecutados: 5400, duracaoReal: TimeSpan.Zero);
        confronto.RegistrarResultado(resultado);

        var rodada = new Rodada(RodadaId.New(), indice: 0, new[] { confronto });
        fase.AdicionarRodada(rodada);

        var classificacaoFase = new ClassificacaoFase(faseId);
        classificacaoFase.RegistrarConfrontoEncerrado(confronto, resultado);

        var caminho = Path.Combine(Path.GetTempPath(), $"fut_save_encapsulamento_{Guid.NewGuid():N}.json");

        try
        {
            SeasonSaveService.Salvar(
                temporada,
                clubes,
                new List<Fase> { fase },
                new List<ClassificacaoFase> { classificacaoFase },
                new Dictionary<JogadorId, EstatisticaJogador>(),
                new Dictionary<ClubeParticipanteId, EstatisticaClube>(),
                caminho,
                eventosAcumulados: Array.Empty<EventoDePartidaSnapshot>(),
                records: null);

            var json = File.ReadAllText(caminho);

            // Marcadores textuais distintivos de campos de MatchState/BallState/
            // PlayerState que não têm motivo estrutural para aparecer em nenhum
            // record de SeasonSnapshot (nomes de propriedade específicos do
            // estado transiente de simulação, nunca reaproveitados pelo modelo
            // de save).
            var marcadoresProibidos = new[]
            {
                "VelocidadeX", "VelocidadeY", "ComBola", "UltimoToque",
                "SubstitutosMandante", "SubstitutosVisitante",
                "EventosTickCorrente", "EscMandante", "EscVisitante",
                "\"MatchState\"", "\"BallState\"", "\"PlayerState\"",
            };

            foreach (var marcador in marcadoresProibidos)
            {
                Assert.DoesNotContain(marcador, json);
            }
        }
        finally
        {
            if (File.Exists(caminho))
            {
                File.Delete(caminho);
            }
        }
    }

    // ──────────────────────────────
    // Critério de aceite 3: controle negativo — prova que a suíte de
    // reflexão de fato detectaria uma violação, caso uma existisse. Usa um
    // tipo fixture propositalmente inválido (declarado apenas dentro deste
    // teste, nunca em código de produção) que expõe MatchState publicamente;
    // o teste passa quando o helper de reflexão corretamente falha ao
    // validar esse fixture.
    // ──────────────────────────────

    /// <summary>
    /// Fixture genérica inválida de propósito — quando instanciada com
    /// <c>MatchState</c> (tipo <c>internal</c> de <c>MatchEngine</c>) como
    /// argumento de tipo, expõe publicamente uma propriedade desse tipo,
    /// simulando a violação que a Tarefa 8.10 existe para impedir. É
    /// genérica (em vez de referenciar <c>MatchState</c> diretamente) porque
    /// o assembly de testes não tem <c>InternalsVisibleTo</c> de
    /// <c>MatchEngine</c> (confirmado ausente em todo o repositório) — não
    /// haveria como declarar <c>MatchState EstadoVazado {{ get; set; }}</c>
    /// em tempo de compilação. Não é código de produção: existe apenas para
    /// provar que <see cref="AssertTipoPublicoNaoExpoeTiposProibidos"/> de
    /// fato falharia diante de uma violação real, em vez de sempre passar
    /// por construção (ex.: bug no próprio detector).
    /// </summary>
    public sealed class FixtureComVazamentoProposital<T>
    {
        public T? EstadoVazado { get; set; }
    }

    [Fact]
    public void DetectorDeReflexao_AcusaViolacaoQuandoTipoFixtureExpoeMatchStatePublicamente()
    {
        var matchStateType = MatchEngineAssembly.GetType("FutSimulator.MatchEngine.MatchState");
        Assert.NotNull(matchStateType);

        var proibido = new HashSet<Type> { matchStateType! };
        var tipoFixtureComVazamento = typeof(FixtureComVazamentoProposital<>).MakeGenericType(matchStateType!);

        // O detector deve acusar a violação (lançar) ao inspecionar a
        // fixture instanciada com MatchState, confirmando que ele funciona.
        // A exceção concreta é DoesNotContainException (assertividade do
        // Assert.DoesNotContain interno), uma subclasse de XunitException.
        var excecao = Assert.Throws<Xunit.Sdk.DoesNotContainException>(() =>
            AssertTipoPublicoNaoExpoeTiposProibidos(tipoFixtureComVazamento, proibido));
        Assert.IsAssignableFrom<Xunit.Sdk.XunitException>(excecao);
    }
}
