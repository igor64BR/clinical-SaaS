## ADDED Requirements

### Requirement: Role de plataforma com privilegio minimo

Role `clinical_platform` SHALL ler so o que as visoes `platform.*_v` usam. Em `identity.users` SHALL ter `SELECT` apenas de `id`, `full_name`, `email`; MUST NOT ler hash de senha, security stamp, concurrency stamp nem outro segredo. MUST NOT ter grant em tabela fora das visoes.

#### Scenario: Coluna secreta

- **WHEN** conexao `clinical_platform` seleciona `password_hash` ou `security_stamp` de `identity.users`
- **THEN** permissao negada pelo banco

#### Scenario: Tabela fora das visoes

- **WHEN** conexao `clinical_platform` consulta `catalog.services` ou `payments.charges`
- **THEN** permissao negada pelo banco

#### Scenario: Visoes seguem lendo

- **WHEN** conexao `clinical_platform` consulta `platform.support_team_v` e `platform.overview_v`
- **THEN** retorna dados de todas as orgs

### Requirement: Motivo do suporte no corpo

Acesso de suporte SHALL ser `POST /api/platform/organizations/{id}/support` com `reason` no corpo. Motivo MUST NOT trafegar em URL nem query string e MUST NOT aparecer em log de aplicacao.

#### Scenario: Suporte com corpo

- **WHEN** super admin posta `{ "reason": "Chamado 4521: erro ao entrar" }`
- **THEN** 200 com equipe e unidades so da org alvo e motivo gravado na auditoria

#### Scenario: Motivo na query

- **WHEN** cliente chama `GET .../support?reason=...`
- **THEN** rota nao existe e nenhum motivo e gravado

#### Scenario: Log

- **WHEN** suporte e acessado com motivo
- **THEN** nenhuma linha de log contem o motivo

### Requirement: Auditoria de plataforma fail-closed

Falha ao gravar evento de plataforma em `/api/platform/*` SHALL falhar a requisicao com 5xx. Resposta MUST NOT carregar dado. 401 de org suspensa em `/api/platform/*` SHALL ser auditado.

#### Scenario: Auditoria indisponivel

- **GIVEN** gravacao do evento falha
- **WHEN** super admin chama `GET /api/platform/organizations`
- **THEN** 500 sem lista de organizacoes

#### Scenario: Org suspensa

- **GIVEN** token de usuario de org suspensa
- **WHEN** chama `/api/platform/overview`
- **THEN** 401 e evento `denied` com status 401 gravado
