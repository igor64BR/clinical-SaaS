# AGENTS.md

Guia unico para agentes de IA neste repositorio. Padrao `.agents/` + `AGENTS.md`.
Proibido criar `CLAUDE.md`, `.claude/`, `.cursor/rules` ou equivalentes. Ferramenta que exige arquivo proprio aponta para este.

## Produto

ERP SaaS multi-tenant para clinicas. MVP: odontologia, nucleo generico com modulos de especialidade plugaveis.
Requisitos: `docs/requisitos/requisitos-mvp.md`. Decisoes: `docs/decisoes/`. Specs vivas: `docs/openspec/specs/`.

## Estrutura (so pastas essenciais)

```
.agents/skills/     skills do projeto (versionadas, lock em skills-lock.json)
docs/               requisitos, decisoes, ux e OpenSpec (docs/openspec: specs + changes)
front-end/          Angular + Ionic + Capacitor (web, Android, iOS)
back-end/           .NET 10, monolito modular
compose.yaml        front, back, postgres, redis, mailpit; perfil full: azurite
package.json        so ferramentas de repo (OpenSpec, Prettier)
.githooks/          hooks git (pre-push com Prettier)
```

Proibido: prototipo HTML/CSS/JS vanilla, pastas `playground/`, `poc/`, `temp/`, scripts soltos na raiz.

## Stack fixa

- Front: Angular (standalone, signals) + Ionic + Capacitor. Mobile-first.
- Back: .NET 10, ASP.NET Core, EF Core + Npgsql, AutoMapper (licenca Community; comercial antes da producao), ASP.NET Core Identity + JWT/refresh.
- Dados: PostgreSQL (RLS por tenant) + Redis. Extensoes Postgres instaladas sob demanda, via migration.
- Infra alvo: Azure Container Apps + Azure Database for PostgreSQL, regiao Brasil.

## Regras de trabalho (obrigatorias)

1. **SDD sempre.** Seguir skill `sdd-workflow` (OpenSpec em `docs/`). Sem change aprovada, sem codigo.
2. **grill-me em toda implementacao.** Gate 1 antes de codar (proposta). Gate 2 antes de fechar (entrega com evidencia real). Usar skill `grill-me`/`grilling`.
3. **Idioma.** Codigo, comentarios, nomes, mensagens de log/excecao e testes em en-US. Texto de UI para usuario final em pt-BR via i18n. Docs, specs, commits e PRs em pt-BR.
4. **Specs em voz caveman** (skill `caveman`): requisitos, specs, proposals, designs, tasks. Conversa com usuario em linguagem natural.
5. **Codigo:** TDD + SOLID (`solid`), clean code (`martin-clean-code`). Back-end: `dotnet-webapi`, `csharp-expert`, `optimizing-ef-core-queries`. Front: `angular-developer`.
6. **UI/UX:** `mobile-first-ui` (360 px primeiro) + `ux-design-implementation` (Nielsen, vieses, UX writing) + `no-ai-slop` + `accessibility-audit`.
7. **Texto para humano** (UI, e-mail, README, PR): revisar com `humanizer`.
8. **Docker com hot-reload** para todo servico com codigo (front: `ng serve`/Ionic; back: `dotnet watch`). Tudo definido em `compose.yaml`.
9. **Dependencias no host tambem.** NuGet e npm restaurados no host (`dotnet restore`, `npm ci`) e no container. IDE nao pode mostrar pacote faltando. Nunca volume anonimo escondendo `node_modules`. Lockfiles commitados (`package-lock.json`, `packages.lock.json`). Versoes fixas: `global.json`, `.nvmrc`.
10. **Seguranca e LGPD:** dado clinico so para papel clinico da unidade. Secretario, admin e super admin nunca leem dado clinico identificado. Todo acesso a dado clinico auditado. Nada sensivel em log, push ou previa de WhatsApp.
11. **Multi-tenant:** toda tabela de negocio tem `tenant_id`; RLS ativa; teste de isolamento obrigatorio em todo endpoint com dado.

## Dados e migrations (back-end)

- Um DbContext por modulo, um schema Postgres por modulo. Toda tabela de negocio tem `tenant_id`, RLS com ENABLE + FORCE e policy `tenant_isolation`. Usar `migrationBuilder.EnableTenantRls(schema, tabela)` e os helpers de GRANT/REVOKE em `Clinical.SharedKernel.Persistence`.
- Todo comando no banco vai pela CLI do EF (migration + bundle). So CREATE ROLE/senhas ficam fora (`docker/postgres/init/01-roles.sh`; Azure: `docs/infra/provisionamento-postgres-azure.md`). Impossivel pelo EF: perguntar ao desenvolvedor (D-87).
- Roles: `clinical_migrator` (owner, roda migrations), `clinical_app` (API, sem BYPASSRLS), `clinical_platform` (BYPASSRLS, so SELECT). A API nunca migra ao subir.
- Comandos (em `back-end/`, tool local `dotnet-ef`):

```bash
dotnet tool restore
dotnet ef migrations add <Nome> --project src/Modules/<Mod>/Clinical.<Mod> --startup-project src/Modules/<Mod>/Clinical.<Mod> --output-dir Persistence/Migrations
dotnet ef migrations bundle --force --project src/Modules/<Mod>/Clinical.<Mod> --startup-project src/Modules/<Mod>/Clinical.<Mod> --output .container/bundles/<mod>
```

- Compose roda os bundles no servico `migrate`, antes do `back`. Porta do Postgres no host: `POSTGRES_PORT` (padrao 5432).
- Seed de dev (so Development/Test; recusa Production): `docker compose --profile seed run --rm seed` ou `dotnet run --project src/Clinical.DevSeed`. Todo modulo novo registra o seu `IDevSeeder`.
- Usuarios do seed (senha unica de dev no `back-end/src/Clinical.DevSeed/README.md`; nunca em log): `paciente@`, `secretaria@`, `clinico@`, `admin@` (2 unidades), `admin2@` (org 2), `superadmin@`, `multipapel@` (clinico + admin em 2 unidades), `multiorg@` (2 orgs), todos `@test.com`.
- Autorizacao: todo endpoint nao anonimo usa `.RequirePermission(Permissions.X)` (catalogo em `Clinical.Identity.Contracts`; mapa papel -> permissao em `RolePermissionMap`). Token so leva `sub`/`tid`/`uid`/`sid`/`jti`. Cada 403 grava em `audit.access_denied_events`. Teste `PolicyCoverageTests` barra endpoint sem policy.
- Todo endpoint com dado exige teste de isolamento tenant A x B: `TenantDatabaseFixture` e `TenantIsolationAssertions` em `tests/Clinical.IntegrationTests/Support`.
- Telemetria: `AddClinicalTelemetry()` e `UseCorrelationId()`. OTLP se `OTEL_EXPORTER_OTLP_ENDPOINT` definido; senao traces no console em Development.

## Git

- Trunk-based em `main`. Branch curta por change: `feat/<change>`, `fix/<change>`.
- 1 change OpenSpec = 1 branch = 1 PR. PR curta.
- Merge sempre com merge commit (`gh pr merge --merge --delete-branch`). Proibido squash e rebase: historico do git 100% preservado.
- Apos o merge, remover a branch da implementacao no remoto e no local (`git branch -d <branch>`).
- Conventional Commits em pt-BR (`feat(agenda): ...`). Sem mencao a IA em commit ou PR.
- CI obrigatoria: lint + testes + build (front e back) + `openspec validate --all --strict`.

## Comandos

```bash
npm ci                          # raiz: OpenSpec + Prettier; ativa hooks (.githooks)
npm run spec -- list            # OpenSpec (roda dentro de docs/)
npm run spec:validate           # valida specs e changes
npm run format                  # prettier --write
npx skills experimental_install # restaurar skills do skills-lock.json
```

Hook `pre-push` (`.githooks/pre-push`): roda `prettier --write` nos arquivos alterados pelos commits do push.
Se corrigir algo, cria commit `style: aplica prettier` e interrompe o push. Rodar `git push` de novo.
Limite do git: commit criado no pre-push nao entra no push em andamento.

Back-end (`back-end/`, SDK fixado em `global.json`, testes via Microsoft Testing Platform):

```bash
dotnet restore Clinical.slnx                         # gera/atualiza packages.lock.json (commitar)
dotnet format Clinical.slnx --verify-no-changes      # lint
dotnet build Clinical.slnx
dotnet test --solution Clinical.slnx                 # Testcontainers: exige Docker
dotnet test --project tests/Clinical.ArchitectureTests
dotnet watch --project src/Clinical.Api              # http://localhost:5080
```

Modulos em `back-end/src/Modules/<Nome>/Clinical.<Nome>` + `.Contracts`. Modulo so referencia `.Contracts` de outro; nucleo nunca referencia `Dentistry` (ODO). Testes de arquitetura garantem.

Front-end (`front-end/`, Node do `.nvmrc` da raiz):

```bash
npm ci                 # install scripts liberados so pelos `allowScripts` do package.json
npm start              # ng serve em http://localhost:4200, proxy /api -> :5080
npm run lint
npm test               # Vitest
npm run build
npm run cap:sync       # build + copia para android/ e ios/
npx @ionic/cli cap run android -l --external   # live reload no aparelho
```

Texto de UI so em `front-end/public/i18n/pt-BR.json` (Transloco). Ionic 9: providers de `@ionic/angular`, componente de `@ionic/angular/ion-<nome>`.

Compose (raiz). Preparar o host uma vez (`npm ci` em `front-end/`, `dotnet restore` em `back-end/`), depois:

```bash
docker compose up -d --wait               # front :4200, back :5080, postgres :5432, redis :6379, mailpit :8025
docker compose --profile full up -d --wait   # + azurite :10000 (mailpit :8025/:1025 ja sobe no perfil padrao)
docker compose logs -f back
docker compose down                       # -v apaga dados do postgres/redis
```

Codigo e `node_modules` entram por bind mount, sem volume por cima. Container roda com UID/GID do host (`HOST_UID`/`HOST_GID`, padrao 1000). Build do back no container vai para `back-end/.container/artifacts`, separado do `bin/obj` do host. Hot-reload por polling.

Contrato da API (OpenAPI e a fonte, D-85): `dotnet build` em `back-end/` exporta `back-end/openapi/clinical.json` (commitar). Cliente TS gerado e commitado, nunca editado a mao:

```bash
cd front-end && npm run api:generate   # @hey-api/openapi-ts -> src/app/api/generated
```

Mudou endpoint: `dotnet build` no back, `npm run api:generate` no front, commitar os dois. A CI regenera e falha com `git diff --exit-code`.

## Skills disponiveis (`.agents/skills/`)

| Area     | Skills                                                                                                                                                                                                                                                                                     |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Processo | `sdd-workflow`, `openspec*`, `grill-me`, `grilling`, `caveman`                                                                                                                                                                                                                             |
| Codigo   | `solid`, `martin-clean-code`, `csharp-expert`, `dotnet-webapi`, `optimizing-ef-core-queries`, `convert-to-cpm`, `directory-build-organization`, `setup-local-sdk`, `run-tests`, `code-testing`, `test-anti-patterns`, `angular-developer`, `angular-new-app`, `security-baseline`          |
| UX/UI    | `mobile-first-ui`, `ux-design-implementation`, `ux-research`, `usability-testing`, `journey-mapping`, `information-architecture`, `form-strategy`, `multi-step-form-design`, `scheduler-and-booking-design`, `design-system`, `accessibility-audit`, `no-ai-slop`, `web-design-guidelines` |
| Texto    | `humanizer`, `writing-guidelines`                                                                                                                                                                                                                                                          |

Skill nova: propor via grill-me, instalar com `npx skills add <repo> -s <skill> -a codex --copy -y` (vai para `.agents/skills/`), commitar `skills-lock.json`.
