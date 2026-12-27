# Proposta: página pública da organização, front (RF-BUS-01)

## Por quê

Back do BUS-01 entrou (PR #96). Falta tela: paciente abre link/QR, vê clínica, toca Agendar. Admin precisa do link e do QR para divulgar.

## O que muda

1. **Rota pública anônima** `/c/:slug`, fora do shell, sem guard. Consome `GET /api/public/organizations/{slug}` (cliente gerado).
   - Mostra: nome, unidades ativas (endereço, CEP, telefone `tel:`, WhatsApp `wa.me`), serviços ativos (nome, duração). Sem preço.
   - 404: tela amigável "clínica não encontrada". 429/erro: aviso com tentar de novo.
2. **Agendar**: botão leva a `/app/agendar`. Sem sessão, `authGuard` manda para `/entrar?returnUrl=/app/agendar`; login volta para Nova consulta (E6.3b). Seletor de organização também respeita `returnUrl`.
   - Sem cadastro aberto de paciente (conta nasce por convite). Tela pública diz: sem conta, fale com a clínica (telefone/WhatsApp da unidade).
3. **Admin: página pública** em `/app/unidades/pagina-publica` (permissão `units.manage`), botão na lista de unidades. Mostra link, copiar, abrir, QR na tela, baixar PNG e SVG.
4. **QR gerado no front** com `qrcode-generator` (sem dependência, ~20 KB, MIT). SVG próprio a partir da matriz; PNG desenhado em canvas.
5. **Slug no contexto**: `OrganizationDto` (`/me/context`, `/me/organizations`, login) ganha `slug`. Único ajuste de back; OpenAPI e cliente regenerados.

## Gate 1 (dono, perfil clinical, 2026-12-27)

- Rota `/c/:slug` curta para caber no QR.
- Lib `qrcode-generator` (zero deps) em vez de `qrcode` (traz deps de CLI).
- Sem autocadastro de paciente: fora (exige back e política de convite). Fica no aviso.
- Slug via `/me/context` em vez de endpoint novo.

## Fora do escopo

- RF-BUS-02/03 (busca por cidade/distância, aparecer na busca).
- Autocadastro de paciente.
- Pré-selecionar unidade/serviço na Nova consulta a partir da página pública.
