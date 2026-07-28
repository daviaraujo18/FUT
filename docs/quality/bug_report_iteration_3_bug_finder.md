# Bug Report — Iteration 3: Team Setup (Formação + Escalação + TeamIdentity)

> **Branch:** main/develop
> **Data:** 2026-07-28
> **Propósito:** Testes adversariais do código da Sprint 3 — Formação, Escalação, TeamIdentity, MatchSetupRequest, validações de pré-partida e geração automática de IA
> **Tarefas testadas:** 1 a 7 (todas da iteration_3.md)

---

## Resumo

| Métrica | Valor |
|---------|-------|
| Cenários de ataque | 18 |
| Bugs encontrados | 7 |
| 🔴 Críticos | 2 |
| 🟠 Altos | 2 |
| 🟡 Médios | 1 |
| 🟢 Baixos | 1 |
| ⚪ Info | 1 |

---

## 🔴 Bug 1 — `MatchSetupService.AutoPreencherIA` modifica estado mutável do `ClubeParticipante` sem rollback em caso de falha (partial update)

- **Severidade:** 🔴 Crítico
- **RF/RN violado:** RF-15, RN-28
- **Arquivo:** `MatchSetupService.cs:61-82`
- **Passos:**
  1. Mandante é IA, visitante é IA.
  2. `AutoPreencherIA(mandante, true)` executa — gera `Escalacao` para o mandante com sucesso, atribui a `mandante.Escalacao` (linha 73).
  3. `AutoPreencherIA(visitante, true)` executa — `_iaEscalacaoGenerator.GerarEscalacao` FALHA (ex: elenco sem jogadores compatíveis).
  4. O método retorna `Failure`.
  5. **Problema:** O mandante já teve sua `Escalacao` modificada permanentemente, mas a preparação falhou — estado inconsistente (partial update sem transação).
- **Atual:** `ClubeParticipante` do mandante fica com `Escalacao` preenchida mesmo após falha.
- **Esperado:** Se `PrepararPartida` falha, nenhum `ClubeParticipante` deve ter seu estado alterado. Tudo ou nada.
- **Categoria:** Fluxos Alternativos (ordem errada de operações / atomicidade)
- **Teste sugerido:** Teste onde IA mandante tem elenco OK, IA visitante tem elenco incompatível. Verificar que, após `Failure`, `mandante.Escalacao` permanece `null`.

---

## 🔴 Bug 2 — `Formacao` construtor silencia erro de formação inválida silenciosamente

- **Severidade:** 🔴 Crítico
- **RF/RN violado:** RF-02, RN-28
- **Arquivo:** `Formacao.cs:8-14`
- **Passos:**
  1. `new Formacao("4-5-1")` — formação não suportada.
  2. `FormacaoHelper.ObterSlots("4-5-1")` retorna `Result.Failure`.
  3. O construtor usa `.Match(s => s, _ => Array.Empty<SlotPosicional>())` — silencia o erro e retorna `Slots` vazio.
  4. O objeto `Formacao` é criado com `Nome = "4-5-1"` e `Slots` vazio (0 slots), sem indicar falha.
  5. Qualquer validação posterior que itere sobre `Slots` (ex: `EscalacaoValidator`, `IAEscalacaoGenerator`) pode quebrar com index out of range ou comportamento imprevisível.
- **Atual:** `Formacao` com nome inválido é criada silenciosamente com slots vazios.
- **Esperado:** `Formacao` não deveria poder ser criada via `new` com nome inválido. Ou o construtor deve lançar exceção, ou deve ser privado com factory `Result<Formacao>`.
- **Categoria:** Fluxos Alternativos (dados inválidos)
- **Teste sugerido:** Criar `Formacao` com nome inválido ("4-5-1", null, ""), verificar que `Slots` está vazio. Depois tentar validar uma `Escalacao` contra esta formação — esperado `Failure` ou `IndexOutOfRangeException`.

---

## 🟠 Bug 3 — `EscalacaoValidator` não valida se cobradores têm valor `default` (JogadorId vazio)

- **Severidade:** 🟠 Alto
- **RF/RN violado:** RF-04, RN-28
- **Arquivo:** `EscalacaoValidator.cs:74-93`
- **Passos:**
  1. Criar `Escalacao` onde `CobradorPenalti = new JogadorId(default)` (Guid vazio).
  2. A validação no `EscalacaoValidator` só verifica `HasValue && !estaNaEscalacao(...)`, mas não verifica se o valor é `default`.
  3. O cobrador com `default` passa na validação, mas referencia um jogador que não existe.
- **Atual:** Cobrador com `JogadorId` default (Guid.Empty) é aceito pela validação.
- **Esperado:** Se `CobradorPenalti.HasValue` e `CobradorPenalti.Value == default`, deve retornar `Failure`.
- **Categoria:** Edge Cases (campos ausentes / nulos)
- **Teste sugerido:** Criar `Escalacao` com `cobradorPenalti = new JogadorId(default)`, validar — esperado `Failure`.

---

## 🟠 Bug 4 — `Escalacao.Criar` e `EscalacaoValidator` têm lógica duplicada de validação de cobradores

- **Severidade:** 🟠 Alto
- **RF/RN violado:** RN-28
- **Arquivo:** `Escalacao.cs:67-77` e `EscalacaoValidator.cs:74-93`
- **Passos:**
  1. `Escalacao.Criar(...)` valida que cobradores estão na escalação (linhas 67-77).
  2. `EscalacaoValidator.ValidarEscalacao(...)` valida a MESMA regra novamente (linhas 74-93).
  3. Isso é duplicação de regra de negócio em dois lugares. Se uma mudar e a outra não,会出现 inconsistência.
  4. Além disso, `EscalacaoValidator` está validando algo que já foi garantido na construção — viola o princípio "validar uma vez".
- **Atual:** Duas validações idênticas em camadas diferentes.
- **Esperado:** A validação de negócio deve estar em um único lugar. Ou o `EscalacaoValidator` confia na `Escalacao` já válida (e só valida contra o elenco/fomação), ou a `Escalacao.Criar` não valida essas regras.
- **Categoria:** Regressões / Arquitetura
- **Teste sugerido:** Criar `Escalacao` válida, depois validar no `EscalacaoValidator` — deve passar. Criar `Escalacao` inválida (cobrador fora), `Criar` deve falhar antes de chegar no validator.

---

## 🟡 Bug 5 — `MatchSetupService` usa SHA256 para derivar seed em vez de `RandomEngine` conforme ADR-006

- **Severidade:** 🟡 Médio
- **RF/RN violado:** RN-29, RN-30, NFR-04
- **Arquivo:** `MatchSetupService.cs:84-89`
- **Passos:**
  1. `DerivarSeed` usa `SHA256.HashData` + `BitConverter.ToUInt64` para gerar `MatchSeed`.
  2. A RN-29 e RN-30 exigem `RandomEngine` central para todo o determinismo.
  3. ADR-006 define que seeds derivadas usem sub-streams da `RandomEngine`, não hash criptográfico.
  4. SHA256 é não-determinístico entre plataformas (.NET 8 vs futuras) e não segue o padrão do projeto.
- **Atual:** Derivação de seed via SHA256, fora do `RandomEngine`.
- **Esperado:** Usar `IRandomEngine` com sub-stream para `match_{partidaIndex}` conforme ADR-006 (mesmo padrão do Draft).
- **Categoria:** Integrações (inconsistência com ADR)
- **Teste sugerido:** Verificar que a mesma `seasonSeed` + `partidaIndex` produzem o mesmo `MatchSeed` em chamadas repetidas. Depois verificar se o padrão segue ADR-006.

---

## 🟢 Bug 6 — `CompatibilidadePosicional` tabela incompleta: faltam relações bidirecionais simétricas

- **Severidade:** 🟢 Baixo
- **RF/RN violado:** RF-02, RN-28
- **Arquivo:** `CompatibilidadePosicional.cs:12-44`
- **Passos:**
  1. Verificar `SaoCompativeis(Posicao.Meia, Posicao.VolanteDefensivo)` → `true` (linha 25).
  2. Verificar `SaoCompativeis(Posicao.MeiaAtacante, Posicao.VolanteDefensivo)` → `false` (não há entrada reversa).
  3. `VolanteDefensivo` → `MeiaAtacante` existe (linha 24), mas o reverso `MeiaAtacante` → `VolanteDefensivo` não está na tabela.
  4. Relações assimétricas podem causar inconsistência na validação dependendo de qual lado é chamado.
- **Atual:** Tabela tem relações unidirecionais onde deveriam ser bidirecionais simétricas.
- **Esperado:** Todas as relações de compatibilidade devem ser simétricas (se A é compatível com B, B deve ser compatível com A).
- **Categoria:** Edge Cases (tabela incompleta)
- **Teste sugerido:** Teste automatizado que percorre todos os pares e verifica que `SaoCompativeis(a, b) == SaoCompativeis(b, a)`.

---

## ⚪ Bug 7 — `FormacaoValidator.ValidarElencoCompativel` não usa `CompatibilidadePosicional`

- **Severidade:** ⚪ Info
- **RF/RN violado:** RF-02, RN-28
- **Arquivo:** `FormacaoValidator.cs:46-60`
- **Passos:**
  1. `ValidarElencoCompativel` verifica compatibilidade de posição apenas por `jogador.PosicaoPrincipal == slotPos.Posicao || jogador.PosicoesSecundarias.Contains(slotPos.Posicao)` (linhas 51-52).
  2. Não chama `CompatibilidadePosicional.SaoCompativeis(...)`.
  3. O `EscalacaoValidator` e o `IAEscalacaoGenerator` usam `CompatibilidadePosicional`, criando critérios de validação diferentes para a mesma regra de negócio.
  4. Um jogador com posição compatível pela tabela (ex: ZG jogando como LD) seria rejeitado pelo `ValidarElencoCompativel` mas aceito pelo `EscalacaoValidator`.
- **Atual:** Critérios de compatibilidade inconsistentes entre `FormacaoValidator` e `EscalacaoValidator`.
- **Esperado:** `FormacaoValidator.ValidarElencoCompativel` deve usar a mesma lógica de compatibilidade (`SaoCompativeis` + posição principal/secundária).
- **Categoria:** Regressões (consistência entre validadores)
- **Teste sugerido:** Criar elenco onde jogador ZG está no slot LD (compatível por `CompatibilidadePosicional`). `ValidarElencoCompativel` retorna `Failure`, mas `EscalacaoValidator` retorna `Success` — inconsistência.

---

## Checklist de Conformidade Estrutural

### Integridade Transacional
- ❌ **Bug 1**: `MatchSetupService.AutoPreencherIA` não tem rollback — partial update em caso de falha.
- ✅ Operações de criação de `Escalacao`, `TeamIdentity` são atômicas (factory returns Result).

### Guard Loops e Acesso
- ✅ Guards de acesso não se aplicam (Sprint 3 não tem controllers).
- ✅ Rotas de sistema não se aplicam.

### Tratamento de Exceções em Services
- ✅ O projeto usa `Result<T>` pattern — sem exceções silenciadas.
- ❌ **Bug 2**: `Formacao` construtor silencia erro de `FormacaoHelper.ObterSlots`.

### Formulários Aninhados e Parâmetros
- ✅ Não se aplica (sem controllers web nesta sprint).

---

## Estatísticas por Categoria de Ataque

| Categoria | Bugs |
|-----------|------|
| Fluxos Alternativos | Bug 1, Bug 2 |
| Edge Cases | Bug 3, Bug 6 |
| Integrações | Bug 5 |
| Regressões | Bug 4, Bug 7 |

---

## Recomendações

1. **Imediatas (Críticas):**
   - Bug 1: Tornar `AutoPreencherIA` transactional — salvar estado original e restaurar em caso de falha, ou gerar tudo em memória antes de atribuir.
   - Bug 2: Substituir construtor público de `Formacao` por factory `Result<Formacao>` e tornar construtor privado.

2. **Alta prioridade:**
   - Bug 3: Adicionar validação de `default` para cobradores no `EscalacaoValidator`.
   - Bug 4: Remover duplicação — `EscalacaoValidator` deve confiar na validade da `Escalacao` (validada em `Criar`) e focar apenas em validações contra `Formacao` + `Elenco`.

3. **Média/Baixa:**
   - Bug 5: Substituir SHA256 por `IRandomEngine` sub-stream conforme ADR-006.
   - Bug 6: Tornar tabela de compatibilidade simétrica.
   - Bug 7: Unificar lógica de compatibilidade entre validadores.
