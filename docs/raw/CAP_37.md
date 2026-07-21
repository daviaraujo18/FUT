Perfeito. A essa altura, praticamente toda a arquitetura do jogo está pronta. Agora vamos documentar um sistema indispensável para qualquer jogo: **persistência de dados**.

Como o Fut Simulator não terá economia, mercado ou modo carreira complexo, o Save System será muito mais limpo e focado em guardar o progresso das competições e configurações do jogador.

---

# FUT SIMULATOR

# Game Design Specification (GDS)

**Versão:** 1.0 (Pré-Alpha)

**Documento:** Capítulo 037

**Título:** Save & Persistence System (Sistema de Salvamento)

---

# 37.1 Objetivo

Este documento define como o Fut Simulator salva e restaura informações.

O Save System é responsável por armazenar:

* temporadas;
* competições;
* elencos;
* estatísticas;
* histórico das partidas;
* configurações do usuário.

O sistema garante que uma competição possa ser interrompida e retomada exatamente do ponto em que foi salva.

---

# 37.2 Filosofia

O Save System não salva apenas arquivos.

Ele salva o estado completo do jogo.

Sempre que um save for carregado, o usuário deve continuar exatamente de onde parou.

---

# 37.3 Estrutura Geral

```text
Save File

│

├── Game Settings

├── Competitions

├── Teams

├── Players

├── Statistics

├── Match History

└── Draft Progress
```

---

# 37.4 Tipos de Save

O sistema suporta três tipos.

## Save Manual

Criado pelo usuário.

---

## Auto Save

Criado automaticamente após eventos importantes.

Exemplos.

* fim de partida;
* fim de rodada;
* fim de competição;
* conclusão de Draft.

---

## Save Temporário

Utilizado apenas para retomada rápida após fechamento inesperado do jogo.

---

# 37.5 Conteúdo Salvo

Cada save contém.

### Configurações

* idioma;
* velocidade padrão da simulação;
* modo de visualização preferido.

---

### Competições

* tabela;
* classificação;
* rodadas;
* confrontos.

---

### Equipes

* escalação;
* formação;
* visão tática;
* funções táticas.

---

### Jogadores

* atributos;
* estatísticas acumuladas;
* cartões pendentes (quando aplicável).

---

### Histórico

* partidas disputadas;
* resultados;
* artilharia;
* eventos registrados.

---

### Draft

Quando houver um Draft em andamento.

O sistema salva.

* jogadores escolhidos;
* jogadores restantes;
* formação selecionada;
* fase atual do Draft.

---

# 37.6 Momento do Salvamento

O jogo nunca salva durante um tick da Match Engine.

O salvamento ocorre apenas em estados seguros.

Exemplos.

```text
Fim da partida

↓

Fim da rodada

↓

Fim do Draft

↓

Menu principal
```

Isso evita inconsistências.

---

# 37.7 Carregamento

Ao carregar um save.

O sistema restaura.

```text
Competição

↓

Equipes

↓

Jogadores

↓

Estatísticas

↓

Configurações

↓

Interface
```

A Match Engine somente é inicializada quando o carregamento termina.

---

# 37.8 Integridade

Cada arquivo possui.

* versão do save;
* data;
* identificador único;
* verificação de integridade.

Caso o arquivo seja incompatível.

O jogo informa o usuário antes do carregamento.

---

# 37.9 Compatibilidade

Cada save possui uma versão.

Exemplo.

```text
Save Version

1.0.0
```

Caso versões futuras alterem estruturas internas.

O sistema poderá executar rotinas de migração.

---

# 37.10 Organização dos Arquivos

Estrutura sugerida.

```text
Saves/

AutoSave/

Manual/

Temp/
```

Cada save recebe:

* nome;
* data;
* competição;
* tempo total de jogo.

---

# 37.11 Integração

O Save System comunica-se com:

* Competition System;
* Draft System;
* Team Setup System;
* Statistics System;
* Settings System.

A Match Engine nunca salva diretamente.

---

# 37.12 Regras Arquiteturais

* Apenas estados consistentes podem ser salvos.
* Todo save possui identificador único.
* Todo save possui versão.
* Nenhum sistema grava arquivos diretamente.
* O Save System centraliza toda persistência.

---

# 37.13 Eventos

```text
SAVE_CREATED

AUTO_SAVE_CREATED

SAVE_LOADED

SAVE_DELETED

AUTO_SAVE_COMPLETED

LOAD_COMPLETED
```

---

# 37.14 Checklist de Implementação

## Estrutura

* [ ] Criar classe `SaveSystem`.
* [ ] Criar serializador.
* [ ] Criar desserializador.

## Salvamento

* [ ] Save manual.
* [ ] Auto Save.
* [ ] Save temporário.

## Carregamento

* [ ] Restaurar competições.
* [ ] Restaurar estatísticas.
* [ ] Restaurar Draft.
* [ ] Restaurar configurações.

## Debug

* [ ] Mostrar tempo de salvamento.
* [ ] Mostrar versão.
* [ ] Validar integridade.

---

# 37.15 Exemplo Completo

Situação.

O usuário termina a semifinal do Draft.

Fluxo.

```text
MATCH_FINISHED

↓

Competition System

↓

Atualizar chave

↓

Statistics System

↓

Atualizar estatísticas

↓

Save System

↓

Criar Auto Save

↓

Retornar ao menu
```

Mais tarde.

```text
Carregar Save

↓

Restaurar competição

↓

Restaurar equipes

↓

Restaurar estatísticas

↓

Abrir tela da final
```

O usuário continua exatamente do ponto em que havia encerrado a sessão.

---

# 37.16 Conclusão

O Save & Persistence System garante que todo o progresso do Fut Simulator seja preservado de forma consistente e segura. Ao centralizar a persistência em um único sistema, a arquitetura permanece desacoplada, facilita futuras alterações no formato dos arquivos e assegura que temporadas, Drafts e competições possam ser retomados sem perda de informações.

---

# 📌 Decisão arquitetural importante

Como o Fut Simulator é um jogo de **simulação determinística**, eu adotaria um formato de salvamento baseado em **estado**, e não em eventos.

Ou seja, o save armazenará o estado atual das competições, equipes e estatísticas, em vez de toda a sequência de eventos que levou até aquele ponto.

```text
Save

├── Competição atual
├── Tabela
├── Elencos
├── Estatísticas acumuladas
├── Configurações
└── Progresso do Draft
```

Essa abordagem reduz significativamente o tamanho dos arquivos, acelera o carregamento e simplifica a implementação, sem perder nenhuma funcionalidade importante para o escopo do Fut Simulator. Como o objetivo é retomar competições e não reproduzir partidas completas a partir do save, essa solução é mais simples, eficiente e adequada ao projeto.

