# Provisionamento do Postgres no Azure

Roles ficam fora das migrations EF (D-86, D-87). No dev, `docker/postgres/init/01-roles.sh` cria as roles. No Azure Database for PostgreSQL, rodar o equivalente uma vez por ambiente, com um admin do servidor.

## Roles

| Role                | Uso                        | Atributos                                                   |
| ------------------- | -------------------------- | ----------------------------------------------------------- |
| `clinical_migrator` | bundle EF (dono do schema) | `LOGIN`, `NOBYPASSRLS`, `CREATE` no banco                   |
| `clinical_app`      | API em runtime             | `LOGIN`, `NOBYPASSRLS`; GRANTs vem das migrations           |
| `clinical_platform` | super admin (so leitura)   | `LOGIN`, `BYPASSRLS`; `SELECT` via migrations; auditar E5.8 |

## Passos

1. Gerar tres senhas fortes e guardar no Key Vault. Nunca no repositorio.
2. Como admin do servidor, no banco `clinical`: `CREATE ROLE ... LOGIN PASSWORD ...` para cada role, como no script de init. `GRANT CREATE ON DATABASE clinical TO clinical_migrator`.
3. Pipeline de deploy: gerar o bundle (`dotnet ef migrations bundle`) e rodar como job com a connection string de `clinical_migrator`, antes de subir a nova revisao da API.
4. API: connection string de `clinical_app`. A API nao aplica migration ao subir.
5. Conferir: `SELECT rolname, rolbypassrls FROM pg_roles WHERE rolname LIKE 'clinical_%'` mostra `true` so em `clinical_platform`.
