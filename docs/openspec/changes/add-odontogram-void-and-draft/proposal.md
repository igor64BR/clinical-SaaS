## Why

Back ja anula lancamento (`POST .../odontogram/entries/{id}/void`, motivo obrigatorio ate 300). Front nao tem acao de anular: erro de lancamento fica sem correcao (RF-ODO, RN append-only).
Marcacoes pendentes do lote vivem so em memoria. Reload, queda de bateria ou troca de aparelho perde tudo.

## What Changes

- Front: acao "Anular" no historico do dente, so no lancamento do proprio autor, com confirm-dialog destrutivo e motivo obrigatorio (5 a 300 caracteres).
- Front: anulado aparece riscado com rotulo "Anulado", motivo, autor e data no historico. Some do estado atual.
- Back: motivo minimo 5 caracteres (hoje so exige nao vazio). Resto do void inalterado.
- Back: rascunho do lote no servidor (`dentistry.odontogram_drafts`), um por tenant+paciente+autor, RLS ENABLE+FORCE, TTL 7 dias, concorrencia por versao (If-Match).
- Front: autosave do lote no rascunho; ao reabrir o paciente oferece restaurar ou descartar.
- Nada de dado clinico em localStorage/IndexedDB.

## Capabilities

### New Capabilities

Nenhuma.

### Modified Capabilities

- `dentistry`: motivo minimo na anulacao; rascunho de lote no servidor.
- `dentistry-ui`: acao anular; exibicao do anulado; persistencia e restauracao do lote.

## Impact

- Back: modulo Dentistry (endpoint void, nova tabela + migration EF com RLS/GRANT por helper, 3 endpoints de rascunho, testes A x B).
- Front: `pages/dentistry` (tooth-sheet, odontogram.page, pending-changes.guard), cliente API, i18n pt-BR.
- LGPD: rascunho e dado clinico; so papel clinico, auditado igual ao odontograma.
