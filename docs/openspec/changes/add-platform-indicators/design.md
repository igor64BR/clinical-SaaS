# Design: add-platform-indicators

## Decisoes

- Endpoint no modulo Platform (ja tem `PlatformDbContext` em `clinical_platform`). Nao reusa `IAppointmentStatistics`/`IRevenueDirectory`: rodam por tenant+unidade sob RLS com `clinical_app`; somar todas as unidades seria N consultas e fugiria da regra "entre tenants so via `clinical_platform`".
- Ocupacao fora do recorte de plataforma: precisa expandir jornada e bloqueios de toda unidade (calculo em C# por fuso). Metrica operacional de unidade; admin ja ve em `/api/indicators`. Registrado como gap.
- Periodo em datas, convertidas com fuso `America/Sao_Paulo` (plataforma sem fuso unico; produto so Brasil no MVP). `to` inclusivo.
- Agendadas = inicio no periodo e status != `Expired` (igual IND). Receita = liquido das `Completed` do periodo.
- k<5 por periodo e por recorte, contando pacientes distintos das consultas agendadas do periodo. Supressao atinge so metricas derivadas de consulta (contagens + receita).
- Funcoes: `platform.appointment_indicators(from_utc, to_utc, tenant)` e `platform.payment_indicators(...)` `SECURITY INVOKER` (role BYPASSRLS le direto); `platform.integration_failures(from_utc, to_utc, tenant)` `SECURITY DEFINER` com policy SELECT so `status = 'dead'` para o owner, mesmo padrao de `notifications.due_tenants`.
- `organizationId` desconhecido -> 404.
