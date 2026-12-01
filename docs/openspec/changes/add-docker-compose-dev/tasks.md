## 1. Preparo

- [x] 1.1 `ArtifactsPath` condicional em `Directory.Build.props`; host intacto
- [x] 1.2 `proxy.conf.mjs` com `API_PROXY_TARGET`
- [x] 1.3 `.gitignore` para `.container/`

## 2. Compose

- [x] 2.1 Teste primeiro (RED): job/script de smoke falha sem compose
- [x] 2.2 `compose.yaml` perfil padrao + `full`, limites, healthchecks, UID/GID
- [x] 2.3 Smoke GREEN: health ready 200, front 200, perfil full ok
- [x] 2.4 Hot-reload provado no back e no front
- [x] 2.5 `dotnet build` e IDE no host ok com compose rodando; nada root no repo

## 3. Entrega

- [x] 3.1 CI job `compose`; check na branch protection
- [x] 3.2 Comandos no AGENTS.md e README
- [x] 3.3 `openspec validate --all --strict` ok
- [ ] 3.4 Gate 2 com evidencia; PR; CI verde; merge; arquivar
