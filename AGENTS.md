# AGENTS.md — AI Workflow para Fut Simulator

> Este arquivo é lido automaticamente pelo **OpenCode** (como regra global do projeto)
> e pelo **Antigravity** (como contexto de missão). Mantenha-o na raiz do repositório.
>
> Fonte de verdade do projeto: `docs/`
> Antes de qualquer sessão, siga a hierarquia de leitura da seção 2.

---

## 1. Identidade do Projeto

> ⚙️ **Esta seção é preenchida pelo agente Brainstorm** ao final da Etapa 1 (Visão).
> Não edite manualmente — os dados vêm da sessão de descoberta.

- **Sistema:** Fut Simulator — simulador de futebol single-player offline centrado em temporada completa (Brasileirão + Copa do Brasil + Libertadores). O usuário atua como treinador: monta o elenco via Draft global, define TeamIdentity e escalação, acompanha a temporada. Todos os resultados emergem exclusivamente da Match Engine, sem scripts.
- **Organização:** (a definir pelo dev)
- **Stack principal:** **a decidir** na sessão do agente `cto`. Documentação de produto é intencionalmente agnóstica de tecnologia. Restrições vinculantes em `docs/inception/specification.md` (RN + NFR).
- **Repositório de governança:** `docs/governance/` (rules ainda não preenchidas — pendência do dev, conforme `CLAUDE.md`).
- **Sprint atual:** ver `docs/progress/_context.md` (Brainstorm concluído 2026-07-21; próximo passo: Summarizer + sessão de arquitetura com `cto`).

### Documentação oficial produzida no Brainstorm

- Visão: `docs/inception/vision.md`
- Requisitos (RF/RN/NFR): `docs/inception/specification.md` — 29 RF, 30 RN invioláveis, 11 NFR.
- Modelo de domínio: `docs/analysis/full_domain_model.md`
- Arquitetura (esqueletos, aguardando `cto`): `docs/architecture/{architecture,decisions,systems,integration}.md`
- Glossário: `docs/glossary.md`
- Material bruto original (GDS): `docs/raw/CAP_00.pdf` a `CAP_41.md` — referência histórica, fora do fluxo oficial.

---

## 2. Configurações do projeto

- **Diretório de Documentação:** docs/
- **Estratégia de Documentação:** Atualizar (se existir, atualizar; senão existir, criar)
- **Diretórios do AI Workflow:**
  - Agentes (Workflows): `.ai-workflow/src/agents/`
  - Comandos (Skills): `.ai-workflow/src/commands/`
  - Regras: `.ai-workflow/src/rules/`
  - Templates: `.ai-workflow/src/templates/`

---

## 3. Hierarquia de Leitura de Documentos

> ⚡ **Regra de ouro:** Leia sempre o `_context.md` da pasta primeiro.
> Só abra os arquivos originais se o `_context.md` indicar que o detalhe é necessário.

### Ordem de leitura ao iniciar qualquer sessão

```
1. [OBRIGATÓRIO]   docs/governance/_context.md
2. [OBRIGATÓRIO]   docs/progress/_context.md
3. [SE NECESSÁRIO] docs/inception/_context.md
4. [SE NECESSÁRIO] docs/analysis/_context.md
5. [SE NECESSÁRIO] docs/knowledge/_context.md
```

### Quando ir nos arquivos originais

- O `_context.md` indica "para detalhe de X, consulte `arquivo.md`"
- A tarefa exige conhecimento técnico específico
- Você identificou ambiguidade que o resumo não resolve

### Quando os `_context.md` ainda não existem

Leia o mínimo dos originais:
1. `docs/progress/implementation_plan.md`
2. `docs/progress/iteration_N.md`
3. `docs/inception/specification.md`
4. `docs/inception/architecture.md`
5. `docs/inception/ui_ux.md`

Depois chame o **Summarizer** antes de continuar.

---

## 4. Pipeline de Agentes — AI Workflow

O projeto usa **8 agentes especializados** com papéis rígidos.

```
[Orchestrator]
      │
      ├──► [Brainstorm]         → produz: PRD + docs inception/ e analysis/
      │
      ├──► [Summarizer]         → atualiza _context.md das pastas modificadas
      │                           (chamado UMA VEZ após Brainstorm e no ciclo Guardian)
      │
      ├──► [Project Planner]    → lê PRD + _context.md
      │         └── produz: implementation_plan.md (todas as sprints, épicos, Gantt)
      │
      ├──► [Sprint Planner]     → lê implementation_plan.md + _context.md
      │         └── produz: iteration_N.md (detalhe de UMA sprint específica)
      │
      ├──► [Code Specialist]    → lê iteration_N.md
      │         └── produz: código + testes
      │
      ├──► [Code Reviewer]      → revisa código
      │         └── produz: relatório de revisão
      │
      └──► [Bug Finder]         → testa o código
                └── produz: relatório de bugs
```

> O **humano é o orquestrador real**. Os agentes não se comunicam diretamente.

### Quando chamar o Summarizer

- ✅ Após o Brainstorm finalizar
- ✅ No ciclo Guardian (a cada 3-5 sprints)
- ✅ Após mudança estrutural nos docs
- ❌ NÃO após Project Planner ou Sprint Planner

---

## 5. Descrição dos Agentes

### 🧭 Orchestrator
- **Papel:** Avaliar estado atual e decidir qual agente chamar a seguir.
- **Proibido:** escrever código, implementar, fazer review.
- **Leitura:** `docs/progress/_context.md` + `docs/governance/_context.md`
- **Modelo:** mais forte disponível

### 🧠 Brainstorm
- **Papel:** Facilitador de descoberta. Conduz sessão de perguntas com o dev,
  preenche docs de inception/ e analysis/. Gera PRD para features.
- **Proibido:** planejar sprints, escrever código.
- **Leitura:** `docs/inception/_context.md` + `docs/analysis/_context.md` (se existirem)
- **Modelo:** forte, temperatura alta

### 🗜️ Summarizer
- **Papel:** Gera `_context.md` compacto por pasta (máx 800 palavras).
  Não toma decisões — apenas comprime e organiza.
- **Proibido:** modificar docs originais.
- **Modelo:** rápido e barato

### 🗺️ Project Planner
- **Papel:** Lê o PRD e monta `implementation_plan.md` com TODAS as sprints,
  épicos, dependências e Gantt. Visão macro do projeto inteiro.
- **Proibido:** detalhar tarefas individuais, escrever código.
- **Leitura:** PRD + `docs/inception/_context.md` + `docs/progress/_context.md`
- **Modelo:** forte, temperatura baixa

### 📋 Sprint Planner
- **Papel:** Pega UMA sprint do `implementation_plan.md` e detalha em tarefas
  atômicas com user stories, critérios de aceite e distribuição por dev.
- **Proibido:** escrever código, alterar escopo do projeto.
- **Leitura:** `docs/progress/implementation_plan.md` (sprint específica) + `docs/progress/_context.md`
- **Modelo:** forte, temperatura baixa

### 👷 Code Specialist
- **Papel:** Implementa tarefas da sprint com testes. Nunca redesenha arquitetura.
- **Proibido:** redesenhar arquitetura, mudar escopo da sprint.
- **Leitura:** `docs/progress/iteration_N.md` (tarefa específica) + `docs/progress/_context.md`
- **Modelo:** forte para código

### 🔍 Code Reviewer
- **Papel:** Revisa código. Checklist de qualidade, arquitetura, segurança.
  Apenas aponta — nunca corrige diretamente.
- **Leitura:** `docs/governance/_context.md` + diff/PR
- **Modelo:** igual ou mais barato que Code Specialist

### 🐛 Bug Finder
- **Papel:** Testa adversarialmente o código. Simula edge cases e cenários de erro.
  Apenas reporta — nunca corrige.
- **Leitura:** `docs/inception/_context.md` + código implementado
- **Modelo:** contexto amplo

---

## 6. Estrutura dos `_context.md`

```markdown
# _context.md — [pasta]
> Gerado em: [data] | Fontes: [arquivos] | Palavras: ~N
> Atualizar quando: [trigger]

## O que esta pasta contém
[2-3 frases]

## Pontos-chave para agentes
### [arquivo.md]
- [bullet essencial — máx 3 por arquivo]

## Estado atual
- [máx 5 bullets]

## Referências para aprofundamento
- Para [tópico] → `[caminho/arquivo.md]`
```

---

## 7. Regras Universais

1. **Um chat = um agente.** Nunca misture papéis.
2. **_context.md primeiro.** Nunca carregue docs originais sem verificar se existe resumo.
3. **Arquitetura antes de código.** Decisão arquitetural → pare e escale.
4. **Documentação é a fonte de verdade.**
5. **Pergunte antes de assumir.** Ambiguidade → peça esclarecimento.
6. **Incremental sempre.** Pequenas partes verificáveis.
7. **Sem feature creep.** Apenas o que está na tarefa.
8. **Commits semânticos.** `feature:`, `fix:`, `refactor:`, `test:`, `docs:`
9. **Contexto explícito.** Declare agente, tarefa e insumos ao iniciar.
10. **Respeite a Estratégia de Documentação.** Consulte a seção 2 para aplicar a regra (Atualizar (se existir, atualizar; senão existir, criar)).

---

## 8. Modos Operacionais

| Modo | Quando usar | Comportamento |
|------|-------------|---------------|
| **PRO** | Planejamento, features complexas, review | Raciocínio profundo |
| **FAST** | Tasks simples, fixes pontuais | Execução direta |
| **GUARDIAN** | A cada 3-5 sprints | Revisão arquitetural, anti-entropia |

> ⚠️ Em modo FAST com decisão arquitetural → PARE e mude para PRO.

---

## 9. Protocolo de Boot

```
1. Declare: "Sou o [AGENTE]. Sessão: [objetivo]. Insumos: [lista]."
2. Verifique _context.md nas pastas relevantes.
   - Existe → leia o _context.md.
   - Não existe → leia mínimo dos originais. Indique: "Summarizer não rodou ainda."
3. Confirme: "Posso prosseguir com [tarefa]?"
4. Execute.
5. Entregue: "Concluído. Próximo passo: [agente] com insumos [lista]."
```

---

## 10. Uso no OpenCode

```bash
/ai-workflow   "Descrição da feature ou projeto"
/brainstorm    "O que construir"
/summarize
/project-plan  "Nome do projeto"
/sprint-plan   "Sprint N"
/implement     "Tarefa N.X"
/review        "Diff ou arquivos"
/bug-finder    "Funcionalidade ou código"
```

---

## 11. Uso no Antigravity

```
Você é o [AGENTE] do projeto [NOME].
Leia o AGENTS.md na raiz e siga o protocolo de boot (seção 9).

Insumos:
1. docs/[pasta]/_context.md
2. [original apenas se _context.md indicar]

Tarefa: [descrição]
```

---

## 12. Referências Rápidas

| Pasta | _context.md cobre | Originais quando |
|-------|-------------------|-----------------|
| `governance/` | Regras, modos, protocolos | Decisão arquitetural |
| `progress/` | Sprint atual, status | Detalhe de tarefa específica |
| `inception/` | Visão, requisitos, arquitetura | Implementar RF/RN específico |
| `analysis/` | Domínios, entidades, fluxos | Modelar nova entidade |
| `knowledge/` | Base técnica e APIs | Implementar integração |
