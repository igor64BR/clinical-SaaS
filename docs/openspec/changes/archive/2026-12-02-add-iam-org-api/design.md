## Context

Fundacao (E5.1) entregou DbContext por modulo, RLS com `app.tenant_id`, roles `clinical_migrator`/`clinical_app`/`clinical_platform`, bundle EF, seed e OTel. Modulos Identity e Audit so tem esqueleto. Organizations tem `tenants` (global) e `units` (RLS) minimos. Front so tem `home`.

## Goals / Non-Goals

**Goals:** login, tokens, contexto, policies, 403 auditado, CRUD de unidades, contrato OpenAPI + cliente TS, seed por papel. Tudo com teste de isolamento A x B.

**Non-Goals:** telas (change `add-iam-org-shell`), e-mail, MFA, login social, politicas de unidade, super admin funcional.

## Decisions

1. **Identity no schema `identity`.** `IdentityDbContext` herda base de modulo; tabelas do Identity (`users`, `user_claims`...) sao globais, sem RLS, nomes snake_case. Nada de `roles` do Identity: papel de equipe vive em `unit_memberships`. Super admin = coluna `is_platform_admin` em `users`.
2. **Vinculo com RLS dupla.** `identity.unit_memberships(id, tenant_id, unit_id, user_id, role, created_at)`, unico (unit_id, user_id, role). `EnableTenantRls` + policy nova `self_memberships FOR SELECT USING (user_id = current_setting('app.user_id', true)::uuid)`. Policies permissivas somam (OR). Helper novo `EnableSelfReadPolicy(schema, table, column)` em `TenantRlsMigrationExtensions`, com teste. `TenantConnectionInterceptor` passa a setar tambem `app.user_id` (vazio quando anonimo). `unit_id` referencia unidade de outro modulo so por id (sem FK cross-schema).
3. **Integridade entre modulos.** Identity nao le `organizations.units`. Organizations expoe `IUnitDirectory` em `Clinical.Organizations.Contracts` (unidade existe, ativa, tenant). Identity usa so o contrato.
4. **Tokens.** JWT HS256 com chave de config (dev: user-secrets/compose env; Azure: Key Vault, RNF-SEG-07). Claims: `sub`, `tid?`, `uid?`, `sid` (familia), `jti`. Clock skew 30 s. Refresh: 32 bytes aleatorios base64url; tabela `identity.refresh_tokens(id, family_id, user_id, token_hash, expires_at, used_at, revoked_at, created_at)`, global (sem tenant: sessao e do usuario). Validade 14 dias deslizante, maximo absoluto 30 dias por familia. Troca em transacao com `used_at IS NULL` no UPDATE (corrida = reuso).
5. **Web x nativo.** Mesmo endpoint. `X-Client: native` -> refresh no corpo; sem cabecalho -> cookie `clinical_rt` (sem prefixo `__Host-`, que exige `Path=/`), `HttpOnly; Secure; SameSite=Strict; Path=/api/auth`. Front web sempre via proxy same-origin, sem CORS com credencial.
6. **Permissoes.** `Permissions` (constantes string, ex.: `units.read`, `units.manage`, `context.read`) no `Clinical.Identity.Contracts`. `RolePermissionMap` estatico. Policy dinamica: `PermissionPolicyProvider` cria policy `perm:<nome>`; `PermissionHandler` le vinculos do usuario na `uid` do token (consulta indexada, sem cache nesta change). Endpoint usa `.RequirePermission(Permissions.UnitsManage)`.
7. **Tenant da requisicao.** Middleware le `tid`/`uid`/`sub` do JWT validado e preenche `ITenantContext`. Sem `tid`: so rotas marcadas `AllowWithoutTenant`. Teste de arquitetura garante policy em todo endpoint nao anonimo.
8. **403 auditado.** `IAuthorizationMiddlewareResultHandler` customizado: em `Forbidden` grava `access_denied_events` via contrato `IAccessDeniedRecorder` (Audit). Negativa sem tenant grava pela propria `clinical_app` com `tenant_id` nulo, via policy de INSERT especifica `WITH CHECK (tenant_id IS NULL OR tenant_id = app.tenant_id)`; leitura de nulos so `clinical_platform`.
9. **Rate limit.** `Microsoft.AspNetCore.RateLimiting` em memoria, janela fixa por IP: login 10/min, refresh 30/min. Redis quando houver mais de uma replica (D-90).
10. **OpenAPI e cliente.** `Microsoft.Extensions.ApiDescription.Server` gera `back-end/openapi/clinical.json` no build. Front: `@hey-api/openapi-ts` (cliente fetch + tipos), script `npm run api:generate`. CI: gera e `git diff --exit-code`.
11. **Endpoints.** Minimal APIs agrupadas por modulo (`MapIdentityEndpoints`, `MapUnitEndpoints`). Erros em ProblemDetails. Validacao com `DataAnnotations` + regra propria para fuso (`TimeZoneInfo.TryFindSystemTimeZoneById`), UF (lista fixa) e telefone E.164.

## Risks / Trade-offs

- [Permissao lida do banco por requisicao] -> custo de 1 query indexada; cache Redis por tenant quando necessario (RNF-TEN-04).
- [Access continua valido ate 15 min apos logout] -> aceito por D-91; permissao revalidada por requisicao reduz janela de privilegio.
- [Policy `self_memberships` amplia leitura] -> so SELECT, so linhas do proprio usuario; teste SQL dedicado.
- [Chave JWT simetrica] -> uma API so emite e valida; troca para chave assimetrica se surgir outro consumidor.

## Migration Plan

Migrations EF novas nos modulos Identity, Organizations (colunas de unidade) e Audit; bundles novos no servico `migrate`. Rollback = migration `Down`. Nada roda fora do EF.

## Open Questions

- Nenhuma. Gate 1 (Igor, 2026-12-02) confirmou: refresh 14 dias deslizante / 30 absoluto; vinculo lido do banco por requisicao; 403 sem tenant gravado com `tenant_id` nulo; HS256.
