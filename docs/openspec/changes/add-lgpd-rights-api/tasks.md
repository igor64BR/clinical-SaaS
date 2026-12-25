## 1. Permissoes e persistencia

- [ ] 1.1 Teste RED: `privacy-requests.manage` (secretario, admin), `privacy.erase` (admin), `privacy.self` so conta vinculada; clinico/super admin sem novidade (`PolicyCoverageTests`)
- [ ] 1.2 Migration Patients: `consents`, `data_subject_requests`, `data_exports` com RLS ENABLE+FORCE e GRANTs

## 2. Vinculo e consentimento

- [ ] 2.1 Teste RED: vincular conta com e-mail igual (auditado); e-mail diferente 409; A x B
- [ ] 2.2 `GET /api/me/privacy`, `GET/POST /api/me/privacy/consents` (versao vigente em config, append-only)

## 3. Pedidos e exportacao

- [ ] 3.1 Teste RED: titular e balcao abrem pedido, prazo +15 dias, responsavel legal age pelo menor; equipe lista/resolve; A x B
- [ ] 3.2 Exportacao JSON via contratos dos modulos, cifrada, expira 7 dias; download so titular; equipe 403 no conteudo; auditoria

## 4. Eliminacao e log de acesso

- [ ] 4.1 Teste RED: admin anonimiza (cadastro limpo, consultas futuras canceladas, prontuario e pagamentos preservados); secretario 403; sem `confirm` 400
- [ ] 4.2 `GET /api/me/privacy/access-log` paginado sem dado clinico; A x B

## 5. Fechamento

- [ ] 5.1 Seed (`paciente@` vinculado, consentimento e um pedido aberto); OpenAPI + cliente TS
- [ ] 5.2 `openspec validate --all --strict`; testes, lint, build
