# Handoff: clinical-application, stage 3 (bootstrap)

Date: 2026-11-30 (BRT). From: Hermes desktop session (profile `default`, host `baiocco-personal`), model claude-opus-5-5 / anthropic.
Project cwd: `/home/baiocco/Repos/clinical-application`. Branch `main`, clean, no remote yet (nothing pushed).

## Objective now

Igor approved moving to **stage 3: raw bootstrap** of front-end, back-end, Docker and docker compose. Stages 1 (agentic SDD structure) and 2 (MVP requirements) are done and committed. Stages 4 (UX research + front-end mobile-first) and 5 (back-end + DB) come later and are NOT in scope now.

Talk to Igor in pt-BR natural language. SDD artifacts (specs, proposals, tasks, requirements) in pt-BR caveman voice (skill `caveman`).

## Mandatory first step

Per repo rule, every implementation starts with a **grill-me round** (skill `grill-me` -> `grilling`, Hermes `clarify` tool, up to 5 questions per call, recommended option first). Do not scaffold before Igor confirms shared understanding. Suggested frontier for stage 3:

- Versions: Node LTS (`.nvmrc`), Angular major, Ionic/Capacitor majors, .NET 10 SDK (`global.json`), PostgreSQL major, Redis.
- Compose services: front (ng/ionic serve hot reload), back (`dotnet watch`), postgres, redis, mailpit, azurite; mobile service? (Capacitor builds/live-reload strategy).
- Back-end solution layout for modular monolith (modules from requirements section 4: IAM, ORG, PAC, CAT, AGE, PAG, NOT, PRO, ODO, IND, AUD, BUS), test projects (xUnit/MSTest, Testcontainers, NetArchTest), Central Package Management, `packages.lock.json`.
- Front-end: standalone Angular + Ionic tabs/split-pane shell, lint (ESLint), test runner, i18n lib.
- CI provider (GitHub Actions?) and repo remote (GitHub org/name), branch protection.
- Close pending provider decisions D-37 (WhatsApp), D-39 (e-mail), D-40 (files) only if they affect the bootstrap (dev stand-ins: Mailpit, Azurite).
- Bootstrap delivered as OpenSpec change(s) under `docs/openspec/changes/` (e.g. `add-bootstrap-back-end`, `add-bootstrap-front-end`, `add-docker-compose-dev`), one change = one branch = one PR, per skill `sdd-workflow`.

## Hard rules (from AGENTS.md and Igor)

- Read `AGENTS.md` fully. Only `.agents/` + `AGENTS.md`; never create CLAUDE.md.
- Root folders only: `docs/`, `front-end/`, `back-end/`, `.agents/`, `.githooks/`; plus `compose.yaml`, root `package.json` (repo tooling only). No vanilla HTML/CSS/JS prototypes.
- Dependencies installed on host AND in containers (D-35, RNF-DEV-02): lockfiles committed, no anonymous volume hiding host `node_modules`, `global.json` + `.nvmrc`. Igor had pain with this on another app (Even).
- Docker compose with hot reload wherever possible.
- AutoMapper with Community license only (D-33).
- Trunk-based on `main`, short PRs, Conventional Commits in pt-BR, no AI mention in commits/PRs (D-34).
- Gate 2 grill-me with real evidence before closing each change.
- `AGENTS.md` is a protected file: edits need Igor's explicit approval (a prior edit was blocked until he approved).
- Igor prefers autonomous execution; ask only fundamental decisions; when he delegates a choice, decide.

## Key files

- `AGENTS.md`, `README.md` (humanized, pt-BR).
- `docs/requisitos/requisitos-mvp.md` v1.2: RF/RNF/RN/UC with Deve/Pode/Poderia. RNF-DEV-_ and RNF-ARQ-_ drive the bootstrap.
- `docs/decisoes/registro-decisoes-mvp.md`: D-01..D-50. Pending `proposta`: D-37, D-39, D-40.
- `docs/openspec/config.yaml` (OpenSpec 2.2.0, root `docs/openspec`; run via `npm run spec -- <cmd>` from repo root).
- Skills in `.agents/skills/` (43, lock in `skills-lock.json`). Project-own: `sdd-workflow`, `mobile-first-ui`, `ux-design-implementation`. Relevant for bootstrap: `angular-new-app`, `angular-developer`, `dotnet-webapi`, `csharp-expert`, `convert-to-cpm`, `directory-build-organization`, `setup-local-sdk`, `run-tests`, `solid`, `martin-clean-code`.
- `.githooks/pre-push`: prettier --write on pushed files, commits `style: aplica prettier`, aborts push; second push sends. Tested in a scratch repo.

## Commits so far

- `37fd850` docs: estrutura sdd, skills do projeto e requisitos do mvp
- `f2773fc` docs: descreve o projeto no readme
- `05b7e79` docs: fecha decisoes pendentes do mvp

## Environment facts

- Host has `dotnet`, `docker`, Node 26 / npm under `~/.hermes/tools`. Verify .NET 10 SDK presence with `dotnet --list-sdks` before deciding.
- mem0 was unreachable (DNS error) the whole prior session. Facts pending storage are in vault `~/Nextcloud/hermes-second-brain/inbox/2026-11-30-clinical-application-inicio.md`; retry mem0 when available.

## Next actions

1. Read this file, `AGENTS.md`, requirements sections 4 and 8.7, decisions file.
2. Inspect environment (SDKs, docker) via tools; do not ask Igor for facts.
3. Run stage-3 grill-me round(s); confirm shared understanding.
4. Create OpenSpec change(s), get Gate 1, implement, verify (host + container), Gate 2.
