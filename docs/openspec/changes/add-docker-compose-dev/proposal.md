## Why

Back e front existem, mas o ambiente nao sobe com um comando. RNF-DEV-01 e RNF-DEV-03 pedem `docker compose up` com hot-reload. Decisoes D-35, D-51, D-56, D-57.

## What Changes

- `compose.yaml` na raiz. Perfil padrao: `front`, `back`, `postgres`, `redis`. Perfil `full`: + `mailpit`, `azurite`.
- `back`: imagem SDK .NET 10, codigo por bind mount, `dotnet watch`. Saida de build do container separada da do host (artifacts em pasta propria). Restore no container com lockfile.
- `front`: imagem Node 26 (glibc, mesma familia do host), codigo e `node_modules` por bind mount. `npm install` no start so completa o que falta. Nenhum volume anonimo sobre `node_modules`.
- Containers rodam com UID/GID do host. Arquivo criado no bind mount nao vira root.
- Limite de memoria por servico (D-57).
- Proxy de dev do front le alvo do ambiente (`API_PROXY_TARGET`); host segue `localhost:5080`.
- Healthcheck em `postgres`, `redis` e `back` (`/health/ready`). `back` espera `postgres` saudavel.
- CI: job `compose` sobe perfil padrao com `--wait` e checa `/health/ready` e a pagina do front. Check entra na branch protection.
- AGENTS.md e README ganham comandos de compose.

## Capabilities

### New Capabilities

- `dev-environment`: ambiente local em containers, hot-reload, dependencias no host e no container.

### Modified Capabilities

Nenhuma.

## Impact

- Requisitos: RNF-DEV-01, RNF-DEV-02, RNF-DEV-03 (parcial: seed RNF-DEV-04 fica para etapa 5), RNF-OBS-02 (healthcheck no compose).
- Arquivos: `compose.yaml`, `back-end/Directory.Build.props`, `front-end/proxy.conf.mjs`, `.gitignore`.

## Fora de escopo

- Seed de dados (RNF-DEV-04): etapa 5, junto com EF Core.
- Uso de Redis, Mailpit e Azurite pela API: etapa 5 (so sobem agora).
- Imagem de producao e deploy Azure.
