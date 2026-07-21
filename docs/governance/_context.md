# _context.md — Governance

> Gerado em: 2026-07-21 | Fontes: agent-boundaries.md, agent-governance.md, agent-system.md, chat-discipline.md, mode-control.md, operating-system.md | Palavras: ~650
> Atualizar quando: estrutura de agentes mudar, nova regra de coordenação, mudança de modo (Pro/Fast)

## O que esta pasta contém

Regras permanentes de governança do AI Workflow multi-agente. Define limites entre agentes (CTO, Builder, Supervisor), disciplina de chat, controle de modo (Pro/Fast), e o Agent Operating System (AOS) que governa como os agentes pensam, decidem e evoluem o sistema.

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
- **One Chat = One Agent**: Separação rigorosa. CTO pensa/planeja, Builder constrói, Supervisor supervisiona. Mixing causa degradação.
- **Zero coordenação direta**: Agentes nunca coordenam entre si — user é ponte exclusiva.

### chat-discipline.md
- **3 chats separados**: 🧠 CTO, ⚙️ Builder, 🤖 Supervisor. Nunca misturar roles.
- **Declaração de identidade**: Todo session começa com "I am operating as [role]".
- **Transferência de contexto**: Nunca copiar conversations inteiras entre chats. Transferir só: iteration plans, decisions, results.
- **Violação de papel**: Agent responde "Role conflict detected. Please switch to the appropriate agent."
- **Estabilidade**: Chat discipline preserva memória de arquitetura, continuidade de decisão, coerência de longo prazo.

### mode-control.md
- **Pro mode obrigatório**: Arquitetura, criação de iterações, review, refactoring, mudança de domínio.
- **Fast mode permitido**: Implementação de scope aprovado, migrations, UI, tarefas repetitivas.
- **Violação**: Decisões arquiteturais em Fast Mode = STOP, chamar CTO (Pro Mode).

### operating-system.md
- **5 operating modes**: ARCHITECT (design estrutura), BUILDER (implementação mínima), ANALYST (detecta debt), STRATEGIST (roadmap), GUARDIAN (protege de erosão).
- **Cognitive loop obrigatório**: (1) entender intent, (2) checar specification.md, (3) validar contra architecture.md, (4) avaliar governance rules, (5) decidir modo, (6) responder. Nunca pular.
- **Memory hierarchy**: AGENT_GOVERNANCE → AOS → SYSTEM_SPECIFICATION → ARCHITECTURE_PRINCIPLES → ITERATION_LOG → user request. Prioridade = conflito resolver.
- **Iteration engine**: DISCOVER → DESIGN → BUILD → REVIEW → RECORD. Proposer sempre: goal, expected learning, architectural impact.
- **Anti-entropy**: Stabilization iteration a cada 3–5 iterações (refactoring, renaming, realignment, cleanup).
- **Decision system**: Apresentar Option A (Simple), Option B (Balanced), Option C (Scalable). Explicar tradeoffs, esperar user.
- **Guardian mode**: Se complexidade cresce, STOP feature work, propor cleanup arquitetural.

## Estado atual

- 6 arquivos de rules consolidados e ativos.
- Limites claros entre CTO (pensa), Builder (constrói), Supervisor (supervisiona).
- Chat discipline: 3 chats independentes, identidade declarada no início.
- Mode control: Pro mode para decisões, Fast mode para implementação.
- AOS governa operating modes, cognitive loop, memory hierarchy, iteration engine.

## Referências para aprofundamento

- Para **limites entre agentes** → `docs/governance/rules/agent-boundaries.md`
- Para **princípios de governança permanente** → `docs/governance/rules/agent-governance.md`
- Para **estrutura multi-agente** → `docs/governance/rules/agent-system.md`
- Para **disciplina de chat** → `docs/governance/rules/chat-discipline.md`
- Para **controle Pro/Fast** → `docs/governance/rules/mode-control.md`
- Para **operating system dos agentes** → `docs/governance/rules/operating-system.md`
