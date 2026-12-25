## MODIFIED Requirements

### Requirement: Forma e profundidade contidas

Raio SHALL ser 4 px em controle, 6 px em popover, 8 px em cartao de item de lista e no topo de folha e modal. Pilula SHALL existir so em badge, contador e avatar. Sombra SHALL existir so em camada flutuante e em cartao de item de lista. Tabela densa no desktop SHALL usar separador 1 px, sem inset. Gradiente decorativo, sombra colorida e cartao aninhado MUST NOT existir.

#### Scenario: Cartao na lista

- **GIVEN** viewport 1280 px
- **WHEN** lista de unidades renderiza como tabela
- **THEN** linhas tem separador 1 px, sem inset, sem sombra

## ADDED Requirements

### Requirement: Item de lista em cartao

Todo item de lista SHALL ser cartao igual ao item de Pacientes: superficie `surface-raised`, raio `--app-radius-lg`, sombra `--app-shadow-floating`, 12 px entre cartoes. Lista MUST NOT usar linha com divisoria nem inset.

#### Scenario: Lista no celular

- **GIVEN** viewport 360 px
- **WHEN** lista de organizacoes, auditoria ou notificacoes renderiza
- **THEN** cada item e um cartao separado, sem divisoria entre itens
