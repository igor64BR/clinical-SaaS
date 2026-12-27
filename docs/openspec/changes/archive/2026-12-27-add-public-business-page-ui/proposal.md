# Proposta: página pública da organização (front do RF-BUS-01)

Branch: `feat/public-business-page-ui`.

## Por quê

Back do RF-BUS-01 pronto (PR #96): `GET /api/public/organizations/{slug}`, anônimo, rate limit 60/min por IP, cache 60 s. Falta front: visitante não vê página, admin não tem link nem QR para divulgar.

## O que muda

1. **Rota pública `/c/:slug`.** Anônima, fora do shell. Cliente gerado `getApiPublicOrganizationsBySlug`. Mostra nome da org, unidades ativas (endereço, telefone `tel:`, WhatsApp `wa.me`), serviços ativos (nome + duração). Sem preço. 404 vira tela amigável. 429 vira aviso "tente de novo em instantes". Mobile-first 360 px, texto pt-BR via Transloco.
2. **Slug normalizado.** Front aplica `trim` + minúsculas. Se URL veio diferente, troca para forma canônica (`replaceUrl`). Motivo: slug só existe em minúsculas (regex do back) e chave do cache do back é sensível a caixa.
3. **Botão Agendar.** Leva a `/entrar?returnUrl=/app/agendar`. Logado como paciente: vai direto para Nova consulta (E6.3b). Sem pré-seleção de org nesta change (paciente não tem org ativa; opções já vêm só das orgs com vínculo). Conta sem vínculo cai no estado "cadastro não vinculado" que já existe.
4. **Sem cadastro próprio do paciente.** Não existe API de auto cadastro. Página mostra "Ainda não é paciente? Fale com a clínica" com WhatsApp/telefone. Auto cadastro vira change futura.
5. **Admin: tela "Página pública".** Rota `/app/unidades/pagina-publica`, permissão `units.manage`, ação na lista de Unidades. Mostra link, botão copiar, QR na tela, baixar PNG e SVG. QR gerado no front com `qrcode-generator`.
6. **Back mínimo:** `OrganizationDto` ganha `slug` (login, select-organization e `/me/context`). Admin precisa do slug da própria org. Campo novo, sem quebra; OpenAPI e cliente regenerados.

## Fora do escopo

RF-BUS-02 (busca por distância) e RF-BUS-03 (aparecer na busca). Auto cadastro do paciente. Pré-seleção de org/serviço no Agendar. Preço. SEO/SSR.

## Gaps aceitos do back

- Cache 60 s: mudança em unidade/serviço demora até 60 s na página. Tela não promete tempo real.
- Chave do cache sensível a caixa: mitigado pela normalização do item 2.

## Riscos

- Biblioteca nova no bundle: carregada só na rota lazy do admin.
- Rate limit 429 em rede compartilhada (NAT): tela trata com aviso, sem retry automático.
