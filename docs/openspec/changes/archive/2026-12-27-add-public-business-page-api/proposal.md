# Proposta: página pública da organização, back (RF-BUS-01)

## Por quê

RF-BUS-01 (Deve): paciente acha clínica por link/QR, vê unidades, endereços, serviços e agenda. Hoje nada é público além do login.

## O que muda

1. **Endpoint anônimo** `GET /api/public/organizations/{slug}` no módulo BUS (PublicSearch).
   - Responde: nome, slug, unidades ativas (nome, endereço, CEP, telefone, WhatsApp), serviços ativos (nome, duração).
   - Nunca responde: `tenant_id`, razão social, CNPJ, preço, clínicos, nada de paciente.
   - Slug desconhecido ou organização suspensa: 404.
2. **"Visível" = ativo + projeção pública.** Unidade/serviço inativo some. Sem flag nova por linha (decisão do dono no Gate 1: menos tela de admin; flag por linha entra se alguém pedir).
3. **RLS intacta.** Tabela `tenants` é global. Unidades e serviços são lidos por diretórios dos módulos donos (`IPublicOrganizationDirectory`, `ICatalogDirectory.ListActiveServicesAsync`), cada um em escopo preso ao tenant do slug. Nenhuma policy nova, nenhum BYPASSRLS.
4. **Rate limit** por IP: `RateLimiting:PublicPagePerMinute` (padrão 60). 429 com ProblemDetails.
5. **Cache**: output cache 60 s por slug + `Cache-Control: public, max-age=60`.
6. OpenAPI e cliente TS regenerados.

## Fora do escopo

- Tela pública, botão agendar e QR para o admin baixar: change `add-public-business-page-ui` (card próprio, depende desta).
- RF-BUS-02 (busca por distância/cidade) e RF-BUS-03 (aparecer na busca): opcionais (Pode), ficam para depois.

## Riscos

- Enumeração de slugs: mitigada pelo rate limit; dados expostos já são públicos por natureza (endereço/telefone da clínica).
- Cache de 60 s: mudança de unidade/serviço demora até 1 min para aparecer.
