Perfeito. Agora chegamos em outro dos pilares da Match Engine.

Até agora definimos:

* Cap. 0 — Filosofia
* Cap. 1 — Modelo de Dados
* Cap. 2 — Campo
* Cap. 3 — Match Loop
* Cap. 4 — Utility AI
* Cap. 5 — Sistema de Percepção

O próximo passo lógico é justamente **como a decisão escolhida é transformada em sucesso ou fracasso**.

Esse é o **Sistema de Probabilidades**.

Ele será responsável por fazer com que um passe de De Bruyne seja diferente de um passe de um zagueiro ruim, sem existir script algum.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 006

**Título:** Sistema de Probabilidades (Probability Engine)

---

# 6.1 Objetivo

Este documento define como o Fut Simulator resolve todas as ações executadas pelos jogadores.

A Utility AI decide **o que fazer**.

O Probability Engine decide **como aquela ação termina**.

Toda ação do futebol possui incerteza.

Mesmo a melhor decisão pode falhar.

Mesmo uma decisão difícil pode dar certo.

O objetivo é reproduzir essa imprevisibilidade de maneira controlada.

---

# 6.2 Filosofia

O Probability Engine nunca cria acontecimentos.

Ele apenas resolve acontecimentos.

Exemplo.

A IA decide:

> Passe curto.

O Sistema de Probabilidades responde:

> Passe correto.

ou

> Passe interceptado.

---

# 6.3 Fluxo Geral

```text
Utility AI

↓

Escolha da ação

↓

Probability Engine

↓

Calcular Chance de Sucesso

↓

Gerar Resultado

↓

Evento

↓

Atualizar World State
```

---

# 6.4 Estrutura Geral

Toda ação segue exatamente o mesmo modelo.

```text
Chance Base

+

Atributos

+

Contexto

+

Função Tática

+

Visão Tática

+

Estado da Partida

+

Aleatoriedade

=

Chance Final
```

---

# 6.5 Chance Base

Cada ação possui uma dificuldade natural.

Exemplo.

| Ação                 | Chance Base |
| -------------------- | ----------: |
| Passe curto          |         92% |
| Passe médio          |         84% |
| Passe longo          |         71% |
| Bola enfiada         |         58% |
| Cruzamento           |         48% |
| Finalização de longe |         18% |
| Cabeceio             |         27% |

Esses valores serão balanceados posteriormente.

---

# 6.6 Influência dos Atributos

Os atributos modificam diretamente a Chance Base.

Exemplo.

Passe curto.

Utiliza principalmente:

* Short Passing
* Vision
* Composure

Passe longo.

Utiliza:

* Long Passing
* Vision
* Curve

Finalização.

Utiliza:

* Finishing
* Shot Power
* Composure

Drible.

Utiliza:

* Dribbling
* Agility
* Balance
* Ball Control

---

# 6.7 Influência do Adversário

Quase toda ação possui oposição.

Exemplo.

Passe.

↓

Quem tenta interceptar?

---

Drible.

↓

Quem tenta desarmar?

---

Finalização.

↓

Quem tenta bloquear?

Quem é o goleiro?

O resultado depende dos atributos dos dois lados.

---

# 6.8 Duelo

Toda disputa é tratada como um duelo.

```text
Atacante

vs

Defensor
```

Exemplo.

Drible.

Atacante.

* Dribbling
* Agility
* Ball Control

vs

Defensor.

* Standing Tackle
* Defensive Awareness
* Strength

O vencedor da comparação recebe maior probabilidade.

---

# 6.9 Modificadores de Contexto

O contexto altera significativamente a chance de sucesso.

Exemplo.

Passe.

Companheiro parado.

*

10%

---

Companheiro marcado.

*

18%

---

Pressão alta.

*

22%

---

Linha de passe aberta.

*

15%

---

# 6.10 Modificadores da Função Tática

As funções táticas não aumentam atributos.

Elas melhoram a escolha da ação.

Por consequência, aumentam indiretamente a taxa de sucesso.

Exemplo.

Wide Playmaker.

↓

Cruza mais vezes.

↓

Cruza em momentos melhores.

↓

Maior aproveitamento.

---

# 6.11 Modificadores da Visão Tática

A visão coletiva influencia o risco.

Exemplo.

Tiki-Taka.

↓

Passes curtos.

↓

Chance maior.

---

Ligação Direta.

↓

Mais lançamentos.

↓

Maior risco.

---

# 6.12 Fator Psicológico da Partida

O contexto competitivo também altera decisões.

Exemplos.

Últimos minutos.

↓

Jogadores aceitam mais risco.

---

Time vencendo.

↓

Mais segurança.

---

Time perdendo.

↓

Mais ações ousadas.

Esses fatores modificam apenas pequenas porcentagens.

---

# 6.13 Aleatoriedade Controlada

Depois de todos os cálculos:

```text
Chance Final

↓

Random Seed

↓

Resultado
```

A aleatoriedade nunca ignora os atributos.

Ela apenas resolve eventos muito próximos.

---

# 6.14 Seed Determinística

Toda partida recebe uma Seed única.

Isso garante:

* replay idêntico;
* debug;
* testes automatizados;
* sincronização multiplayer.

Com a mesma Seed e os mesmos eventos, o resultado sempre será reproduzível.

---

# 6.15 Exemplos

### Passe

Base:

92%

Jogador:

+4%

Linha livre:

+7%

Pressão:

-10%

Chance Final:

93%

---

### Drible

Base:

58%

Drible excelente:

+18%

Defensor forte:

-12%

Pouco espaço:

-9%

Chance Final:

55%

---

### Finalização

Base:

22%

Finishing alto:

+17%

Ângulo ruim:

-11%

Goleiro excelente:

-15%

Chance Final:

13%

---

# 6.16 Resultado da Ação

Após o sorteio probabilístico:

```text
Passe

↓

Sucesso

↓

Evento PASS_SUCCESS
```

ou

```text
Passe

↓

Erro

↓

Evento INTERCEPTION
```

Toda ação gera exatamente um resultado.

---

# 6.17 Eventos Compostos

Algumas ações geram cadeias de eventos.

Exemplo.

```text
Finalização

↓

Defesa

↓

Rebate

↓

Nova posse

↓

Contra-ataque
```

Cada etapa passa novamente pelo Probability Engine.

---

# 6.18 Neutralidade

O sistema nunca favorece:

* jogador humano;
* IA;
* mandante;
* visitante;
* jogadores famosos.

Tudo depende exclusivamente de:

* atributos;
* contexto;
* probabilidade.

---

# 6.19 Balanceamento

Todos os pesos do Probability Engine devem ser configuráveis.

Exemplo.

```yaml
Passes:

Base:
92

Pressão:
-12

Linha Livre:
+8

Vision:
0.18

ShortPassing:
0.35
```

Nada deve ser codificado de forma fixa.

---

# 6.20 Debug

Durante o desenvolvimento será possível visualizar:

```text
AÇÃO

Passe Longo

Chance Base:
71%

Vision:
+8

Long Passing:
+11

Pressão:
-15

Linha:
+5

Chance Final:
80%

Random:
73

Resultado:

SUCESSO
```

Esse sistema será essencial para balancear a IA.

---

# 6.21 Regras Arquiteturais

* Nenhuma ação possui 100% de sucesso.
* Nenhuma ação possui 0% de sucesso.
* Atributos nunca são ignorados.
* Contexto sempre influencia.
* Toda resolução utiliza a Seed da partida.
* O sistema deve ser completamente reproduzível.

---

# 6.22 Checklist de Implementação

## Probability Engine

* [ ] Criar motor de resolução probabilística.
* [ ] Integrar com a Utility AI.
* [ ] Integrar com o World State.

## Duelos

* [ ] Implementar atacante × defensor.
* [ ] Implementar jogador × goleiro.
* [ ] Implementar disputa aérea.

## Modificadores

* [ ] Aplicar atributos.
* [ ] Aplicar contexto.
* [ ] Aplicar visão tática.
* [ ] Aplicar função tática.

## Aleatoriedade

* [ ] Implementar Seed determinística.
* [ ] Garantir reprodução de partidas.

## Debug

* [ ] Exibir todos os cálculos.
* [ ] Registrar histórico das resoluções.

---

# 6.23 Conclusão

O Probability Engine transforma intenções em resultados. Ele garante que jogadores tecnicamente superiores executem ações com maior eficiência, mas preserva a imprevisibilidade que torna o futebol interessante. A combinação entre Utility AI, Sistema de Percepção e Probability Engine forma o núcleo decisório do Fut Simulator.

---

## 📌 Decisão arquitetural importante

Quero propor uma melhoria que vai deixar a engine muito mais fácil de evoluir.

Em vez de criar uma fórmula diferente para cada ação (passe, chute, drible, cruzamento etc.), podemos definir um **pipeline único de resolução**:

```
1. Receber a ação escolhida
↓
2. Identificar os atributos ofensivos envolvidos
↓
3. Identificar os atributos defensivos envolvidos (se houver)
↓
4. Aplicar modificadores de contexto
↓
5. Aplicar modificadores da função tática
↓
6. Aplicar modificadores da visão tática
↓
7. Calcular Chance Final
↓
8. Executar sorteio usando a Seed
↓
9. Gerar evento
```

Assim, adicionar uma nova ação no futuro (como um "passe de letra", um "carrinho" ou um PlayStyle específico) exigirá apenas configurar quais atributos e modificadores ela utiliza, sem alterar a lógica central do motor de probabilidades. Essa abordagem torna a Match Engine muito mais modular e escalável.

