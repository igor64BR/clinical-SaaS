## Context

`/me/context` aceita token sem `tid` (`AllowWithoutTenant`). Vinculos ficam em `identity.unit_memberships` com RLS; policy `self_memberships` deixa ler os proprios em qualquer tenant (mesma base de `/me/organizations`).

## Decisions

- Enum C# `AccountKind { Patient, Team, Platform }` serializado como string minuscula (`JsonStringEnumConverter<AccountKind>` com `JsonStringEnumMemberName`). OpenAPI sai com `enum` de strings; cliente TS vira union.
- Calculo: `IsPlatformAdmin ? Platform : AnyAsync(m => m.UserId == userId) ? Team : Patient`. Uma consulta `EXISTS`, so nos vinculos do proprio usuario. Nao expoe tenant nem unidade de outra org.
- Calculo roda com e sem `tid`: kind e da conta, nao da org ativa.

## Risks / Trade-offs

- Remover `isPlatformAdmin` quebra contrato -> sem consumidor no front (`add-iam-org-shell` ainda nao mergeada); shell usa `accountKind`.
