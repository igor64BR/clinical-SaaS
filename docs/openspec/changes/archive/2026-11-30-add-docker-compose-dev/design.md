## Context

Host Linux, Docker com ~5 GB. Dor anterior do Igor (app Even): `node_modules` escondido por volume anonimo, IDE sem pacote.

## Decisions

- Node: `node:26-bookworm-slim`. Mesma libc do host Linux; binario nativo (esbuild) serve nos dois. Host macOS/Windows: `npm install` do container baixa binario do container (opcional ja no lockfile).
- .NET: `mcr.microsoft.com/dotnet/sdk:10.0`. Container usa `UseArtifactsOutput` com `ArtifactsPath=back-end/.container/artifacts` so quando `DOTNET_RUNNING_IN_CONTAINER=true`. Host segue `bin/obj`. Sem conflito de `project.assets.json` com caminho de host.
- Cache NuGet e npm do container em `back-end/.container/` e `front-end/.container/` (gitignored, bind mount). Persistem entre `up` e ficam com dono do host. Sem volume nomeado com dono root.
- `user: ${UID:-1000}:${GID:-1000}`. `HOME` aponta para pasta gravavel.
- Watch por polling (`DOTNET_USE_POLLING_FILE_WATCHER`, `ng serve --poll`): inotify em bind mount nao e confiavel em todo host.
- Postgres e Redis com volume nomeado (dado, nao codigo).
- Credencial de dev fixa e publica (`clinical`/`clinical`). Nunca usada fora do compose. Sem `.env` obrigatorio.
- Portas: front 4200, back 5080, postgres 5432, redis 6379, mailpit 8025/1025, azurite 10000.
- Memoria: front 1,5 GB, back 2 GB (medido: ~1 GB e ~1,25 GB em repouso), postgres 512 MB, redis 128 MB, mailpit 128 MB, azurite 256 MB.

## Risks / Trade-offs

- Polling gasta CPU. Aceito em dev.
- `npm install` no start pode alterar `package-lock.json` se lockfile divergir. Mitigacao: `npm ci` no host e CI travam; diff aparece no git.
