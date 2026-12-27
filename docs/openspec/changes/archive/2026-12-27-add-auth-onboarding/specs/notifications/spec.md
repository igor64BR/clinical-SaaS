## ADDED Requirements

### Requirement: E-mails de recuperacao e convite

Recuperacao de senha SHALL enviar e-mail em segundo plano, sem tenant, com link `{AppBaseUrl}/redefinir-senha?token=...`. Convite de equipe SHALL ir pela outbox do tenant com link `{AppBaseUrl}/aceitar-convite?token=...`. E-mails MUST NOT trazer dado clinico, e e-mail e token MUST NOT ir para log.

#### Scenario: Convite enfileirado

- **WHEN** admin cria convite
- **THEN** mensagem `team.invitation` fica pendente na outbox do tenant com o token no payload

#### Scenario: Recuperacao enviada

- **GIVEN** conta existente
- **WHEN** forgot
- **THEN** e-mail com o link de redefinicao chega ao endereco da conta
