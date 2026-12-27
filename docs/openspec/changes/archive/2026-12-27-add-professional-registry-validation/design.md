## Decisoes

- Chave (tenant, user): CRO e da pessoa, vale em toda unidade da org. Sem linha = pendente.
- Mudar numero/UF volta para `pending`. Validar -> `active`. Inativar -> `inactive`. Validar de novo reativa.
- Gate: `IProfessionalRegistryGate.IsActiveAsync(tenantId, userId)`, escopo proprio ligado ao tenant, RLS vale.
- Bloqueio por endpoint filter `RequireActiveProfessionalRegistry()` nas rotas de escrita, antes do handler. 403 ProblemDetails com `code = professional_registry_inactive`.
- Auditoria: filter marca o motivo; `DeniedResponseAuditFilter` grava 1 linha em `access_denied_events` com `permission = professional_registry_inactive`. Sem linha duplicada.
- Admin ve so nome, papel, CRO/UF, status. Nunca dado clinico.
