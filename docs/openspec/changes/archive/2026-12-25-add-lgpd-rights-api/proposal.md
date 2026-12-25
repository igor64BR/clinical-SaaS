## Why

D-29 e D-44 aceitas, nada entregue. Hoje: sem aceite de termos, sem exportacao, sem pedido de exclusao, sem anonimizacao, titular nao ve quem leu prontuario. `Patient.UserId` existe mas nunca e preenchido (vinculo conta-paciente veio "para change de convite", nao entregue). Change 3 de 4 da quebra D-96 (`add-platform-admin-api` -> `-ui` -> esta -> `add-lgpd-rights-ui`).

## What Changes

- **Vinculo minimo conta-paciente:** `Patient.UserId` passa a valer. Fonte so confiavel: secretario vincula na ficha a conta que tem o mesmo e-mail verificado (`POST /api/patients/{id}/account-link`), auditado. Seed vincula `paciente@`. Convite/QR e pre-preenchimento (RF-PAC-17) ficam fora.
- **Aceite versionado (D-29, RNF-LGPD-02):** tabela `patients.consents` (tenant, paciente, documento `terms|privacy`, versao, finalidade/base legal, instante, canal `app|desk`, quem registrou). Versao vigente em config (`Privacy:TermsVersion`, `Privacy:PolicyVersion`). `GET/POST /api/me/privacy/consents`. Sem aceite da versao vigente: `GET /api/me/privacy` devolve `consentRequired=true` (front bloqueia uso, change 4). Append-only.
- **Pedidos do titular (RF-PAC-11/12, UC-11):** tabela `patients.data_subject_requests` (tenant, paciente, tipo `export|erasure|correction`, status `open|done|rejected`, aberto em, prazo = +15 dias, resolvido em/por, resposta, base legal). Abre: proprio titular (`POST /api/me/privacy/requests`) ou secretario/admin no balcao (`POST /api/patients/{id}/privacy-requests`). Lista/resolve: secretario/admin (`GET /api/privacy-requests?status=`, `POST .../{id}/resolve|reject`). Responsavel legal (RN-37) age pelo menor vinculado.
- **Exportacao (RF-PAC-11, D-44):** gerada pelo sistema, sem leitura humana nao clinica. Pedido `export` gera arquivo JSON (cadastro, convenios, consultas, pagamentos, prontuario integral incl. odontograma/plano) via contratos de cada modulo; guarda cifrado em `patients.data_exports` (expira 7 dias). Download so pelo titular (`GET /api/me/privacy/exports/{id}`). Equipe ve status, nunca conteudo. Pedido e download auditados. PDF: fora (card proprio, exige lib QuestPDF = decisao de dependencia).
- **Correcao:** pedido `correction` com texto do titular; secretario corrige pela ficha existente (ja auditada) e resolve com resposta. Sem endpoint novo de edicao.
- **Eliminacao (RF-PAC-12, RN-20):** admin resolve pedido `erasure` = anonimiza cadastro (nome -> "Titular anonimizado <codigo>", CPF/celular/e-mail/endereco/nome social apagados, indices cegos zerados, convenios e responsaveis removidos, conta desvinculada), cancela consultas futuras, preserva prontuario, pagamentos (obrigacao fiscal) e trilhas. Resposta com base legal (art. 16 I LGPD + guarda 20 anos) registrada. Irreversivel; exige confirmacao (`confirm=true`).
- **Registro de acessos visivel:** `GET /api/me/privacy/access-log` paginado: quando, unidade, papel e nome do profissional que leu/escreveu dado clinico do titular (de `audit.clinical_access_events`), mais acessos ao cadastro (`patient_changed_events`). Sem dado clinico no item.
- **Permissoes:** `privacy-requests.manage` (secretario, admin), `privacy.erase` (so admin). Endpoints `/api/me/privacy/*` exigem conta com paciente vinculado na org ativa (policy `privacy.self`). Clinico nao ganha nada novo; super admin nada.
- Tabelas novas com `tenant_id`, RLS ENABLE+FORCE, `tenant_isolation`. Teste A x B em todo endpoint. OpenAPI + cliente TS.

## Fora desta change

Telas (change 4 `add-lgpd-rights-ui`); PDF da exportacao; convite/QR e RF-PAC-17; consentimento cross-unidade (RF-PRO-14, Poderia); DPO/pagina publica, RIPD, inventario (RNF-LGPD-03..07, docs/juridico P-02); job de retencao 20 anos.

## Decisoes para o Gate 1 (recomendadas)

1. Quebra em API (esta) e telas (change 4).
2. Vinculo conta-paciente so por secretario com e-mail igual, auditado. Alternativa rejeitada: auto-vinculo por e-mail (risco de homonimo/e-mail reaproveitado).
3. Exportacao so JSON agora; PDF em card proprio com QuestPDF.
4. Arquivo de exportacao cifrado, 7 dias, download so pelo titular; equipe nunca abre.
5. Eliminacao executada so por admin; pagamentos preservados (fiscal) com nome anonimizado.
6. Log de acesso mostra nome do profissional (transparencia art. 9), nao so papel.

## Capabilities

### New Capabilities

- `patient-privacy`: consentimento, pedidos do titular, exportacao, anonimizacao, log de acesso.

### Modified Capabilities

- `identity-access`: permissoes `privacy-requests.manage`, `privacy.erase`, policy `privacy.self`.

## Impact

RF-PAC-11, RF-PAC-12, RN-20, RN-37, RNF-LGPD-02, UC-11. D-11, D-29, D-44, D-96. Modulos Patients, Audit, Identity; contratos de leitura em Scheduling, Payments, MedicalRecords, Dentistry.
