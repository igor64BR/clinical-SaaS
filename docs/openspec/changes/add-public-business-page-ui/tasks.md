# Tarefas

- [ ] 1. Back: `slug` em `OrganizationDto` (login, select-organization, `/me/context`). Teste de integração. OpenAPI + cliente front regenerados.
- [ ] 2. Funções puras (`normalizeSlug`, `formatAddress`, `formatDuration`, `whatsAppLink`, `telLink`) com testes Vitest primeiro.
- [ ] 3. `PublicOrganizationService` sobre cliente gerado (200/404/429/erro). Testes.
- [ ] 4. Página `/c/:slug`: layout 360/1280, normalização com `replaceUrl`, 404, 429, sem preço, CTA Agendar com `returnUrl`. Testes.
- [ ] 5. `qrcode-generator` no `package.json` + lockfile (host e container). `QrCodeService` com import dinâmico, SVG e PNG. Testes.
- [ ] 6. Tela admin `/app/unidades/pagina-publica` + ação na lista de Unidades: link, copiar, QR, baixar PNG/SVG. Testes.
- [ ] 7. i18n pt-BR (Transloco), revisão humanizer.
- [ ] 8. e2e Playwright (visitante + admin).
- [ ] 9. Evidência Gate 2: prints 360 e 1280, claro e escuro (página pública, 404, admin). lint, test, build verdes; `openspec validate --strict`.
