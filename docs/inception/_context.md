# _context.md — Inception

> Gerado em: 2026-07-23 | Fontes: vision.md, specification.md | Palavras: ~720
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

### Requisitos Funcionais (29 RF)

**Ciclo de temporada** (RF-01–08): Iniciar temporada, formação permanente, Draft global, escalação + TeamIdentity, calendário (Brasileirão + Copa do Brasil + Libertadores), avançar partida a partida, estatísticas finais.

**Draft** (RF-09–13): Pool global de jogadores; 5 candidatos por slot posicional; user escolhe 1, IA aleatória escolhe 1; 20 jogadores exatos.

**Preparação** (RF-14–15): Ajustar escalação + TeamIdentity antes de cada partida; validar contra formação.

**Simulação** (RF-16–20): Assistir (2D/texto, 1x–8x) ou simular sem renderização; substituições/ajustes; regras completas (faltas, cartões, impedimento, escanteios, pênaltis); KnockoutRules em mata-mata.

**Rodada** (RF-21–22): Partidas simultâneas, mesma Match Engine; atualizar classificações/estatísticas pós-rodada.

**Persistência** (RF-23–25): Save entre partidas (temporada, competições, elencos — **não** MatchState); load reconstrói exatamente.

**Dados** (RF-26–27): Carregar de JSON/CSV externo; fail-fast em dados ausentes.

**Debug** (RF-28–29): Inspecionar decisões Utility AI; log de eventos acessível.

### Regras de Negócio (30 RN)

**Match Engine** (RN-01–06): Zero scripts; IA sem identidade de jogador; Overall só p/ exibição; zero favorecimento; toda decisão justificável; só Match Engine muta MatchState.

**Engine única** (RN-07–09): Mesma engine p/ partidas assistidas/não-assistidas; estatísticas só do log.

**Temporada** (RN-10–13): Draft obrigatório; elenco imutável; atributos estáticos; fadiga intra-partida apenas.

**Draft** (RN-14–19): Global e simultâneo; 5 candidatos posicionais; IA aleatória; 20 jogadores; formação permanente; zero duplicação.

**Competições** (RN-20–22): Regras declarativas em CompetitionConfig; estrangeiros só Libertadores; sem gol fora.

**Dados** (RN-23): Só de arquivos externos, sem geração fictícia.

**Papel do usuário** (RN-24–26): Exclusivamente treinador; sem mercado/finanças; sem alteração direta de MatchState.

**Setup** (RN-27–28): TeamIdentity e escalação válida obrigatórias.

**Aleatoriedade** (RN-29–30): RandomEngine central; determinismo total (mesma seed → mesmos eventos).

### Requisitos Não-Funcionais (11 NFR)

**Performance** (NFR-01–03): Rodada ≤5s, temporada ≤3min; velocidades 1x–8x.

**Determinismo** (NFR-04–05): Partida reproduzível; log reconstrói narrativa.

**Modularidade** (NFR-06–07): Trocar camadas sem tocar Match Engine; docs agnósticas.

**Persistência** (NFR-08–09): Save/load só entre partidas; save auto-suficiente.

**Extensibilidade** (NFR-10–11): Novas competições via config; dados editáveis pela comunidade.

## Estado atual

- Vision consolidada: Fut Simulator é simulador de temporada offline single-player.
- 29 RF especificados e mapeados em 8 áreas funcionais.
- 30 RN invioláveis estabelecidas (Match Engine, Draft, Temporada, Competições, Dados, Papel, Setup, Aleatoriedade).
- 11 NFR definidos (Performance, Determinismo, Modularidade, Persistência, Extensibilidade).
- MVP scope claro com 7 marcos de roadmap.
- Fora de escopo: Multiplayer, Mercado, Finanças, Evolução de Jogadores, Lesões, Seleções, Editor Gráfico.
- ✅ **Sprint 2 implementada**: código de Season + Draft System confirma RN-10 a RN-19, RN-29, RN-30 (Draft obrigatório, elenco imutável, Draft global, 5 candidatos, IA aleatória, 20 jogadores, formação permanente, zero duplicação, RandomEngine central, determinismo).

## Referências para aprofundamento

- Para **visão e scope** → `docs/inception/vision.md`
- Para **especificação técnica completa (RF/RN/NFR)** → `docs/inception/specification.md`
- Para **modelo de domínio** → `docs/analysis/full_domain_model.md`
- Para **roadmap oficial (7 marcos)** → `docs/inception/vision.md` seção 7
