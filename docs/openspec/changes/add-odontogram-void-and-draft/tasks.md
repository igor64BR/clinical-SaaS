## 1. Back: void

- [ ] 1.1 Motivo minimo 5 apos trim no void (TDD: 4 chars -> 400, 5 -> 201)

## 2. Back: rascunho

- [x] 2.1 Entidade + migration EF `odontogram_drafts` com RLS ENABLE+FORCE e GRANT por helper
- [x] 2.2 GET/PUT/DELETE draft com If-Match, 412, TTL 7 dias, validacao de itens
- [x] 2.3 POST entries apaga rascunho do autor na mesma transacao
- [x] 2.4 Limpeza de expirados: GET expirado apaga + cada PUT varre os expirados do tenant (sem job cross-tenant: role de plataforma so le)
- [x] 2.5 Testes: tenant A x B, outro autor nao ve, secretaria 403 auditado, expirado 404, 412

## 3. Front: void

- [ ] 3.1 Cliente API `voidEntry`
- [ ] 3.2 Acao Anular no historico (so autor, nao anulado, fora do ver em) + confirm-dialog com motivo
- [ ] 3.3 Anulado riscado + badge + motivo/autor/data no historico; lista acessivel anuncia "anulado"
- [ ] 3.4 Tratamento 400/403/404/409/rede; i18n pt-BR

## 4. Front: rascunho

- [x] 4.1 Cliente API draft
- [x] 4.2 Autosave com debounce 1 s e If-Match; 412 recarrega e avisa
- [x] 4.3 Banner restaurar/descartar; conflito "ja registrado"
- [x] 4.4 Guard de saida so com pendencia nao sincronizada; indicador "Nao salvo"

## 5. Evidencia

- [ ] 5.1 Unit/integration verdes; E2E Playwright: anular, reload restaura lote (rascunho: feito; anular fica com o card do void)
- [ ] 5.2 Prints 360/1280 claro/escuro: dialog de anular, historico com anulado, banner de restauracao (rascunho: feito em `evidence/`, banner e "Nao salvo"; prints do void ficam com o card do void)
