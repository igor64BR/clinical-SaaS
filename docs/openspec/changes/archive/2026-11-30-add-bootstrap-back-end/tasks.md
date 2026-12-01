## 1. Base

- [x] 1.1 `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, solution `.slnx`
- [x] 1.2 `Clinical.SharedKernel`

## 2. Modulos

- [x] 2.1 Teste de arquitetura primeiro (RED): fronteira `.Contracts` e nucleo -> ODO (Dentistry)
- [x] 2.2 12 modulos + 12 `.Contracts` com `Add<Modulo>Module`
- [x] 2.3 Teste de arquitetura GREEN

## 3. Host

- [x] 3.1 Teste de integracao primeiro (RED): health live/ready com Testcontainers, OpenAPI em dev
- [x] 3.2 `Clinical.Api` com `/api/v1`, OpenAPI, health checks; registra modulos
- [x] 3.3 Testes GREEN

## 4. Entrega

- [x] 4.1 Lockfiles gerados e commitados; restore locked ok no host
- [x] 4.2 CI GitHub Actions: back-end + openspec validate
- [x] 4.3 Comandos de back-end no AGENTS.md (com ok do Igor)
- [x] 4.4 `openspec validate --all --strict` ok
- [ ] 4.5 Gate 2 com evidencia; PR; CI verde; merge; branch protection na main
