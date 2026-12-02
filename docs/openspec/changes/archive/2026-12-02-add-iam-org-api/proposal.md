## Why

Etapa 5 segue D-93: depois da fundacao vem IAM+ORG. Nenhum modulo de negocio sobe sem login, tenant no token e policy no servidor. E5.2 passa de ~1500 linhas, entao quebra em duas changes em cascata (D-96): esta entrega o back-end e o contrato; `add-iam-org-shell` entrega login, escolha de org, shell, guards, telas e Playwright.

## What Changes

- ASP.NET Core Identity no modulo Identity, schema `identity`. Usuario global (sem `tenant_id`). Senha minima 10 caracteres (RNF-SEG-03). Bloqueio apos 5 falhas em 15 min (RF-IAM-10).
- Vinculo usuario x unidade x papel (`identity.unit_memberships`) com `tenant_id` e RLS. Papeis: secretario, clinico, admin. Usuario com papeis diferentes por unidade (RF-IAM-06).
- RLS do vinculo: policy `tenant_isolation` + policy extra `self_memberships` (`user_id = app.user_id`, so SELECT). Usuario le os proprios vinculos em qualquer tenant; nada alem disso. Sem BYPASSRLS.
- Paciente: usuario global sem vinculo de equipe. Super admin: flag global da conta. Ambos logam; sem destino nesta change.
- Login com e-mail e senha (RF-IAM-02). Access JWT 15 min com `sub`, `tid` e `uid` (unidade ativa) so (D-92). Sem permissoes no token.
- Refresh opaco rotativo com deteccao de reuso (D-91). Hash SHA-256 em `identity.refresh_tokens`, familia por sessao. Reuso revoga a familia inteira. Web: cookie httpOnly `Secure` `SameSite=Strict` path `/api/auth`. Nativo: token no corpo (cabecalho `X-Client: native`).
- Escolha de organizacao (RF-IAM-15): login devolve lista de orgs; 1 org entra direto. Token sem `tid` so acessa `/me/organizations` e `/auth/select-organization`. Troca de org e de unidade reemite access e refresh (RF-IAM-12, D-92).
- Logout encerra sessao do aparelho; "sair de todos" revoga todos os refresh do usuario (RF-IAM-05).
- `GET /me/context`: usuario, org e unidade ativa, unidades acessiveis, papeis na unidade ativa e permissoes efetivas (uniao dos papeis).
- Catalogo de permissoes em codigo (constantes), mapa papel -> permissoes estatico. Policy por permissao no ASP.NET Core em todo endpoint (RNF-SEG-04). Permissao checada contra vinculo na unidade ativa do token, lido do banco por requisicao.
- 403 auditado: tabela `audit.access_denied_events` (tenant, usuario, unidade, permissao, rota, trace id), RLS. Sem dado pessoal no log (RNF-SEG-08).
- Rate limiting em login e refresh (RNF-SEG-09).
- Unidades (RF-ORG-02, RF-ORG-09): admin lista, cria, edita, inativa. Campos: nome, endereco (CEP, logradouro, numero, complemento, bairro, cidade, UF), latitude/longitude opcionais, telefone, WhatsApp, fuso IANA, especialidade (`dentistry` no MVP). Secretario e clinico so leem as unidades onde tem vinculo.
- OpenAPI do ASP.NET Core vira fonte do contrato (D-85). Documento exportado em build para `back-end/openapi/clinical.json`. Cliente TS gerado em `front-end/src/app/api/generated` e commitado. CI falha se gerado divergir.
- Seed de dev: 1 usuario por papel (paciente, secretario, clinico, admin, super admin) + 1 usuario com 2 papeis em 2 unidades + 1 usuario em 2 orgs. Senha unica de dev documentada so no README do seed.

## Capabilities

### New Capabilities

- `identity-access`: contas, login, tokens, sessoes, contexto, permissoes, policies, 403 auditado.
- `organization-units`: CRUD de unidades pelo admin.
- `api-contract`: OpenAPI como fonte e cliente TS gerado.

### Modified Capabilities

- Nenhuma. Seed estende `IDevSeeder` sem mudar requirement de `data-foundation`.

## Impact

- Requisitos: RF-IAM-02, RF-IAM-05, RF-IAM-06, RF-IAM-10, RF-IAM-12 (back), RF-IAM-15 (back), RF-ORG-02, RF-ORG-09 (cadastro), RNF-TEN-02, RNF-TEN-03, RNF-SEG-03, RNF-SEG-04, RNF-SEG-08 (parcial), RNF-SEG-09 (login/refresh), RNF-DEV-04 (usuarios).
- Decisoes: D-85, D-89, D-91, D-92, D-95, D-96.
- Dependencias novas: Microsoft.AspNetCore.Identity.EntityFrameworkCore, Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.Extensions.ApiDescription.Server (export OpenAPI), gerador TS no front (`@hey-api/openapi-ts`, dev).

## Fora de escopo

- Telas, shell, guards, `*hasPermission`, Playwright: change `add-iam-org-shell`.
- Cadastro self-service, confirmacao de e-mail, recuperacao de senha, convite (RF-IAM-01/04/07): com Notificacoes (E5.7).
- MFA TOTP (RF-IAM-09/13): change propria antes de E5.8.
- Login social, biometria (RF-IAM-03/11, D-95).
- CRO e validacao (RF-IAM-08/14), toggle de contato do clinico (RF-IAM-16).
- Politicas por unidade (RF-ORG-03), marca (ORG-05), conta de recebimento (ORG-06), criar/suspender org pelo super admin (ORG-01/04): changes futuras.
- Redis: rate limit em memoria nesta change; Redis entra quando houver mais de uma replica.
