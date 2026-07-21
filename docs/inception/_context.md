# _context.md — Inception

> Gerado em: 2026-07-21 | Fontes: vision.md, specification.md | Palavras: ~750
> Atualizar quando: escopo MVP mudar, novo RF/RN/NFR, marco de valor redefinido

## O que esta pasta contém

Visão de produto e especificação técnica do Fut Simulator. Define escopo do MVP, papel do usuário, requisitos funcionais (29 RF), regras de negócio invioláveis (30 RN), e requisitos não-funcionais (11 NFR). **Specification.md é fonte de verdade**: todas as decisões de implementação devem estar alinhadas com ela.

## Pontos-chave para agentes

### Vision: O que é o Fut Simulator

**Frase-chave**: Simulador de futebol onde o usuário (treinador) monta um elenco via Draft, define identidade tática, e acompanha uma temporada completa emergindo **exclusivamente da Match Engine**.

**Filosofia**:
- A temporada é o jogo; a partida é apenas unidade dela.
- Nada é scriptado. Todo evento (gol, erro, virada) emerge de atributos + funções táticas + contexto + probabilidade.
- Neutralidade absoluta: IA não conhece nomes de jogadores, só atributos/posição/função/contexto.
- Uma Match Engine única para partidas assistidas e não-assistidas (mesma lógica, renderização diferente).

**Papel do usuário**: **Treinador apenas**. Responsabilidades: escolher formação (permanente), montar elenco (Draft), definir escalação (11 titulares + reservas, alterável entre partidas), configurar TeamIdentity (visão tática, pressão, linha defensiva, amplitude, ritmo, construção, transição), fazer substituições/ajustes durante partidas.

**Público-alvo**: Fãs de simulação tática (Football Manager / PES Manager Mode), jogadores que valorizam rejogabilidade, comunidade offline single-player.

### Marco de Valor do MVP

> **Conseguir iniciar uma temporada, montar elenco via Draft, configurar equipe, simular temporada até conhecer campeões e estatísticas finais.**

O MVP entrega loop macro completo (7 marcos): Banco de dados → Draft → Team Setup → Match Engine → Competition System → Simulação completa → Estatísticas.

### Requisitos Funcionais (29 RF) — Agrupados por Area

**Ciclo de temporada** (RF-01–08): Iniciar temporada, escolher formação (permanente), executar Draft global, configurar escalação inicial + TeamIdentity, gerar calendário (Brasileirão 38 rodadas + Copa do Brasil + Libertadores), avançar partida por partida, apresentar campeões/estatísticas.

**Draft** (RF-09–13): Pool = todos jogadores Série A + estrangeiros Libertadores. Para cada slot: sortear 5 candidatos da posição, escolher 1 (user ou IA aleatória). Draft termina em 20 jogadores (11 titulares + 9 reservas).

**Preparação de partida** (RF-14–15): Antes de cada partida, ajustar escalação + TeamIdentity. Validar que escalação respeita formação e TeamIdentity está definida.

**Simulação de partida** (RF-16–20): User escolhe assistir (2D/texto, 1x/2x/4x/8x) ou simular sem renderização. Durante partida: fazer substituições/ajustes táticos. Match Engine simula 2 tempos 45min + acréscimos (faltas, cartões, impedimento, laterais, escanteios, tiros de meta, pênaltis). Em mata-mata com empate: aplicar KnockoutRules (prorrogação/pênaltis). Persistir: placar, log de eventos, estatísticas jogadores, classificação.

**Rodada** (RF-21–22): Rodada agrupa partidas simultâneas. Mesma Match Engine para user e demais. Após rodada: atualizar classificações, artilharia, estatísticas, resumo.

**Persistência** (RF-23–25): User salva entre partidas (contém temporada, competições, calendário, classificações, estatísticas, elencos, TeamIdentity, escalações — **não** MatchState). Load retoma exatamente do ponto anterior.

**Dados** (RF-26–27): Carregar clubes, jogadores, estádios, competições de arquivos externos (JSON/CSV). Validar integridade; fail-fast se dados obrigatórios ausentes.

**Debug e explicabilidade** (RF-28–29): Modo debug: inspecionar qualquer decisão Utility AI (candidatos, scores, ação). Log de eventos acessível.

### Regras de Negócio Invioláveis (30 RN) — Agrupadas por Area

**Match Engine (RN-01–06)**: Nenhum evento é scriptado; tudo emerge de Utility AI + Probability Engine. IA não conhece identidade de jogador (proibir "se X then Y"). Overall é apenas para apresentação, proibido em cálculos. Zero favorecimento artificial. Toda decisão justificável (debug). Match Engine única responsável por alterar MatchState.

**Engine única (RN-07–09)**: Uma e apenas uma Match Engine. Proibir motor "rápido" ou simplificado. Partida assistida/não-assistida mesma engine, só renderização muda. Estatísticas derivadas exclusivamente de log de EventoDePartida.

**Temporada (RN-10–13)**: Toda temporada começa com Draft global obrigatório. Elenco imutável do fim do Draft até fim da temporada (zero transferências). Atributos jogadores estáticos durante temporada (zero evolução/lesão/forma). Fadiga existe intra-partida apenas; full recovery entre partidas.

**Draft (RN-14–19)**: Global e simultâneo. Sorteia 5 candidatos posicionais, escolhe 1. Zero vantagem informacional. IA escolhe aleatoriamente (proibir enviesar por atributo). 20 jogadores exatos. Formação escolhida antes do Draft é permanente. Cada jogador do pool pertence a um único elenco.

**Competições (RN-20–22)**: Regras declarativas em CompetitionConfig. Proibir lógica de competição hardcoded na Match Engine. Clube estrangeiro participa só Libertadores. Gol fora de casa é proibido como critério de desempate.

**Dados (RN-23)**: Só carregam de arquivos externos. Zero dados embutidos no código. Zero geração fictícia silenciosa.

**Papel do usuário (RN-24–26)**: Exclusivamente treinador. Proibir mercado/finanças/contratações/evolução. User intervém só via substituições, TeamIdentity, ajustes táticos. Nunca alterar MatchState diretamente.

**Setup obrigatório (RN-27–28)**: Toda partida exige TeamIdentity válida para ambos clubes. Exige escalação válida de acordo com formação.

**Aleatoriedade e determinismo (RN-29–30)**: Toda aleatoriedade vem de RandomEngine central. Mesma BD + configuração + seed + entradas do usuário → mesma sequência de eventos (determinismo total).

### Requisitos Não-Funcionais (11 NFR) — Agrupados

**Performance** (NFR-01–03): Rodada completa Brasileirão (10 partidas) ≤5s sem renderização. Temporada completa (38 rodadas + Copa + Libertadores) ≤3min sem renderização. Partida assistida tempo real em 1x, com 2x/4x/8x disponível.

**Determinismo/Reprodutibilidade** (NFR-04–05): Partida reproduzível a partir de estado inicial + seed + entradas do user. Log de eventos suficiente para reconstruir narrativa completa.

**Modularidade/Agnosticismo** (NFR-06–07): Arquitetura modular, desacoplada. Trocar camada de apresentação/persistência/I/O sem tocar Match Engine. Documentação agnóstica de stack.

**Persistência** (NFR-08–09): Save/load só entre partidas, nunca durante. Save é auto-suficiente.

**Extensibilidade** (NFR-10–11): Novas competições só via CompetitionConfig, zero alteração Match Engine. Dados editáveis pela comunidade.

## Estado atual

- Vision consolidada: Fut Simulator é simulador de temporada offline single-player.
- 29 RF especificados e mapeados em 8 áreas funcionais.
- 30 RN invioláveis estabelecidas (Match Engine, Draft, Temporada, Competições, Dados, Papel, Setup, Aleatoriedade).
- 11 NFR definidos (Performance, Determinismo, Modularidade, Persistência, Extensibilidade).
- MVP scope claro com 7 marcos de roadmap.
- Fora de escopo: Multiplayer, Mercado, Finanças, Evolução de Jogadores, Lesões, Seleções, Editor Gráfico.

## Referências para aprofundamento

- Para **visão e scope** → `docs/inception/vision.md`
- Para **especificação técnica completa (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
- Para **roadmap oficial (7 marcos)** → `docs/inception/vision.md` seção 7
