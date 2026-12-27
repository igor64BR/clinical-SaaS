# Design

## Rota pública

- `/c/:slug` antes do `**` em `app.routes.ts`. Sem guard. Componente standalone `PublicOrganizationPage` em `pages/public-organization/`.
- Serviço `PublicOrganizationService.load(slug)` devolve união: `ok` | `not-found` | `rate-limited` | `error`.
- `normalizeSlug(raw)`: `trim().toLowerCase()`. Diferente do raw: `router.navigate(['/c', norm], { replaceUrl: true })`.
- Layout: coluna única 360 px; em `lg` duas colunas (unidades | serviços). Cards do DS (`fix-list-items-as-cards`). Sem shell, sem tab bar. Cabeçalho com nome da org; CTA "Agendar consulta" fixo no rodapé em mobile.
- Endereço: `rua, número[, complemento] - bairro, cidade/UF, CEP 00000-000`. Função pura `formatAddress`.
- Telefone: `tel:+55<dígitos>`. WhatsApp: `https://wa.me/55<dígitos>`, `target=_blank rel=noopener`. Função pura `whatsAppLink`; vazio ou inválido: não mostra.
- Duração: `durationMinutes` (vem `number | string`) -> "30 min", "1 h 30 min". Função pura `formatDuration`.
- Lista vazia de serviços/unidades: texto neutro, sem erro.
- Título da aba: nome da org.

## Agendar

- Logado `patient`: `router.navigateByUrl('/app/agendar')`.
- Anônimo: `/entrar?returnUrl=%2Fapp%2Fagendar`. Login já respeita `returnUrl`.
- Logado `team`/`platform`: botão leva igual; guard de permissão existente decide (sem caso especial).

## Admin: Página pública

- Rota filha `unidades/pagina-publica` (antes de `:id`), `permissionGuard`, `units.manage`.
- Link = `location.origin + '/c/' + slug`. Slug de `session.organization().slug`.
- Copiar: `navigator.clipboard.writeText`; toast "Link copiado". Falha: campo selecionável como reserva.
- QR: `qrcode-generator`, correção de erro `M`, modo Byte.
  - SVG: `createSvgTag({ cellSize, margin, scalable: true })` -> Blob `image/svg+xml` -> download `pagina-publica-<slug>.svg`.
  - PNG: `renderTo2dContext` em canvas 1024 px -> `toBlob('image/png')` -> download `pagina-publica-<slug>.png`.
  - Cores fixas preto no branco (leitura garantida, também no tema escuro).
- Lib importada por `import()` dinâmico dentro do serviço `QrCodeService`: entra só no chunk do admin.

## Grill da lib de QR

| Lib                | Versão | Licença | Deps                           | Tamanho                   | SVG            | PNG                              |
| ------------------ | ------ | ------- | ------------------------------ | ------------------------- | -------------- | -------------------------------- |
| `qrcode-generator` | 2.0.4  | MIT     | zero                           | ~12 KB gzip sem minificar | `createSvgTag` | via canvas (`renderTo2dContext`) |
| `qrcode`           | 1.5.4  | MIT     | `pngjs`, `yargs`, `dijkstrajs` | maior, CommonJS           | `toString` svg | `toDataURL`                      |
| `angularx-qrcode`  | 22.0.1 | MIT     | `qrcode` + peer Angular 22     | `qrcode` + componente     | sim            | sim                              |

Escolha: `qrcode-generator`. ESM com tipos, zero dependência, menor. `qrcode` é CommonJS (aviso de build Angular) e arrasta CLI. `angularx-qrcode` amarra versão ao Angular e embute `qrcode`. Custo aceito: PNG por canvas, ~15 linhas nossas.

## Back

- `OrganizationDto(Guid Id, string Name, string Slug)`. Consultas que montam o DTO incluem slug. Teste de integração confere slug no `/me/context`. Isolamento A x B já existente cobre (slug é da própria org).

## Testes (Vitest, TDD)

1. Funções puras: `normalizeSlug`, `formatAddress`, `formatDuration`, `whatsAppLink`, `telLink`.
2. `PublicOrganizationService`: 200, 404, 429, erro de rede -> união certa.
3. `PublicOrganizationPage`: renderiza nome/unidades/serviços; não renderiza preço; 404 amigável; 429; slug maiúsculo redireciona com `replaceUrl`; Agendar anônimo vai a `/entrar?returnUrl=/app/agendar`; logado vai a `/app/agendar`.
4. `QrCodeService`: SVG contém `<svg`; PNG gera Blob `image/png` (canvas mockado no jsdom).
5. Página admin: mostra link com slug da sessão; copiar chama clipboard; downloads com nome certo; sem `units.manage` -> guard bloqueia.
6. e2e Playwright: visitante abre `/c/<slug do seed>` em 360; admin@test.com abre Página pública e baixa SVG.
