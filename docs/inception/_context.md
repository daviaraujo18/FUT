# _context.md — Inception

> Gerado em: 2026-07-23 | Atualizado em: 2026-08-20 | Fontes: vision.md, specification.md, prd_multiplayer.md | Palavras: ~800
> Atualizar quando: escopo MVP mudar, novo RF/RN/NFR, marco de valor redefinido, novo PRD de feature v2

## O que esta pasta contém

Visão de produto e especificação técnica do Fut Simulator (MVP, papel do usuário, 29 RF, 30 RN, 11 NFR). **Specification.md é fonte de verdade**. Contém também `prd_multiplayer.md`, PRD exploratório de feature v2 (multiplayer online) — **não faz parte do roadmap atual**.

## Pontos-chave para agentes

### Vision: O que é o Fut Simulator

**Frase-chave**: Simulador de futebol onde o usuário (treinador) monta um elenco via Draft, define identidade tática, e acompanha uma temporada completa emergindo **exclusivamente da Match Engine**.

**Filosofia**: temporada é o jogo, partida é unidade dela; nada é scriptado (todo evento emerge de atributos+funções táticas+contexto+probabilidade); neutralidade absoluta (IA não conhece nomes de jogadores); Match Engine única para partidas assistidas/não-assistidas.

**Papel do usuário**: **Treinador apenas** — formação (permanente), elenco (Draft), escalação (11 titulares+reservas, alterável entre partidas), TeamIdentity (visão tática, pressão, linha defensiva, amplitude, ritmo, construção, transição), substituições/ajustes durante partidas.

**Público-alvo**: fãs de simulação tática (Football Manager/PES Manager Mode), comunidade offline single-player.

### Marco de Valor do MVP

> **Conseguir iniciar uma temporada, montar elenco via Draft, configurar equipe, simular temporada até conhecer campeões e estatísticas finais.**

7 marcos: Banco de dados → Draft → Team Setup → Match Engine → Competition System → Simulação completa → Estatísticas.

### Requisitos Funcionais (29 RF)

**Ciclo de temporada** (RF-01–08): iniciar temporada, formação permanente, Draft global, escalação+TeamIdentity, calendário (Brasileirão+Copa do Brasil+Libertadores), avançar partida a partida, estatísticas finais. **Draft** (RF-09–13): pool global, 5 candidatos/slot, user escolhe 1 + IA aleatória escolhe 1, 20 jogadores exatos. **Preparação** (RF-14–15): ajustar escalação/TeamIdentity antes de cada partida, validar contra formação. **Simulação** (RF-16–20): assistir (2D/texto, 1x–8x) ou sem renderização; substituições/ajustes; regras completas (faltas, cartões, impedimento, escanteios, pênaltis); KnockoutRules em mata-mata. **Rodada** (RF-21–22): partidas simultâneas mesma Match Engine; atualizar classificações/estatísticas pós-rodada. **Persistência** (RF-23–25): save entre partidas (não MatchState); load reconstrói exatamente. **Dados** (RF-26–27): JSON/CSV externo; fail-fast. **Debug** (RF-28–29): inspecionar Utility AI; log de eventos acessível.

### Regras de Negócio (30 RN)

**Match Engine** (RN-01–06): zero scripts; IA sem identidade de jogador; Overall só p/ exibição; zero favorecimento; decisão justificável; só Match Engine muta MatchState. **Engine única** (RN-07–09): mesma engine assistida/não-assistida; estatísticas só do log. **Temporada** (RN-10–13): Draft obrigatório; elenco imutável; atributos estáticos; fadiga intra-partida. **Draft** (RN-14–19): global/simultâneo; 5 candidatos; IA aleatória; 20 jogadores; formação permanente; zero duplicação. **Competições** (RN-20–22): regras declarativas via CompetitionConfig; estrangeiros só Libertadores; sem gol fora. **Dados** (RN-23): só arquivos externos. **Papel do usuário** (RN-24–26): exclusivamente treinador; sem mercado/finanças; sem alteração direta de MatchState. **Setup** (RN-27–28): TeamIdentity/escalação válida obrigatórias. **Aleatoriedade** (RN-29–30): RandomEngine central; determinismo total.

### Requisitos Não-Funcionais (11 NFR)

**Performance** (NFR-01–03): rodada ≤5s, temporada ≤3min, velocidades 1x–8x. **Determinismo** (NFR-04–05): partida reproduzível, log reconstrói narrativa. **Modularidade** (NFR-06–07): trocar camadas sem tocar Match Engine, docs agnósticas. **Persistência** (NFR-08–09): save/load só entre partidas, save auto-suficiente. **Extensibilidade** (NFR-10–11): novas competições via config, dados editáveis pela comunidade.

### prd_multiplayer.md — PRD Multiplayer (v2, fora do roadmap atual)

**Status**: exploração de brainstorm (2026-08-20), **pós-roadmap**. Sprint 11 (`Presentation.TwoD`) continua sendo a última sprint planejada, sem alteração; nada deste PRD é implementado ou agendado agora.

**Escopo**: salas online (código de sala), até ~6 jogadores humanos criando clube fictício do zero e draftando do pool global (RN-14–19 preservado). Ready-check coletivo entre rodadas (sem timeout — sala trava se alguém não confirmar, risco aceito). Confrontos CPU×CPU/Player×CPU/Player×Player (RN-06 preservada). Modo espectador; sala sobrevive à saída do host. Fora de escopo: chat, replay, link de convite, hot-seat local.

**Atenção — afeta código já entregue (Sprint 10)**: exigiria migrar também o single-player atual (`SelecaoDeClubeConsole`) para "clube fictício + Draft". Decisão confirmada. **Avaliação de impacto concluída pelo CTO (2026-08-20)**: escopo localizado (não toca domínio, só `Presentation.Text`), RN-23 sem conflito (nota adicionada em `specification.md`); **recomendação: adiar para a primeira tarefa técnica da sprint de abertura da v2** (evita retrabalho — multiplayer precisa do mesmo modelo). Não agendada agora; Sprint 11 sem alteração. Detalhe completo em `prd_multiplayer.md`, seção "Avaliação de Impacto — CTO, 2026-08-20".

**Dependências não resolvidas**: infra de rede online, ready-check (inexistente hoje), extensão de `IMatchCommand` para múltiplas fontes humanas.

## Estado atual

- Vision consolidada: Fut Simulator é simulador de temporada offline single-player. MVP scope claro (7 marcos de roadmap).
- 29 RF, 30 RN invioláveis, 11 NFR especificados.
- Fora de escopo v1: Multiplayer, Mercado, Finanças, Evolução de Jogadores, Lesões, Seleções, Editor Gráfico.
- ✅ **Sprint 2 implementada**: Season + Draft System confirma RN-10–19, RN-29–30.
- 🆕 **PRD Multiplayer (v2) registrado (2026-08-20)** — exploratório, não altera o estado "ativo" do projeto. Roadmap oficial permanece: Sprint 11 (`Presentation.TwoD`) é a última sprint planejada. Multiplayer é trabalho futuro pós-roadmap, sem sprint atribuída.
- ⚠️ Pendência sinalizada (fora do escopo do PRD): possível mudança retroativa no fluxo single-player da Sprint 10 (clube fictício + Draft em vez de seleção de clube existente) — decisão de produto confirmada, avaliação de impacto ainda não agendada.

## Referências para aprofundamento

- Para **visão e scope** → `docs/inception/vision.md`
- Para **especificação técnica completa (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **PRD exploratório de multiplayer (v2, fora do roadmap atual)** → `docs/inception/prd_multiplayer.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
- Para **roadmap oficial (7 marcos)** → `docs/inception/vision.md` seção 7
