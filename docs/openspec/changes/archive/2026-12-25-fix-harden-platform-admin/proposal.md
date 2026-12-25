# fix-harden-platform-admin

## Por que

Revisao da PR #72 (`add-platform-admin-api`) achou 5 furos de seguranca/LGPD no caminho do super admin:

1. Role `clinical_platform` tem `GRANT SELECT` de tabela inteira em `identity.users`. Le hash de senha, security stamp, concurrency stamp.
2. Role segue com `SELECT` em tabelas que nenhuma visao `platform.*_v` usa (catalogo, horarios, cobrancas, estornos, bloqueios) e em colunas de `appointments`/`payments` alem do necessario.
3. Motivo do suporte vai na query string (`GET .../support?reason=`). Query string cai em log de acesso, proxy, historico.
4. `PlatformAccessMiddleware` grava auditoria depois que a resposta ja saiu. Se a gravacao falhar, o dado ja foi entregue sem trilha (viola fail-closed LGPD).
5. 401 de org suspensa em `/api/platform/*` sai antes do middleware de auditoria. Nao deixa rastro.

## O que muda

- Migration `HardenPlatformRoleGrants` (modulo Platform): revoga `SELECT` de tabela em `identity.users` e concede so `SELECT (id, full_name, email)`; revoga tabelas fora das visoes; `appointments` e `payments` ficam so com a coluna de data usada.
- Suporte vira `POST /api/platform/organizations/{id}/support` com corpo `{ "reason": "..." }`. `GET` com query some. Cliente gerado do front regenerado (nao ha tela que chame).
- `PlatformAccessMiddleware` segura o corpo da resposta em buffer, grava auditoria e so entao libera. Falha na gravacao responde 500 sem dado (fail-closed).
- `UsePlatformAccessAudit` passa a rodar antes de `UseSuspendedOrganizationGuard`: 401 de org suspensa tambem e auditado.
- Testes de integracao: grants, isolamento A x B, fail-closed, 401 auditado, motivo fora de URL e log.

## Impacto

- Back: Platform, Audit, Api (ordem de middleware). Contrato quebra: `GET support` -> `POST support`.
- Front: so cliente gerado (`front-end/src/app/api/generated`). Sem chamador.
- Migration so de GRANT/REVOKE. Sem mudanca de tabela.
