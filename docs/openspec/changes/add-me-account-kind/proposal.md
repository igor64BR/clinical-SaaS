## Why

Shell do front (`add-iam-org-shell`) precisa saber, sem org ativa, se a conta e paciente, equipe ou plataforma. Hoje `/api/me/context` so traz `isPlatformAdmin`; paciente e equipe-sem-org ficam iguais (listas vazias). Front teria que deduzir por ausencia de dado.

## What Changes

- `MeContextResponse` ganha `accountKind`: `patient` | `team` | `platform` (enum string no OpenAPI).
- Regra: flag global de super admin -> `platform`; senao existe vinculo proprio em qualquer tenant (policy `self_memberships`) -> `team`; senao `patient`. Precedencia platform > team > patient.
- **BREAKING** (sem consumidor ainda): `isPlatformAdmin` sai do `MeContextResponse`. Fonte unica: `accountKind`.
- Regenera `back-end/openapi/clinical.json` e cliente TS.

## Decisoes do Gate 1 (Igor, 2026-12-03)

1. `accountKind` com 3 valores, nao `hasTeamMembership`.
2. Remover `isPlatformAdmin`.
3. Super admin com vinculo continua `platform`.

## Capabilities

### Modified Capabilities

- `identity-access`: requisito "Contexto do usuario" ganha tipo de conta.

## Impact

- `Clinical.Identity` (`MeEndpoints`, `AuthContracts`), testes de integracao, OpenAPI, cliente TS gerado.
