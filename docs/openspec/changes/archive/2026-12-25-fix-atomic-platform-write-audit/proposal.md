# fix-atomic-platform-write-audit

## Por que

Follow-up da revisao da PR #73. Em criar/suspender/reativar org, a mudanca era gravada antes da auditoria (middleware). Se a auditoria falhasse, o chamador recebia 500 mas a mudanca ficava aplicada, sem trilha. Tambem faltava garantia explicita de EF sensitive-data logging desligado e um limite para o buffer do middleware.

## O que muda

- `IPlatformAccessRecorder.RecordAsync(DbTransaction, ...)`: grava a linha de auditoria na transacao da escrita (SQL cru, mesmo padrao do outbox).
- `PlatformAuditItems.RecordWriteAsync`: endpoint de escrita grava auditoria antes do commit e marca o request; middleware nao duplica a linha de sucesso.
- Criar, suspender e reativar org passam a rodar em transacao com a auditoria. Falha de auditoria = rollback + 500.
- 500 de auditoria em metodo nao seguro (fora do caminho transacional) diz que a operacao pode ter sido aplicada.
- Middleware: resposta acima de 1 MiB sob `/api/platform` vira 500 fail-closed (rota de plataforma nao pode fazer streaming/exportacao).
- `EnableSensitiveDataLogging(false)` explicito na configuracao unica dos DbContexts, com teste.

## Impacto

- Back: Audit (contrato + recorder + middleware), Organizations (endpoints), SharedKernel. Sem migration (INSERT ja concedido ao `clinical_app`).
- Front: nenhum. Contrato HTTP inalterado.
