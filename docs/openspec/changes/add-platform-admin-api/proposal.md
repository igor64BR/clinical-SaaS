## Why

D-93: ultima etapa = LGPD + Super admin. Hoje super admin e so flag `IsPlatformAdmin` na conta, sem endpoint. Org (tenant) so nasce por seed. Role `clinical_platform` (BYPASSRLS, so SELECT, D-86) existe mas nenhum caminho usa. Fatia inteira passa muito de 1500 linhas, entao quebra (D-96), um change por modulo, em sequencia:

1. `add-platform-admin-api` (esta): super admin no back (ORG + AUD).
2. `add-platform-admin-ui`: telas do super admin.
3. `add-lgpd-rights-api`: direitos do titular (PAC/AUD): termos versionados, exportacao, exclusao/anonimizacao.
4. `add-lgpd-rights-ui`: telas do paciente para LGPD.

## What Changes

- **Permissoes de plataforma** (`platform.*`), concedidas so pela flag global de super admin, nunca por vinculo de unidade: `platform.organizations.read`, `platform.organizations.manage`, `platform.audit.read`, `platform.support-access`. Super admin MUST NOT receber permissao de dado clinico nem de unidade (D-43, regra 10). Policy checa flag no banco por requisicao.
- **Organizacoes (RF-ORG-01/04):** `tenants` ganha `legal_name`, `cnpj` (unico, validado), `slug` (unico), `status` (active|suspended), `suspended_at`. Endpoints: `GET /api/platform/organizations` (paginado, busca), `GET .../{id}`, `POST` (cria org + convite do primeiro admin por e-mail via outbox), `POST .../{id}/suspend` e `.../reactivate` (motivo obrigatorio).
- **Suspensao:** login e refresh de qualquer usuario de org suspensa negados (exceto super admin); tokens ativos invalidados no proximo refresh e na checagem de policy (status lido por requisicao, cache Redis curto). Dados preservados.
- **Leitura cross-tenant (RNF-TEN-06):** recomendado: conexao dedicada `clinical_platform` (so SELECT, BYPASSRLS) sobre visoes `platform.*_v` sem dado clinico e sem dado pessoal de paciente (contagens). Escrita de plataforma (criar/suspender org) segue como `clinical_app` em tabelas globais sem RLS. Alternativa rejeitada: BYPASSRLS no `clinical_app`.
- **Auditoria de plataforma (RF-AUD-03/04, D-86 bypass auditado):** tabela `audit.platform_access_events` (sem tenant RLS, so plataforma le): ator, acao, org alvo, motivo, rota, trace, instante, resultado. Toda chamada `/api/platform/*` grava evento. Acesso de suporte a dado cadastral de org (`GET .../{id}/support` com usuarios da equipe e unidades, sem pacientes) exige `reason` (min 10 chars) e grava. `GET /api/platform/audit` paginado/filtrado (org, ator, periodo) le eventos de plataforma + negativas.
- **Indicadores minimos (RF-IND-08, parcial):** `GET /api/platform/overview`: orgs ativas/suspensas, usuarios ativos, consultas e pagamentos do mes (so contagens).
- Isolamento: usuario de equipe/paciente recebe 403 auditado em todo `/api/platform/*`; teste que conexao `clinical_platform` nao le schemas clinicos (`medical_records`, `dentistry`). Seed: `superadmin@` + org 2 suspensa opcional. OpenAPI + cliente TS.

## Fora desta change

MFA TOTP (RF-IAM-09, change de IAM propria); impersonacao (nao existe, proibida); painel de falhas de integracao; LGPD do titular (change 3); telas (change 2); retencao 20/5 anos automatizada (RF-AUD-05, job futuro).

## Decisoes para o Gate 1 (recomendadas)

1. Quebra em 4 changes na ordem acima.
2. Super admin sem nenhum acesso a paciente identificado, nem por suporte (suporte ve so equipe/unidades da org).
3. Leitura cross-tenant via `clinical_platform` + visoes agregadas; escrita como `clinical_app`.
4. Suspensao corta login/refresh e invalida sessao na proxima requisicao.
5. Primeiro admin por convite (e-mail Mailpit, token de uso unico 72 h).

## Capabilities

### New Capabilities

- `platform-admin`: organizacoes, suspensao, auditoria de plataforma, visao geral.

### Modified Capabilities

- `identity-access`: permissoes `platform.*`; login/refresh negam org suspensa.

## Impact

RF-ORG-01, RF-ORG-04, RF-AUD-03 (plataforma), RF-AUD-04, RF-IND-08 (parcial), RNF-TEN-06. D-43, D-86, D-93, D-96.
