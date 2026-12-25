## ADDED Requirements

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
