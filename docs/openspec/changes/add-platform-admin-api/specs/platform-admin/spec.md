## ADDED Requirements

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
