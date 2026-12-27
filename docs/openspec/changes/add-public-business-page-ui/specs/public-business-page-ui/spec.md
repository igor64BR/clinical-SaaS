## ADDED Requirements

### Requirement: Tela publica por slug

Front SHALL expor rota anonima `/c/:slug` com nome, unidades ativas (endereco, telefone, WhatsApp) e servicos ativos (nome, duracao), sem preco.

#### Scenario: Slug valido

- **WHEN** visitante sem sessao abre `/c/{slug}` de organizacao ativa
- **THEN** ve nome, unidades com contato e servicos com duracao

#### Scenario: Slug desconhecido

- **WHEN** API responde 404
- **THEN** tela mostra clinica nao encontrada, sem erro tecnico

### Requirement: Agendar a partir da tela publica

Botao Agendar SHALL levar a Nova consulta; sem sessao, passa pelo login com `returnUrl` e volta para Nova consulta.

#### Scenario: Visitante sem sessao toca Agendar

- **WHEN** visitante sem sessao toca Agendar
- **THEN** vai para login com `returnUrl=/app/agendar` e, apos entrar, chega em Nova consulta

### Requirement: Link publico e QR para o admin

Admin com `units.manage` SHALL ver link publico da organizacao, copiar e baixar QR em PNG e SVG gerado no front.

#### Scenario: Admin baixa QR

- **WHEN** admin abre pagina publica nas unidades e toca baixar PNG ou SVG
- **THEN** arquivo do QR do link `/c/{slug}` e baixado

#### Scenario: Sem permissao

- **WHEN** usuario sem `units.manage` abre a rota do admin
- **THEN** acesso negado pelo guard
