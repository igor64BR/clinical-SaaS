## Why

D-96 change 2 de 4. `add-platform-admin-api` (#72, endurecida em #73 e #74) entregou orgs, suspensao, suporte, auditoria e visao geral em `/api/platform/*`. Sem tela, super admin so usa via curl. Org nova so nasce por seed na pratica.

## What Changes

- **Navegacao de plataforma:** destinos `organizacoes`, `plataforma`, `auditoria-plataforma` passam a `built`. `/me/context` nao lista permissao `platform.*` (so `accountKind`), entao o front decide por `accountKind = platform`; o servidor segue autorizando cada chamada (`organizations.read`, `audit.read`). Achado de API: `/me/context` listar permissao de plataforma vira card novo. Abas 360: Organizacoes, Painel, Auditoria. Home do super admin = `plataforma` (painel). Super admin sem org ativa SHALL passar pelo shell sem seletor de unidade/org e sem sino.
- **Painel (W-SUP-06 / D-SUP-03):** cards com orgs ativas, suspensas, usuarios ativos, consultas e pagamentos do mes (`GET overview`). So contagem. Atalho "Nova organizacao".
- **Organizacoes (W-SUP-01 / D-SUP-01):** lista paginada (20, rolagem infinita no 360, tabela no 1280), busca por nome/razao social/CNPJ/slug com debounce 300 ms, filtro segmentado Todas/Ativas/Suspensas, badge de status, contagem de unidades e usuarios. CNPJ mascarado `00.000.000/0000-00`.
- **Nova organizacao (W-SUP-02 / D-SUP-02):** form razao social, nome fantasia, CNPJ (mascara + digito verificador no cliente), slug (sugerido do nome, editavel, `a-z0-9-`), e-mail do primeiro admin. 409 mostra erro no campo (CNPJ ou slug em uso). Sucesso: tela de confirmacao com e-mail e validade do convite (72 h, data/hora pt-BR).
- **Detalhe da organizacao (W-SUP-03 / W-SUP-05):** dados cadastrais, status, datas, contagens. Acoes: Suspender (ativa) ou Reativar (suspensa), "Acesso de suporte", "Ver auditoria" (filtra auditoria pela org). Suspensa mostra banner com data.
- **Suspender / Reativar (W-SUP-04):** dialogo (bottom sheet 360, modal 1280) com motivo obrigatorio (min 10 chars) e texto de consequencia ("Ninguem da organizacao entra ate reativar. Dados ficam guardados."). Botao destrutivo so habilita com motivo valido.
- **Acesso de suporte (W-SUP-07 / W-SUP-08):** pede motivo (min 10), chama `POST support`, mostra banner com motivo e aviso "Acesso registrado na auditoria", unidades e equipe (nome, e-mail, papel). Resultado so em memoria: sair da tela descarta; voltar pede motivo de novo. Nunca paciente nem dado clinico (API ja garante).
- **Auditoria da plataforma (W-AUD-03 / D-SUP-04):** lista paginada mais nova primeiro: instante pt-BR, acao legivel (i18n por `action`), org (nome quando conhecida), resultado, motivo. Filtros: org, tipo, periodo (date-picker DS dd/mm/aaaa). Ator mostrado como id curto (API nao expoe nome; ver decisao 3).
- Estados em toda tela: skeleton, vazio, erro com tentar de novo. 403 leva a "sem permissao".
- Texto so em `pt-BR.json`. Cliente TS ja gerado (sem mudanca de API).
- Testes: Vitest (nav platform, mascara/validacao CNPJ, slug, dialogo de suspensao, suporte descarta ao sair, filtros auditoria) e E2E Playwright com `superadmin@` (criar org, suspender, reativar, suporte com motivo, auditoria mostra eventos) + equipe recebe "sem permissao" em `/app/organizacoes`. Prints 360/1280 claro/escuro.
- Seed: orgs de plataforma com nomes realistas (sem "E2E 123") para os prints.

## Decisoes para o Gate 1 (recomendadas)

1. Super admin entra direto no painel (`plataforma`), sem seletor de org.
2. Suporte nao persiste nada no cliente (sem cache/storage); cada abertura = motivo novo = evento novo na auditoria.
3. Ator na auditoria: id curto + "voce" quando for o proprio usuario. Nome do ator fica para change futura (exige view nova e revisao de grant).
4. Sem mudanca de API nesta change. Achado de API vira card novo.
5. Mobile: dialogos como bottom sheet; desktop: tabela + painel lateral de detalhe nao, detalhe em pagina propria (mais simples, mesma rota nos dois).

## Fora desta change

MFA TOTP do super admin, painel de falhas de integracao, exportar auditoria, editar dados da org, reenviar convite, LGPD do titular (changes 3 e 4).

## Capabilities

### New Capabilities

- `platform-admin-ui`: telas do super admin.

## Impact

RF-ORG-01, RF-ORG-04, RF-AUD-03, RF-AUD-04, RF-IND-08 (parcial). D-43, D-86, D-96. Depende de #72, #73, #74 (em main).

## Lacunas de API registradas (sem backend nesta change)

- **Lista de atores da plataforma**: `/api/platform/audit` aceita `actorUserId`, mas não existe endpoint que liste os super admins. O filtro de ator oferece "Você" e os atores já vistos na trilha carregada, identificados pelo id curto. Um endpoint de listagem de usuários de plataforma (id + nome) resolveria.
- **Total de organizações**: o painel deriva o total de `activeOrganizations + suspendedOrganizations`; não há campo próprio em `/api/platform/overview`.
- **Texto livre da auditoria**: o único campo livre é `reason`. A UI renderiza só os campos do contrato (`pickAuditItem`) e mascara CPF, e-mail, telefone e sequências longas de dígitos (`sanitizeFreeText`). Nomes próprios em texto livre não são detectáveis no front; a regra do backend (motivo sem dado de paciente) continua sendo a garantia primária.
