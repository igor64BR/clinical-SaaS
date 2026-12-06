## 1. Back-end

- [x] 1.1 Enum `AccountKind` + campo `AccountKind` em `MeContextResponse`; remove `IsPlatformAdmin`
- [x] 1.2 `MeEndpoints.ContextAsync` calcula kind (platform > team > patient), com e sem `tid`
- [x] 1.3 Testes de integracao: paciente, secretario/clinico/admin, super admin (com e sem vinculo), equipe sem org ativa (2 orgs), isolamento A x B

## 2. Contrato

- [x] 2.1 `dotnet build` regenera `openapi/clinical.json`
- [x] 2.2 `npm run api:generate` regenera cliente TS
