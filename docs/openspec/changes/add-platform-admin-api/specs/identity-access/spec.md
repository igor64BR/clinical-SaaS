## ADDED Requirements

### Requirement: Permissoes de plataforma

Catalogo SHALL ganhar `platform.organizations.read`, `platform.organizations.manage`, `platform.audit.read` e `platform.support-access`, concedidas so pela flag global de super admin, lida do banco por requisicao. Papel de unidade MUST NOT conceder `platform.*`. Super admin MUST NOT receber permissao clinica.

#### Scenario: Admin de org tenta plataforma

- **GIVEN** admin de unidade
- **WHEN** chama `/api/platform/organizations`
- **THEN** 403 e negativa auditada
