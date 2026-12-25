# platform-admin Specification

## Purpose

API do super admin: organizacoes, suspensao, acesso de suporte, auditoria e visao geral da plataforma, sem dado clinico.

## Requirements

### Requirement: Organizacoes pelo super admin

Super admin SHALL criar organizacao com razao social, CNPJ valido unico, slug unico e e-mail do primeiro admin, que recebe convite de uso unico (72 h). Super admin SHALL listar e detalhar organizacoes. Usuario sem `platform.organizations.manage` MUST receber 403 auditado.

#### Scenario: Criar organizacao

- **GIVEN** super admin autenticado
- **WHEN** cria org com CNPJ e slug livres
- **THEN** org nasce `active` e convite do admin entra no outbox

#### Scenario: CNPJ duplicado

- **GIVEN** org existente com CNPJ X
- **WHEN** super admin cria outra com CNPJ X
- **THEN** 409 e nada e criado

### Requirement: Suspensao de organizacao

Super admin SHALL suspender e reativar org com motivo. Org suspensa MUST bloquear login, refresh e toda requisicao autenticada dos seus usuarios, exceto super admin. Dados SHALL ser preservados.

#### Scenario: Usuario de org suspensa

- **GIVEN** org suspensa
- **WHEN** admin dela faz login ou usa token ativo
- **THEN** acesso negado

### Requirement: Bypass auditado

Toda chamada a `/api/platform/*` SHALL gravar evento de plataforma (ator, acao, org alvo, motivo, rota, trace, instante, resultado). Acesso de suporte a dado cadastral de org SHALL exigir motivo e MUST NOT incluir paciente nem dado clinico. Leitura cross-tenant SHALL usar role `clinical_platform` somente leitura sobre visoes sem dado clinico.

#### Scenario: Suporte sem motivo

- **WHEN** super admin pede suporte de org sem `reason`
- **THEN** 400 e nenhum dado devolvido

#### Scenario: Role de plataforma nao le clinico

- **WHEN** conexao `clinical_platform` consulta schema `medical_records`
- **THEN** permissao negada pelo banco

### Requirement: Visao geral da plataforma

Super admin SHALL ver contagens: orgs ativas e suspensas, usuarios ativos, consultas e pagamentos do mes. MUST NOT expor dado pessoal de paciente.

#### Scenario: Overview

- **WHEN** super admin abre overview
- **THEN** recebe so contagens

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

### Requirement: Auditoria atomica nas escritas de plataforma

Escritas do super admin em organizacoes (criar, suspender, reativar) SHALL gravar a linha de auditoria na mesma transacao da mudanca. Se a auditoria falhar, a mudanca MUST NOT ser aplicada e o chamador recebe 500.

#### Scenario: Auditoria falha ao suspender

- **WHEN** super admin suspende org e a gravacao da auditoria falha
- **THEN** 500 e a org segue `active`

#### Scenario: Escrita com sucesso

- **WHEN** super admin suspende org com sucesso
- **THEN** 204 e exatamente uma linha `success` com o motivo em `audit.platform_access_events`

### Requirement: Resposta de plataforma pequena e logs sem dado sensivel

Respostas sob `/api/platform` SHALL caber no buffer de auditoria (1 MiB); acima disso MUST falhar fechado com 500. EF MUST NOT registrar valores de parametro em log em nenhum ambiente. 500 de auditoria em metodo nao seguro SHALL avisar que a operacao pode ter sido aplicada.

#### Scenario: Sensitive data logging

- **WHEN** a API sobe em qualquer ambiente
- **THEN** `IsSensitiveDataLoggingEnabled` e falso nos DbContexts
