# fix-harden-lgpd-rights

## Por que

Revisao pos-merge da PR #78 (`add-lgpd-rights-api`) achou furos medios e baixos:

1. Payload de `data_exports` vencido so e limpo quando alguem tenta baixar. Export nunca baixado fica cifrado no banco para sempre.
2. `GET /api/me/access-log` nao gera auditoria (nem quando o responsavel consulta o log do menor).
3. `ErasureService` nao e atomico: steps (`AppointmentErasureStep`) salvam em contexto proprio. Falha no meio deixa consulta cancelada com cadastro intacto.
4. Residuos depois da anonimizacao: `DataSubjectRequest.Details` (texto livre do titular), `BirthDate`, e vinculo onde o anonimizado e o **responsavel** (`GuardianPatientId`) — menor fica ligado a responsavel anonimizado.
5. Download sem `Cache-Control: no-store`; sem limite de exports por titular; `resolve`/`reject` sem controle de concorrencia (dois admins resolvem o mesmo pedido).
6. Spec cita "convenios" no export e na eliminacao, mas nao existe entidade de convenio no sistema.

## O que muda

- `ExportPurgeService` (BackgroundService, intervalo configuravel, padrao 1 h): zera `payload` de exports com `expires_at < now` em todos os tenants (role de manutencao com `BYPASSRLS` restrito a `UPDATE (payload)` em `data_exports`, ou varredura por tenant — decidir no design). Grava auditoria `export_purged` agregada.
- `GET /me/access-log` grava `access_log_viewed` (ator, patientId, se via responsavel). Fail-closed: falha na auditoria = 500 sem dado.
- Eliminacao em transacao unica: `IPatientErasureStep` passa a receber a transacao/conexao compartilhada (`DbTransaction` via `UseTransaction`); commit so no fim; auditoria dentro da mesma transacao.
- Regra de residuos (**decisao de negocio, Gate 1**):
  - `DataSubjectRequest.Details` do pedido de eliminacao e dos demais pedidos do titular: zerado (substituido por `"[removido na anonimizacao]"`). `Response`/`LegalBasis` ficam.
  - `BirthDate`: reduzido ao ano (`AAAA-01-01`). Mantem estatistica etaria e calculo de menoridade historico, sem identificar.
  - Vinculo em que o anonimizado e responsavel: removido. Menor que ficar sem nenhum responsavel recebe flag `needs_guardian` e aparece como pendencia na ficha (sem bloquear atendimento).
- Download com `Cache-Control: no-store` e `Pragma: no-cache`.
- Exports: deduplicacao — novo pedido de exportacao com outro `open`/`in_progress` ou export valido do mesmo titular responde 409 com o existente. Limite de 1 export gerado por titular a cada 24 h.
- `resolve`/`reject`: `xmin` como token de concorrencia em `DataSubjectRequest`; conflito = 409.
- Spec: remove "convenios" do export e da eliminacao ate existir modulo de convenio (adicionar quando E-convenio entrar).

## Impacto

- Back: modulo Patients (Privacy), Scheduling (step de erasure), Audit. Migration: coluna `needs_guardian` em `patients`, grants da purga.
- Contrato: novo 409 em abrir exportacao; header no download. Front: so cliente gerado e mensagem pt-BR do 409 (i18n).
- Testes: integracao A x B na purga, auditoria do access-log (titular e responsavel), rollback da eliminacao com step falhando, residuos, 409 de concorrencia e de duplicidade.
