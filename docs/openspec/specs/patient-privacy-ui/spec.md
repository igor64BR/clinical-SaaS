# patient-privacy-ui Specification

## Purpose

Telas LGPD do titular e da equipe: aceite bloqueante, meus pedidos, exportacao, log de acesso, fila de pedidos, eliminacao e vinculo conta-paciente. Mobile-first, lista em cards.

## Requirements

### Requirement: Aceite bloqueante

A conta paciente com `consentRequired=true` SHALL ser redirecionada para a tela de aceite e nenhuma outra rota do app SHALL abrir ate o aceite da versao vigente.

#### Scenario: Paciente sem aceite

- **WHEN** paciente sem aceite da versao vigente abre qualquer rota em `/app`
- **THEN** ve a tela de aceite sem navegacao e so segue apos aceitar Termos e Politica

### Requirement: Pedidos do titular

O titular SHALL abrir pedidos de exportacao, correcao e eliminacao e acompanhar status, prazo e resposta em cards.

#### Scenario: Pedido aberto do mesmo tipo

- **WHEN** ja existe pedido aberto de exportacao
- **THEN** o botao "Exportar meus dados" fica desabilitado

#### Scenario: Download da exportacao

- **WHEN** pedido de exportacao esta concluido e o arquivo nao expirou
- **THEN** o titular baixa o JSON; expirado, ve aviso para pedir de novo

### Requirement: Log de acessos

O titular SHALL ver quem acessou seus dados (quando, unidade, papel, profissional, tipo) sem conteudo clinico.

#### Scenario: Lista paginada

- **WHEN** o titular abre "Quem acessou meus dados"
- **THEN** ve cards paginados do mais novo para o mais antigo

### Requirement: Fila de pedidos da equipe

Secretario e admin com `privacy-requests.manage` SHALL listar, concluir e recusar pedidos; clinico SHALL receber "sem permissao".

#### Scenario: Prazo vencendo

- **WHEN** pedido aberto tem prazo em ate 3 dias ou vencido
- **THEN** o card destaca o prazo

### Requirement: Eliminacao pelo admin

So admin com `privacy.erase` SHALL anonimizar o titular, apos confirmar digitando o nome do paciente.

#### Scenario: Secretario no pedido de eliminacao

- **WHEN** secretario abre pedido de eliminacao
- **THEN** nao ve o botao "Anonimizar titular"

### Requirement: Vinculo da conta na ficha

Secretario e admin SHALL ver na ficha o estado do acesso ao app (vinculada, aguardando confirmacao, sem conta), convidar, reenviar, cancelar ou desvincular com confirmacao (fluxo do PR #82), e registrar pedido LGPD no balcao.

#### Scenario: Conta vinculada

- **WHEN** a ficha tem conta ativa vinculada
- **THEN** mostra "Conta vinculada" e o botao "Desvincular conta", que pede confirmacao antes de executar

#### Scenario: Pedido no balcao

- **WHEN** secretario registra um pedido de eliminacao no balcao
- **THEN** o pedido entra na fila "Pedidos LGPD" e a ficha confirma o registro
