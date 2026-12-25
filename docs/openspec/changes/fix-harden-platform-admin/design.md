# Design

## Grants (itens 1 e 2)

- Visoes usam: `organizations.tenants`, `organizations.units`, `identity.unit_memberships`, `identity.users(id, full_name, email)`, `scheduling.appointments(starts_at)`, `payments.payments(recorded_at)`, `audit.platform_access_events`, `audit.access_denied_events`. So isso fica.
- `identity.users`: `REVOKE ALL` e `GRANT SELECT (id, full_name, email)`. Visoes sao `security_invoker`, entao o privilegio de coluna basta. Nunca `SELECT *` na tabela.
- `appointments` e `payments`: `count(*)` + filtro por data. Coluna de data basta; some `patient_id` etc.
- Revogados: `catalog.services`, `catalog.service_clinicians`, `scheduling.working_hours`, `scheduling.schedule_blocks`, `payments.charges`, `payments.refunds`, `USAGE` do schema `catalog`.
- Tudo por migration EF (D-87), com `Down` que devolve os grants anteriores.
- Teste le `information_schema` como superuser e compara com lista exata permitida: tabela nova com grant esquecido quebra o teste.

## Motivo no corpo (item 3)

- `POST /api/platform/organizations/{id}/support` com `SupportRequest(string? Reason)`. Mesmo molde de suspend/reactivate.
- Rota de auditoria usa o padrao da rota (`RawText`), nunca a query. `GET` antigo some (404/405) e nunca grava motivo.
- Log: ASP.NET loga path + query. Corpo nao entra em log. Teste captura provider de log do host e exige que o motivo nao apareca.

## Auditoria fail-closed (item 4)

- Middleware troca o `IHttpResponseBodyFeature` por buffer em memoria nas rotas `/api/platform/*` autenticadas. Roda `next`, grava auditoria, e so entao copia o buffer para a resposta real.
- Falha ao gravar: descarta buffer, limpa headers, responde 500 `ProblemDetails` generico. Nenhum dado sai. Loga erro sem motivo.
- Excecao em `next`: tenta gravar 500 e relanca (resposta ja e 5xx).
- Alternativa descartada: gravar antes de executar. Nao sabe status final.
- Risco residual: POST de escrita (suspender, criar org) commita antes da auditoria; falha de auditoria devolve 500 apos a mudanca. Fica documentado; follow-up: auditoria na mesma transacao.

## 401 de org suspensa (item 5)

- Ordem em `Program.cs`: `UsePlatformAccessAudit` antes de `UseSuspendedOrganizationGuard`. Auditoria so precisa de autenticacao. 401 sai com `result = denied`.
