## PR A - Back (delta)

- [x] 1.1 Migration Audit: colunas `patient_id`, `resource`, `action`, `client_ip`, `user_agent` em `access_denied_events`; GRANT inalterado (SELECT/INSERT)
- [x] 1.2 `UseForwardedHeaders` configurado por ambiente; `AccessDeniedEntry` com IP/UA
- [x] 1.3 403 do grupo `/api/medical-records` (policy e escopo) grava uma linha com paciente, recurso, acao, IP (TDD)
- [x] 1.4 Teste banco: UPDATE/DELETE/TRUNCATE negado em `access_denied_events` e `clinical_access_events`
- [x] 1.5 `authorName` em evolucao/adendo via contrato, em lote
- [x] 1.6 `GET .../evolutions` e `GET .../evolutions/{id}` com auditoria de leitura
- [x] 1.7 Isolamento A x B + matriz de papeis nas rotas novas; 403 auditado por papel
- [x] 1.8 OpenAPI + cliente TS; CI verde; merge

## PR B - Telas

- [x] 2.1 `MedicalRecordsService`, rotas, guard `medical-records.read`, botao em ficha do paciente e detalhe da consulta
- [x] 2.2 Tela prontuario: cabecalho, alertas, resumo anamnese, lista paginada, vazio, 403/404
- [x] 2.3 Detalhe evolucao com adendos
- [x] 2.4 Nova evolucao (consulta opcional, aviso ao sair)
- [x] 2.5 Adendo so do autor (motivo + texto)
- [x] 2.6 Anamnese por template, selo provisoria, historico de versoes, 409
- [x] 2.7 Testes unit (Vitest) + E2E Playwright sem mock (clinico feliz, secretario sem botao e 403 na rota direta)
- [x] 2.8 Prints 360/1280 claro/escuro; Gate 2; arquivar change
