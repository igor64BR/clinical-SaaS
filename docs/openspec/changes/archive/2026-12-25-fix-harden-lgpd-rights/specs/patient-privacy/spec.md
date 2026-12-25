## MODIFIED Requirements

### Requirement: Exportacao gerada pelo sistema

Exportacao SHALL ser JSON com cadastro, consultas, pagamentos e prontuario integral, montada sem leitura humana nao clinica, cifrada e com validade de 7 dias; payload vencido SHALL ser apagado por rotina periodica. Download SHALL ser so do titular (ou responsavel), com `Cache-Control: no-store`; equipe MUST NOT baixar. Mais de um pedido ativo ou de uma exportacao em 24 h MUST dar 409. Pedido e download auditados.

#### Scenario: Export vencido apagado sem download

- **GIVEN** exportacao com `expires_at` no passado e nunca baixada
- **WHEN** a rotina de purga roda
- **THEN** payload fica vazio e nenhuma outra org e afetada

#### Scenario: Pedido duplicado

- **GIVEN** pedido de exportacao aberto do titular
- **WHEN** titular abre outro
- **THEN** 409

#### Scenario: Secretario tenta baixar

- **GIVEN** exportacao pronta do paciente P
- **WHEN** secretario pede o arquivo
- **THEN** 403 e nenhum dado

#### Scenario: Titular baixa exportacao

- **GIVEN** exportacao pronta
- **WHEN** titular baixa
- **THEN** recebe JSON com prontuario integral e download auditado

#### Scenario: Titular baixa exportacao em PDF

- **GIVEN** exportacao pronta
- **WHEN** titular baixa com `format=pdf`
- **THEN** recebe `application/pdf` em pt-BR com o mesmo conteudo do JSON, incluindo prontuario, e download auditado

#### Scenario: Formato invalido

- **WHEN** titular pede `format` diferente de `json` ou `pdf`
- **THEN** 400 e nada e baixado

#### Scenario: PDF isolado

- **GIVEN** exportacao do titular P na org A
- **WHEN** outro titular da org A ou titular da org B pede o PDF
- **THEN** 404

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true` (sem ele, 400). Numa unica transacao o sistema SHALL anonimizar cadastro, remover vinculos de responsavel, desvincular conta, apagar texto livre dos pedidos, cancelar consultas futuras e preservar prontuario, pagamentos e trilhas; menor sem responsavel fica `needs_guardian`. Falha MUST desfazer tudo. Resposta cita base legal (RN-20). Resolucao concorrente MUST dar 409.

#### Scenario: Falha no meio desfaz tudo

- **GIVEN** passo de cancelamento de consultas falha
- **WHEN** admin confirma eliminacao
- **THEN** cadastro, consultas e pedido ficam como antes

#### Scenario: Menor perde responsavel anonimizado

- **GIVEN** menor M com unico responsavel R
- **WHEN** R e anonimizado
- **THEN** vinculo M-R some e M fica `needs_guardian`

#### Scenario: Anonimizacao preserva prontuario

- **GIVEN** paciente com prontuario e consulta futura
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** cadastro anonimizado, consulta futura cancelada, prontuario intacto

## ADDED Requirements

### Requirement: Consulta ao registro de acessos auditada

`GET /me/access-log` SHALL gravar `access_log_viewed` com ator e paciente, indicando quando o ator e responsavel. Falha na gravacao MUST responder 500 sem dado.

#### Scenario: Responsavel ve log do menor

- **GIVEN** responsavel R do menor M
- **WHEN** R consulta o log de M
- **THEN** trilha `access_log_viewed` com ator R, paciente M, via responsavel
