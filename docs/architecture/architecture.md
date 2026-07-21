# Architecture — Fut Simulator

> **Status: DEFINIDA pelo agente `cto` em 2026-07-21.** Ver `decisions.md` para os ADRs completos com alternativas e justificativas. Este documento descreve a visão consolidada resultante dessas decisões.

## 1. Escopo desta arquitetura

- Ambiente-alvo: single-player desktop offline (Windows/Linux/macOS via .NET 8).
- Modos de apresentação: 2D e texto, ambos plugáveis e desacoplados da simulação.
- Persistência local (save/load entre partidas, nunca durante).
- Dados de mundo (clubes, jogadores, estádios, competições) carregados de arquivos JSON externos.

## 2. Stack técnica (resumo — ver ADR-001 a ADR-008)

| Decisão | Escolha |
|---|---|
| Linguagem/runtime | C# / .NET 8 (LTS) |
| Renderização 2D | **Em aberto** (Godot/MonoGame/raylib-cs — ver ADR-002) |
| Modo texto | Console/terminal, projeto próprio, sem dependência de motor gráfico |
| Persistência | JSON versionado (`System.Text.Json`), um save = snapshot da Temporada |
| Dados de mundo | JSON (CSV como possível formato adicional — em aberto) |
| Comunicação entre módulos | Event Bus in-process síncrono |
| Aleatoriedade | `RandomEngine` central com seeds derivados por contexto |
| Testes | xUnit + suíte de replay determinístico |

## 3. Restrições que a arquitetura honra

- **Match Engine única** (RN-07, RN-08) — um único projeto `MatchEngine`, sem variante "rápida"/simplificada. Partida assistida e não-assistida executam exatamente o mesmo código; a única diferença é se há ou não um assinante de Rendering no Event Bus.
- **Modularidade** (NFR-06/07) — cada subdomínio é um projeto (class library) isolado, comunicando-se apenas por interfaces/contratos e pelo Event Bus. `MatchEngine` não referencia nenhum projeto de `Presentation.*`; a dependência é sempre em uma direção (Presentation → contratos ← MatchEngine).
- **Determinismo total** (RN-30) — todo consumo de aleatoriedade passa pelo `RandomEngine` central (RN-29); nenhuma outra fonte de entropia é permitida em nenhum módulo.
- **Explicabilidade** (RN-05, RF-28/29) — decisões da Utility AI expõem seus candidatos e scores através do módulo `Debug`, que assina o Event Bus como qualquer outro consumidor read-only.
- **Performance** (NFR-01/02) — arquitetura headless-first: a simulação nunca depende de renderização para avançar; seeds derivados por partida permitem paralelizar uma rodada sem custo de redesenho, se necessário (ADR-005).
- **Só a Match Engine muta MatchState** (RN-06) — reforçado estruturalmente: `MatchState` é um tipo interno do projeto `MatchEngine`; os demais projetos recebem apenas eventos (`EventoDePartida`) e vistas somente-leitura, nunca uma referência mutável ao estado.

## 4. Visão de camadas/módulos

```
┌─────────────────────────────────────────────────────────────────────┐
│                              App (composition root)                  │
│  Bootstrapa DI, escolhe Presentation ativa, orquestra ciclo de vida.  │
└───────────────┬───────────────────────────────────────┬──────────────┘
                │                                         │
   ┌────────────▼────────────┐              ┌─────────────▼──────────────┐
   │      Presentation        │              │        Persistence          │
   │  Text (console)          │              │  Save/Load JSON versionado  │
   │  TwoD (motor a definir)  │              │  (Season + Competitions +   │
   │  Debug view              │              │   Standings + Stats +       │
   │  — só leem via EventBus  │              │   Elencos + TeamIdentity +  │
   │    e contratos read-only │              │   Escalações; NUNCA         │
   └────────────┬─────────────┘              │   MatchState)               │
                │  (assina eventos)          └─────────────┬───────────────┘
                │                                            │ (lê/escreve
                │                                            │  entre partidas)
   ┌────────────▼────────────────────────────────────────────▼───────────┐
   │                              Event Bus (in-process, síncrono)        │
   └───────────┬──────────────────────────────────────────────┬──────────┘
               │ publica EventoDePartida                       │ consome
               │                                                │
   ┌───────────▼───────────┐                         ┌──────────▼─────────┐
   │      MatchEngine        │                         │        Stats        │
   │  MatchState (privado)   │  ◄── única a mutar ──►  │  Classificação,      │
   │  Perception             │      MatchState          │  EstatísticaJogador, │
   │  Utility AI              │                         │  EstatísticaClube,   │
   │  Probability Engine      │                         │  SeasonRecords       │
   │  Movement/Ball/Rules     │                         │  (derivados só do    │
   │  (regras completas:       │                         │   log de eventos)    │
   │   faltas, cartões,        │                         └──────────────────────┘
   │   impedimento, subs,      │
   │   pênaltis, prorrogação) │
   └───────────┬───────────────┘
               │ consome RandomEngine (seed por partida)
               │ recebe Escalação + TeamIdentity
   ┌───────────▼───────────────────────────────────────────────────────┐
   │                          Competition System                        │
   │  Fase, Rodada, Confronto, calendário, KnockoutRules,                │
   │  aplica CompetitionConfig declarativo (zero lógica hardcoded)       │
   └───────────┬─────────────────────────────────────────────────────────┘
               │ opera sobre
   ┌───────────▼───────────────────────────────────────────────────────┐
   │                              Season                                 │
   │  Temporada, Draft, ClubeParticipante, Elenco, Formação,             │
   │  Escalação, TeamIdentity — ciclo de vida da temporada               │
   └───────────┬─────────────────────────────────────────────────────────┘
               │ consulta
   ┌───────────▼───────────────────────────────────────────────────────┐
   │                                World                                │
   │  Clube, Jogador, Estádio, CompetitionConfig (entidades permanentes) │
   └───────────┬─────────────────────────────────────────────────────────┘
               │ materializado por
   ┌───────────▼───────────────────────────────────────────────────────┐
   │                             DataLoader                              │
   │  Leitura/parsing/validação de JSON externo. Fail-fast se dado       │
   │  obrigatório ausente (RF-26/27). Zero conteúdo embutido no código.  │
   └─────────────────────────────────────────────────────────────────────┘

   ┌─────────────────────────────────────────────────────────────────────┐
   │                                 Core                                  │
   │  RandomEngine central, Event Bus, tipos-base, invariantes.            │
   │  Referenciado por todos os módulos acima (dependência transversal).   │
   └─────────────────────────────────────────────────────────────────────┘
```

## 5. Módulos (visão geral — detalhamento completo em `systems.md`)

- **Core** — RandomEngine, Event Bus, tipos-base, invariantes, utilitários. Base de todos os outros módulos.
- **DataLoader** — leitura, parsing e validação de JSON de clubes, jogadores, estádios, `CompetitionConfig`.
- **World** — entidades permanentes: `Clube`, `Jogador`, `Estádio`, `CompetitionConfig`.
- **Season** — ciclo de vida da `Temporada`, `Draft`, `ClubeParticipante`, `Elenco`, `Formação`, `Escalação`, `TeamIdentity`.
- **Draft System** — subcomponente de `Season`: sorteio de 5 candidatos por slot posicional, escolha (user/IA aleatória), produção de 20 Elencos exatos.
- **Competition System** — geração de calendário, `Fase`, `Rodada`, `Confronto`, `KnockoutRules`, classificação, tudo orientado por `CompetitionConfig` declarativo.
- **Match Engine** — motor único e determinístico: `MatchState` (privado), Perception, Utility AI, Probability Engine, Movement/Ball, Rules Engine (faltas, cartões, impedimento, substituições, pênaltis, prorrogação).
- **Utility AI** — subcomponente da Match Engine: decide ação de cada jogador a cada tick com base em atributos, função tática, contexto e percepção — nunca identidade (RN-02).
- **Probability Engine** — subcomponente da Match Engine: resolve sucesso/falha de ações escolhidas, consumindo exclusivamente o RandomEngine central.
- **RandomEngine** — fonte única de aleatoriedade (vive em `Core`, mas conceitualmente crítico o bastante para aparecer como módulo próprio na análise de dependências).
- **Stats** — deriva `Classificação`, `EstatísticaJogador`, `EstatísticaClube`, `SeasonRecords` exclusivamente do log de `EventoDePartida`.
- **Persistence** — save/load JSON versionado, apenas entre partidas.
- **Presentation (2D/texto)** — camadas de apresentação plugáveis, assinantes read-only do Event Bus.
- **Debug** — inspeção de decisões da Utility AI e do log de eventos, também assinante read-only do Event Bus.
- **Event Bus** — mecanismo de comunicação in-process que desacopla Match Engine de todo consumidor (Rendering, Stats, Debug).

## 6. Direção de dependências (regra geral)

```
Presentation ─┐
Debug ────────┼──► (leem contratos/eventos, nunca escrevem)
Stats ────────┘
                     ▲
                     │ publica eventos
              MatchEngine
                     │ consome
        Competition System / Season / World
                     │ consulta
                DataLoader
                     │
                   Core (RandomEngine, EventBus) — base transversal
```

Nenhum módulo "de baixo" (Core, DataLoader, World) conhece módulos "de cima" (Presentation, Stats, Debug). A Match Engine nunca referencia projetos de Presentation.

## 7. Próximo passo do AI Workflow

Com stack, ADRs, sistemas (`systems.md`) e integração (`integration.md`) definidos, o próximo agente recomendado é o **`project-planner`**, para montar o `implementation_plan.md` com todas as sprints do MVP a partir dos 7 marcos do roadmap oficial (Banco de dados → Draft → Team Setup → Match Engine → Competition System → Simulação completa → Estatísticas), já usando os nomes de módulo e limites de dependência definidos aqui.
