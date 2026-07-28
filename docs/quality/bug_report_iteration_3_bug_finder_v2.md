# Bug Report V2 — Iteration 3: Regression Testing (Bug Fixes 1–5)

> **Branch:** main/develop
> **Data:** 2026-07-28
> **Propósito:** Testes adversariais de regressão — verificar se as correções dos Bugs 1 a 5 não introduziram novas falhas e se os cenários de borda estão cobertos
> **Tarefas testadas:** 1 a 7 (todas da iteration_3.md) — foco nos arquivos alterados pelas correções
> **Arquivos alterados revisados:** `Formacao.cs`, `Escalacao.cs`, `EscalacaoValidator.cs`, `MatchSetupService.cs`, `IMatchSetupService.cs`, `MatchSetupRequest.cs`

---

## Resumo

| Métrica | Valor |
|---------|-------|
| Cenários de ataque | 16 |
| Bugs encontrados (novos) | 2 |
| 🔴 Críticos | 0 |
| 🟠 Altos | 1 |
| 🟡 Médios | 1 |
| 🟢 Baixos | 0 |
| ⚪ Info (não corrigidos do v1) | 2 |
| Regressões confirmadas | 0 (nenhuma quebra nas correções) |

---

## Bugs por Severidade

---

## 🟠 Bug 8 — `MatchSetupService.PrepararPartida` não valida `seasonEngine` nulo (regressão do Bug 5)

- **Severidade:** 🟠 Alto
- **RF/RN violado:** NFR-04 (Robustez), RN-29 (Determinismo)
- **Arquivo:** `MatchSetupService.cs:58`
- **Passos:**
  1. Chamar `PrepararPartida(mandante, visitante, 1, null)` — `seasonEngine` é `null`.
  2. `AutoPreencherIA` executa com sucesso para ambos os clubes (se ambos forem IA).
  3. `PreMatchValidator` é chamado e passa (se ambos os clubes tiverem configuração).
  4. Ao chegar na linha 58: `seasonEngine.Derive($"match_{partidaIndex}")` → **NullReferenceException**.
  5. A `finally` executa o rollback corretamente (estado é restaurado), mas a exceção não tratada propaga para o caller.
- **Atual:** `NullReferenceException` é lançada em vez de um `Result.Failure` com mensagem descritiva. O contrato `Result<T>` do projeto é violado.
- **Esperado:** Se `seasonEngine` é `null`, o método deve retornar `Result<MatchSetupRequest>.Failure` com código `"SEASON_ENGINE_NULO"` antes de qualquer operação.
- **Categoria:** Fluxos Alternativos / Regressão
- **Causa raiz:** A correção do Bug 5 mudou o parâmetro de `ulong seasonSeed` (value type, nunca nulo) para `IRandomEngine seasonEngine` (reference type, pode ser nulo), mas não adicionou guarda de null.
- **Teste sugerido:**
  ```csharp
  [Fact]
  public void PrepararPartida_SeasonEngineNulo_RetornaFailure()
  {
      var mandante = CriarParticipanteConfigurado("cA", "Mandante", "4-4-2");
      var visitante = CriarParticipanteConfigurado("cB", "Visitante", "4-3-3");
      var service = CriarService();
      var result = service.PrepararPartida(mandante, visitante, 1, null!);
      Assert.True(result.IsFailure);
      Assert.Equal("SEASON_ENGINE_NULO", result.Error.Code);
  }
  ```
- **Correção sugerida:** Adicionar guarda no início de `PrepararPartida`:
  ```csharp
  if (seasonEngine is null)
      return Error.From("SEASON_ENGINE_NULO", "O motor de aleatoriedade da temporada não pode ser nulo.");
  ```

---

## 🟡 Bug 9 — `default(Escalacao)` causa NullReferenceException no `EscalacaoValidator`

- **Severidade:** 🟡 Médio
- **RF/RN violado:** RF-04 (Escalação inicial), RN-28 (Escalação válida conforme formação)
- **Arquivo:** `EscalacaoValidator.cs:25,47`
- **Passos:**
  1. Chamar `validator.ValidarEscalacao(default(Escalacao), formacao, elenco)`.
  2. O validador verifica `slots.Count != 20` (linha 19) — passa (slots vêm da `formacao`, não da `Escalacao`).
  3. Loop de titulares (linha 23): `escalacao.Titulares[i]` → `NullReferenceException`, pois `Titulares` é `null` em `default(Escalacao)`.
  4. Se passasse pelo loop de titulares (ex: `Titulares` miracolosamente não-nulo), o loop de reservas (linha 45) teria o mesmo problema.
- **Atual:** `NullReferenceException` em vez de `Result.Failure` com erro descritivo (ex: `"ESCALACAO_INVALIDA"`).
- **Esperado:** O validador deve verificar se `escalacao.Titulares` e `escalacao.Reservas` são não-nulos e têm o tamanho esperado ANTES de iterar, retornando `Failure` se não forem.
- **Categoria:** Edge Cases (limites de campos)
- **Causa raiz:** `Escalacao` é uma `readonly record struct` com construtor privado, mas `default(Escalacao)` ainda existe e cria uma instância com arrays nulos. O validador assume que a `Escalacao` recebida é válida (criada via `Criar()`), o que é verdade em produção, mas não é defensivo.
- **Teste sugerido:**
  ```csharp
  [Fact]
  public void ValidarEscalacao_DefaultEscalacao_RetornaFailure()
  {
      var elenco = CriarElenco442();
      var formacao = Formacao.Criar("4-4-2").Value;
      var validator = new EscalacaoValidator();
      var result = validator.ValidarEscalacao(default, formacao, elenco);
      Assert.True(result.IsFailure);
      Assert.Equal("ESCALACAO_INVALIDA", result.Error.Code);
  }
  ```
- **Correção sugerida:** Adicionar no início de `ValidarEscalacao`:
  ```csharp
  if (escalacao.Titulares is null || escalacao.Titulares.Length != 11)
      return Error.From("ESCALACAO_INVALIDA", "A escalação deve ter exatamente 11 titulares.");
  if (escalacao.Reservas is null || escalacao.Reservas.Length != 9)
      return Error.From("ESCALACAO_INVALIDA", "A escalação deve ter exatamente 9 reservas.");
  ```

---

## ⚪ Bug 6 — `CompatibilidadePosicional` tabela assimétrica (não corrigido)

- **Severidade:** 🟢 Baixo (original) / ⚪ Info (nesta iteração)
- **RF/RN violado:** RF-02, RN-28
- **Arquivo:** `CompatibilidadePosicional.cs:12-44`
- **Status:** ⬜ Fora de escopo (não corrigido)
- **Observação:** Relações de compatibilidade não são simétricas. Ex: `MeiaAtacante → VolanteDefensivo` retorna `false`, mas `VolanteDefensivo → MeiaAtacante` retorna `true` (linha 24). Mesmo comportamento para `MeiaAtacante → Meia` que retorna `true` (linha 27), mas `Meia → MeiaAtacante` retorna `true` (linha 26) — este par é simétrico, mas outros não. A assimetria
  `VolanteDefensivo → MeiaAtacante` (true) vs `MeiaAtacante → VolanteDefensivo` (false) permanece.
- **Categoria:** Edge Cases (tabela incompleta)
- **Teste sugerido (do v1):** Teste automatizado que percorre todos os pares e verifica que `SaoCompativeis(a, b) == SaoCompativeis(b, a)`.

---

## ⚪ Bug 7 — `FormacaoValidator.ValidarElencoCompativel` não usa `CompatibilidadePosicional` (não corrigido)

- **Severidade:** ⚪ Info (original) / ⚪ Info (nesta iteração)
- **RF/RN violado:** RF-02, RN-28
- **Arquivo:** `FormacaoValidator.cs:46-60`
- **Status:** ⬜ Fora de escopo (não corrigido)
- **Observação:** `FormacaoValidator.ValidarElencoCompativel` verifica compatibilidade apenas por `PosicaoPrincipal == slotPos.Posicao || PosicoesSecundarias.Contains(slotPos.Posicao)`, sem chamar `CompatibilidadePosicional.SaoCompativeis`. Já o `EscalacaoValidator` e o `IAEscalacaoGenerator` usam `CompatibilidadePosicional`, criando critérios de validação inconsistentes.
- **Categoria:** Regressões (consistência entre validadores)
- **Teste sugerido (do v1):** Criar elenco onde jogador ZG está no slot LD (compatível por `CompatibilidadePosicional`). `ValidarElencoCompativel` retorna `Failure`, mas `EscalacaoValidator` retorna `Success` — inconsistência.

---

## Cenários Testados (sem bugs)

### Regressões das Correções (Bug 1–5)

| Cenário | Resultado | Verificação |
|---------|-----------|-------------|
| **Bug 1 — Rollback**: IA mandante sucede, IA visitante falha → estado do mandante restaurado | ✅ Correto | `finally` restaura `mandante.Escalacao` e `mandante.TeamIdentity` para valores originais (null) |
| **Bug 1 — Rollback**: ambos IA sucedem, mas PreMatchValidator falha → estado de ambos restaurado | ✅ Correto | `finally` executa rollback total |
| **Bug 1 — Rollback**: exceção inesperada no seed derivation → finally executa rollback | ✅ Correto | `finally` sempre executa, mesmo com exceção |
| **Bug 1 — Rollback**: sucesso completo → finally não restaura nada | ✅ Correto | `success=true` → `finally` é no-op |
| **Bug 2 — Factory**: `Formacao.Criar("4-4-2")` → Success com 20 slots | ✅ Correto | Factory retorna `Result<Formacao>.Success` |
| **Bug 2 — Factory**: `Formacao.Criar("invalida")` → Failure | ✅ Correto | `FormacaoHelper.ObterSlots` retorna `Failure` |
| **Bug 2 — Factory**: `new Formacao()` → válido() com slots vazios, validado por validadores | ✅ Correto | `FormacaoValidator.ValidarFormacao` detecta nome vazio; `EscalacaoValidator` detecta `slots.Count != 20` |
| **Bug 3 — Default cobrador**: cobrador com `default(JogadorId)` no validator | ✅ Corrigido | `HasValue && Value == default` retorna Failure |
| **Bug 3 — Default cobrador**: cobrador null (HasValue=false) passa | ✅ Correto | Cobradores nulos são aceitos (usam capitão) |
| **Bug 4 — Duplicação removida**: validator NÃO valida cobrador-in-squad | ✅ Correto | Validador só checa default, não in-squad. `Escalacao.Criar` mantém verificação in-squad |
| **Bug 5 — Derive**: mesma seed + mesmo partidaIndex → mesmo MatchSeed | ✅ Correto | Teste `PrepararPartida_Determinismo_MesmaSeedProduzMesmoResultado` passa |
| **Bug 5 — Derive**: mesma seed + partidaIndex diferente → MatchSeed diferente | ✅ Correto | Teste `PrepararPartida_Determinismo_PartidaDiferenteSeedDiferente` passa |

### Edge Cases

| Cenário | Resultado | Verificação |
|---------|-----------|-------------|
| `Formacao.Criar(null)` | ✅ Correto | string null → switch fallthrough → `FORMACAO_NAO_RECONHECIDA` |
| `Formacao.Criar("")` | ✅ Correto | string vazia → switch fallthrough → `FORMACAO_NAO_RECONHECIDA` |
| `Escalacao.Criar` com todos cobradores nulos | ✅ Correto | Cobradores nulos são permitidos (fallback para capitão) |
| `Escalacao.Criar` com cobrador default (`new JogadorId()`) | ✅ Correto | `cobradorPenalti.Value == default` → `COBRADOR_PENALTI_DEFAULT` |
| `Escalacao.Criar` com cobrador válido na squad | ✅ Correto | Passa na validação |
| `TeamIdentity` clamping (< 0 ou > 100) | ✅ Correto | `Math.Clamp(value, 0, 100)` no construtor privado |
| `ClubeParticipante.Formacao` como `new Formacao()` | ✅ Correto | Validadores detectam e rejeitam |
| `PrepararPartida` com `mandanteEhIA=false` e mandante sem escalação | ✅ Correto | `PreMatchValidator` retorna `Failure` |
| `PrepararPartida` com `mandanteEhIA=true` e mandante sem escalação | ✅ Correto | `IAEscalacaoGenerator` gera automaticamente |

### Estrutural (Conformity Checklist)

| Item | Resultado |
|------|-----------|
| Operações multi-etapa com transação/rollback | ✅ `try/finally` com save/restore em `PrepararPartida` |
| Saídas antecipadas garantem rollback | ✅ `finally` executa mesmo em early `return` |
| Tratamento de exceções explícito | ⚠️ `finally` sem `catch` — exceções propagam (NFR-04) |
| Imutabilidade de `Escalacao` respeitada | ✅ `readonly record struct` com construtor privado |
| Imutabilidade de `MatchSetupRequest` respeitada | ✅ `readonly record struct` |

---

## Veredito Final

### Correções (Bugs 1–5): ✅ **Aprovadas com ressalvas**

Todas as cinco correções do Code Specialist estão funcionais e não introduzem regressões nos fluxos principais testados. Os testes de determinismo, rollback, validação de cobradores e factory de formação passam nos cenários de borda verificados.

### Novos bugs encontrados: 2

| Bug | Severidade | Tipo | Arquivo |
|-----|-----------|------|---------|
| **Bug 8** — seasonEngine nulo não validado | 🟠 Alto | Regressão (Bug 5) | `MatchSetupService.cs:58` |
| **Bug 9** — `default(Escalacao)` causa NRE | 🟡 Médio | Edge Case | `EscalacaoValidator.cs:25,47` |

### Não corrigidos (do v1): 2

| Bug | Severidade | Arquivo |
|-----|-----------|---------|
| **Bug 6** — Compatibilidade assimétrica | 🟢 Baixo | `CompatibilidadePosicional.cs` |
| **Bug 7** — Validadores inconsistentes | ⚪ Info | `FormacaoValidator.cs` |

### Recomendação de prioridade

1. **🔴 Imediata (antes do merge):** Corrigir Bug 8 — adicionar guarda de null para `seasonEngine` (5 minutos, risco zero)
2. **🟠 Alta:** Corrigir Bug 9 — adicionar validação defensiva de arrays nulos em `EscalacaoValidator` (10 minutos)
3. **🟢 Média:** Incluir Bugs 6 e 7 no backlog técnico da Sprint 4

### Risco de produção

O Bug 8 tem probabilidade baixa de ocorrer em produção (nullable reference types alertariam o desenvolvedor), mas o impacto é uma exceção não tratada (crash/HTTP 500) em vez de um `Result.Failure` elegante. O Bug 9 tem probabilidade muito baixa (`default(Escalacao)` só ocorre em código deliberadamente incorreto), mas a correção é trivial e defensiva.

**Total de bugs ativos pós-correções:** 4 (1 🟠, 1 🟡, 1 🟢, 1 ⚪)
