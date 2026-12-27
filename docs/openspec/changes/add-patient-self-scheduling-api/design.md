# Design

- Tabela `scheduling.unit_policies`: `tenant_id`, `unit_id` (PK), `self_booking_mode` text, `min_notice_hours` int check 0-168, `updated_at`, `updated_by`. Sem linha = padrao. RLS via `EnableTenantRls`, GRANT para `clinical_app`.
- `GET/PUT /api/scheduling/units/{unitId}/policy`. GET: `scheduling.read` ou `units.manage`. PUT: `units.manage`. Unidade so a ativa do token (padrao do modulo).
- Paciente: `GET /api/scheduling/me/availability`, `GET /api/scheduling/me/appointments`, `POST /api/scheduling/me/appointments`, `POST /api/scheduling/me/appointments/{id}/cancel`, `POST /api/scheduling/me/appointments/{id}/reschedule`. Todas `scheduling.self`.
- Patient lookup: `IPatientDirectory.FindByUserAsync(tenantId, userId)` (contrato novo). Consulta de outro paciente = 404.
- Autoagendar: mesma validacao e mesmo lock por clinico da equipe; status inicial vem da politica. `CreatedBy` = usuario paciente. Notifica equipe pelo fluxo existente.
- Antecedencia: `now <= startsAt - minNotice` para cancelar e remarcar (horario atual da consulta). Remarcar tambem exige novo horario no futuro e livre.
- Resposta ao paciente: sem dado de outro paciente, sem dado clinico.
