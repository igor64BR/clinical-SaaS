# Seed de dev

Dados falsos para desenvolvimento. Roda so em `Development` e `Test`. Recusa `Production`.

```bash
docker compose --profile seed run --rm seed
# ou, no host (Postgres migrado e ConnectionStrings:Migrator definida):
dotnet run --project src/Clinical.DevSeed
```

Pode rodar varias vezes. Ids e dados nao mudam.

## Organizacoes

2 organizacoes, 2 unidades cada (`OrganizationsSeeder`, ordem 100).

## Usuarios

Senha unica de dev para todos: `Clinica-Dev-2026`. So existe aqui e na constante `IdentitySeeder.DefaultPassword`. Nunca vai para log.

| E-mail                     | Papel                                               |
| -------------------------- | --------------------------------------------------- |
| `paciente@clinical.test`   | paciente (sem vinculo de equipe)                    |
| `secretaria@clinical.test` | secretario na unidade 1 da org 1                    |
| `clinico@clinical.test`    | clinico na unidade 1 da org 1                       |
| `admin@clinical.test`      | admin nas unidades 1 e 2 da org 1                   |
| `admin2@clinical.test`     | admin na unidade 1 da org 2                         |
| `superadmin@clinical.test` | super admin (flag global, sem vinculo)              |
| `multipapel@clinical.test` | clinico na unidade 1 e admin na unidade 2 (org 1)   |
| `multiorg@clinical.test`   | secretario na org 1 (unidade 1) e na org 2 (unid 1) |

Login: `POST /api/auth/login` com `{ "email", "password" }`.

## Agenda

Expediente do clinico da org 1 na unidade 1: segunda a sexta, 08:00-12:00 e 14:00-18:00, fuso da unidade (`SchedulingSeeder`, ordem 500). Sem consultas semeadas: datas relativas nao cabem em seed fixo. Os servicos do `CatalogSeeder` ja estao habilitados para esse clinico.
