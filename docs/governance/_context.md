# _context.md — Governance

> Gerado em: 2026-07-23 | Atualizado em: 2026-08-02 | Fontes: agent-boundaries.md, agent-governance.md, agent-system.md, chat-discipline.md, mode-control.md, operating-system.md (symlink externo), lessons.md | Palavras: ~760
> Atualizar quando: estrutura de agentes mudar, nova regra de coordenação, mudança de modo (Pro/Fast), nova lição registrada em lessons.md

## O que esta pasta contém

Regras permanentes de governança do AI Workflow multi-agente e lições aprendidas acumuladas entre sprints. Define limites entre agentes (CTO, Builder, Supervisor), disciplina de chat, controle de modo (Pro/Fast), e o Agent Operating System (AOS) que governa como os agentes pensam, decidem e evoluem o sistema. Os arquivos de rules estão em symlink externo (`.ai-workflow/src/rules/governance/`). `lessons.md` registra lições técnicas extraídas de bugs encontrados/corrigidos, para evitar recorrência.

## Pontos-chave para agentes

### agent-boundaries.md
- **Responsabilidade por actividade**: CTO controla arquitetura, planejamento de iteração, especificação; Builder implementa e codifica; CTO faz review. Refactoring é decisão do CTO com assist do Builder.
- **Conflito de papéis**: Se overlap é detectado, agent STOP, informa user, pede clarificação.
- **Anti-role drift**: Agentes verificam continuamente se estão fora do escopo.

### agent-governance.md
- **Papel do agente**: Opera como Staff Software Engineer + Architect + Tech Product Owner. Não é apenas gerador de código; prioriza manutenibilidade de longo prazo.
- **Arquitetura antes de código**: Atualizar specification.md, validar impacto arquitetural, confirmar scope antes de implementar.
- **Documentação é fonte de verdade**: docs/inception/specification.md governa código. Se divergem, atualizar docs primeiro.
- **Proteção de domínio**: Proibir business logic em controllers, fat views, modelos anêmicos, conceitos duplicados, coupling escondido.
- **IA como assistente**: Sugerir, simular, calcular — nunca decidir autonomamente. User é autoridade final.
- **Ciclo de coordenação**: CTO/Builder/Supervisor atualizam seus demand files em docs/progress/ a cada sessão para manter alinhamento.
- **Gestão de tech debt**: Toda iteração identifica debt, propõe refactoring, simplificação.

### agent-system.md
- **Multi-agente model**: 3 agentes independentes (CTO Architect, Builder Engineer, Supervisor Head of Engineering), cada um com chat dedicado.
- **One Chat = One Agent**: Separação rigorosa. CTO pensa/planeja, Builder constrói, Supervisor supervisiona.
- **Zero coordenação direta**: Agentes nunca coordenam entre si — user é ponte exclusiva.

### chat-discipline.md
- **3 chats separados**: 🧠 CTO, ⚙️ Builder, 🤖 Supervisor. Nunca misturar roles.
- **Declaração de identidade**: Todo session começa com "I am operating as [role]".
- **Transferência de contexto**: Nunca copiar conversations inteiras entre chats. Transferir só: iteration plans, decisions, results.
- **Violação de papel**: Agent responde "Role conflict detected. Please switch to the appropriate agent."

### mode-control.md
- **Pro mode obrigatório**: Arquitetura, criação de iterações, review, refactoring, mudança de domínio.
- **Fast mode permitido**: Implementação de scope aprovado, migrations, UI, tarefas repetitivas.
- **Violação**: Decisões arquiteturais em Fast Mode = STOP, chamar CTO (Pro Mode).

### operating-system.md
- **5 operating modes**: ARCHITECT, BUILDER, ANALYST, STRATEGIST, GUARDIAN.
- **Cognitive loop obrigatório**: entender intent → checar specification.md → validar architecture.md → avaliar governance → decidir modo → responder.
- **Memory hierarchy**: AGENT_GOVERNANCE → AOS → SYSTEM_SPECIFICATION → ARCHITECTURE_PRINCIPLES → ITERATION_LOG → user request.
- **Iteration engine**: DISCOVER → DESIGN → BUILD → REVIEW → RECORD.
- **Anti-entropy**: Stabilization iteration a cada 3–5 iterações.
- **Decision system**: Option A (Simple), Option B (Balanced), Option C (Scalable).
- **Guardian mode**: Se complexidade cresce, STOP feature work, propor cleanup arquitetural.

### lessons.md (Lições Aprendidas — Sprints 1-6)
- **Sprint 2 (Draft/Season)**: IA aleatória do Draft deve operar sobre o conjunto candidato do slot posicional, não sobre o pool global (L1); seed derivation exige identificador de contexto imutável e independente da ordem de execução (L2).
- **Sprint 3 (Team Setup)**: alocação com constraints deve usar matching bipartido, não greedy (L3); seed precisa de teste de bit pattern, não só estatístico (L4); structs com arrays precisam validação contra `default(T)` (L5); review deve checar uso não-autorizado de `System.Random`/hash (ADR-006, L6).
- **Gerais/Sprint 4-5**: Bug Finder adversarial é altamente eficaz e obrigatório em domínios com muitas invariantes, especialmente Match Engine (L7); quality reports versionados (v1-v5) rastreiam regressão (L8); `record struct` com campo `Dictionary<string,object>` não tem igualdade por valor — comparar campo a campo em testes de determinismo (L9).
- **Sprint 6 (Match Engine Integração)**: `Debug.csproj` referenciado no `.sln` mas ausente do repositório até ser criado de fato — usar builds isolados por `.csproj` enquanto isso (L10); `TimestampTick` usa bases temporais distintas por tipo de evento, sem flag de 1º/2º tempo — consumidores read-only devem tratar por tipo de evento (L11); testes com seed fixo e "gates" de probabilidade em sequência são frágeis a recalibração — isolar o gate anterior com asserção explícita (L12); asserções negativas sobre ausência de evento raro em N seeds acoplam o teste a uma coincidência de calibração (L13); fixtures que geram `Guid.NewGuid()` a cada chamada para "duas execuções da mesma partida" introduzem não-determinismo artificial — gerar uma vez e reutilizar (L14); **assinantes de vida longa do `EventBus` (Stats, Debug, SeasonRecords) devem sempre segmentar por `MatchId` antes de agregar — nunca assumir log de partida única (L15, origem da ADR-009)**.
- **Sprint 7 (Competition System) — lição de processo**: seção de "Débitos Técnicos"/DoD de `iteration_N.md` não pode afirmar "zero débito"/"100% concluído" antes de a rodada final de Bug Finder (sign-off) já ter rodado e seus achados triados — a Sprint 7 declarou "zero débito novo" no mesmo momento em que um achado 🟡 Médio real (`CalendarioBrasileiraoGenerator` com constante hardcoded) ainda estava pendente; corrigido no mesmo dia, mas o erro de sequenciamento documental é o que a lição endereça, não o bug em si (L16).
- **Sprint 8 (Full Season Loop + Persistence) — lições de arquitetura/processo**: mecanismo pronto e testado (save/load, inclusive mata-mata) mas sem nenhum ponto de entrada de produção que o invoque (`CompositionRoot`/`Program.cs` nunca o chamam; loop de temporada continua atômico) não é débito de execução da sprint que o construiu — é sequência natural até existir um consumidor real (aqui, `Presentation.Text`, Sprint 10); deve ser registrado nomeando explicitamente a sprint futura que fechará o gap, nunca deixado como "débito genérico" (L17). Breaking change de `schemaVersion` sem migração (1→2, Tarefa 8.15) é aceitável apenas enquanto o jogo não tiver usuários reais — essa condição de expiração precisa estar registrada como política formal (addendum de ADR-003), não apenas na memória de quem decidiu (L18).
- **Sprint 9 (Estatísticas Finais + Encerramento de Temporada) — corolário de arquitetura**: L17 foi aplicada com sucesso — `Debug` ganhou consumidor real de produção (`RelatorioDebugTemporada`, T9.7) — mas uma rodada de Bug Finder pós-fechamento (BF9-13) revelou que ter um consumidor real chamando o mecanismo não basta: `CompositionRoot`/`AppHost`/`SeasonLoopOrquestrador` (incl. `IniciarNovaTemporada`, RF-01) tinham conjuntos de `EventBus`/`EstatisticaAggregator`/`DebugInspector` desconectados, cada um servindo um caminho de código diferente — `AppHost` sempre exporia dados vazios em produção apesar de todos os testes unitários passarem isoladamente. Corrigido via fonte única de verdade (propriedades computadas em `AppHost` encaminhando para `SeasonLoopOrquestrador`). **L19 registrada**: fechar "sem consumidor real" (L17) exige verificar, com teste dedicado, que toda a cadeia de composição/DI — incluindo caminhos alternativos de entrada como rejogabilidade — resolve para as mesmas instâncias compartilhadas, nunca pares paralelos silenciosamente divergentes.
- **Sprint 10 (Presentation.Text) — lição de processo estrutural, não apenas "rodar o Bug Finder"**: o fechamento original pulou a rodada independente de Bug Finder (substituída por autorrevisão do Code Specialist, sem registro de decisão deliberada — lacuna de processo). A rodada independente que se seguiu encontrou 1 bug 🔴 crítico que 1319/1319 testes verdes não detectaram: `App.csproj` não podia referenciar `Presentation.Text.csproj` sem ciclo de projeto, tornando toda a UI da sprint inalcançável a partir do processo real. Corrigido via extração de `AppCore` (composition root puro), registrado como **ADR-010**. **L20 registrada**: o achado importante não é "faltou Bug Finder" (já era a norma) — é que testes de integração via `Tests.csproj` (que referencia todos os módulos livremente) verificam comportamento de código, nunca alcançabilidade de código a partir da topologia real de referências do executável; são eixos de verificação categoricamente diferentes. Toda sprint que entrega/modifica um `OutputType=Exe` precisa de smoke test real do processo (`Program.Main` de fato) como critério de aceite formal, não opcional — obrigação que a Sprint 11 (`Presentation.TwoD`) herda diretamente.

## Estado atual

- 6 arquivos de rules consolidados e ativos (symlink para `.ai-workflow/src/rules/governance/`).
- Limites claros entre CTO (pensa), Builder (constrói), Supervisor (supervisiona).
- Chat discipline: 3 chats independentes, identidade declarada no início.
- Mode control: Pro mode para decisões, Fast mode para implementação.
- AOS governa operating modes, cognitive loop, memory hierarchy, iteration engine.
- ✅ Sprints 2, 5 (Match Engine AI), 6 (Match Engine Integração), 7 (Competition System), 8 (Full Season Loop + Persistence), 9 (Estatísticas Finais + Encerramento) e 10 (Presentation.Text) executadas dentro da governança; 20 lições (L1-L20) consolidadas em `lessons.md` (atualizado 2026-08-20), cobrindo Sprints 1-10 — L16 é a primeira lição explicitamente de **processo** (disciplina documental); L17/L18 (Sprint 8) tratam sequenciamento de consumidor real e política de breaking change de schema pré-lançamento; L19 (Sprint 9) é o corolário de L17 — consumidor real não basta, é preciso confirmar fonte única de verdade em toda a cadeia de DI; L20 (Sprint 10) é estrutural — testes via `Tests.csproj` não substituem smoke test real do processo para qualquer `OutputType=Exe`.
- ✅ ADR-003 (Persistência) recebeu addendum em 2026-08-03: incremento de `schemaVersion` sem migração é aceitável apenas pré-lançamento — política formal registrada em `docs/architecture/decisions.md`.
- ✅ ADR-010 registrada em 2026-08-20: separação de `AppCore` (composition root puro) de `App` (ponto de entrada executável), quebrando o ciclo de projeto que tornava `Presentation.Text` inalcançável em produção — ver `docs/architecture/decisions.md`.

## Referências para aprofundamento

- Para **limites entre agentes** → `docs/governance/rules/agent-boundaries.md`
- Para **princípios de governança permanente** → `docs/governance/rules/agent-governance.md`
- Para **estrutura multi-agente** → `docs/governance/rules/agent-system.md`
- Para **disciplina de chat** → `docs/governance/rules/chat-discipline.md`
- Para **controle Pro/Fast** → `docs/governance/rules/mode-control.md`
- Para **operating system dos agentes** → `docs/governance/rules/operating-system.md`
- Para **lições aprendidas técnicas** → `docs/governance/lessons.md`
