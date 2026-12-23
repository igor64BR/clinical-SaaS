> Aguardando Gate 1.

## Why

D-93: Prontuario + Odonto depois de Agenda. Back do nucleo PRO ja em main (`add-medical-records-api`, PR #40). Falta clinico usar: sem tela, prontuario nao existe para usuario. Card E5.5 exige tambem 403 com paciente alvo, acao e IP/origem; trilha atual grava paciente so na trilha clinica e nao grava IP. Esta change fecha a fatia vertical do nucleo PRO: delta de back pequeno + telas.

Cascata E5.5 (ajuste a ordem aprovada): `add-medical-records-api` (feito) -> `add-dentistry-api` (Gate 1 aberto) -> **`add-medical-records-ui` (esta, nucleo PRO)** -> `add-dentistry-ui` (odontograma, plano). Odontograma sai desta change: depende de `add-dentistry-api` e estoura D-96 junto.

## What Changes

Back (PR A):

- 403 do prontuario completo (RF-PRO-07, RF-AUD-01): `audit.access_denied_events` ganha `patient_id` (opaco, nulo fora do prontuario), `action` (`read`/`write`/`addendum`), `resource`, `client_ip` e `user_agent` (truncado 256). Gravado tambem quando a negacao vem da policy de permissao (secretario/admin sem `medical-records.*`): filtro de endpoint do grupo `/api/medical-records` le `patientId` da rota. Um ponto so, sem gravar endpoint a endpoint.
- Trilha imutavel: GRANT so SELECT/INSERT ja vale; teste novo prova UPDATE/DELETE negado para `clinical_app` em `access_denied_events` e `clinical_access_events`. Usuario nenhum tem rota de escrita/remocao na auditoria.
- `EvolutionResponse`/`AddendumResponse` ganham `authorName` (via contrato de Identity/Organization, sem dado clinico extra). UI precisa mostrar autor.
- `GET /api/medical-records/{patientId}/evolutions?page&pageSize` (lista paginada isolada) e `GET .../evolutions/{evolutionId}` (detalhe com adendos, deep link). Leitura auditada.
- OpenAPI + cliente TS regenerados. Isolamento A x B e matriz de papeis nas rotas novas.

Front (PR B):

- `MedicalRecordsService` (signals) sobre cliente gerado.
- Acesso: botao "Prontuario" na ficha do paciente e no detalhe da consulta so com `medical-records.read` no contexto. Rota direta sem permissao -> tela "Sem acesso" (403 ja auditado no back). UI nunca mostra link a quem nao pode (UC-07).
- Tela prontuario `/app/pacientes/:id/prontuario`: cabecalho do paciente, alertas no topo (RF-PRO-03), resumo da anamnese atual, lista de evolucoes (mais nova primeiro, paginada, autor, unidade, data/hora no fuso da unidade). Vazio: "Nenhum registro clinico ainda" + acoes.
- Detalhe da evolucao `/app/pacientes/:id/prontuario/evolucoes/:evolutionId`: texto, autor, consulta vinculada, adendos em ordem.
- Nova evolucao: texto obrigatorio, consulta do dia opcional (pre-selecionada quando vem da agenda). Sem rascunho no servidor; aviso ao sair com texto nao salvo.
- "Editar" = adendo (D-11/D-12): so autor ve acao "Adicionar adendo"; motivo + texto obrigatorios. Evolucao original nunca muda.
- Anamnese: formulario gerado do template (`/templates/anamnesis`), salvar cria nova versao; selo "provisoria" quando template `isProvisional` (P-05); historico de versoes.
- 360 px primeiro, i18n pt-BR, a11y, claro/escuro. E2E Playwright sem mock.

## Fora desta change

Odontograma e plano (`add-dentistry-ui`), anexos RF-PRO-11 (Pode; exige storage Azure Blob + antivirus, change propria), receita/atestado, ICP-Brasil (RNF-REG-03), log visto pelo paciente (RF-PAC-15), tela de auditoria para admin, CRO ativo (follow-up RN-22), modelos de evolucao, rascunho offline.

## Capabilities

### New Capabilities

- `medical-records-ui`: telas do prontuario, evolucao, adendo, anamnese.

### Modified Capabilities

- `medical-records`: 403 completo com paciente/acao/origem, autor nas respostas, rotas de evolucao.
- `app-shell`: acesso ao prontuario a partir de paciente e consulta.

## Impact

- Requisitos: RF-PRO-01..08, RF-AUD-01, RN-23, UC-05, UC-07, RNF-REG-01 (identificacao do profissional na tela).
- Decisoes: D-11, D-12, D-41, D-85, D-93, D-96.
- Estimativa (D-96): back ~350 linhas (migration ~80, filtro/recorder ~90, rotas ~80, testes ~100) + front ~1500 (servico/rotas ~180, prontuario ~380, evolucao detalhe+form+adendo ~420, anamnese ~300, i18n ~60, testes unit ~160) + e2e ~250. Total ~2100 > 1500: dois PRs, A back e B telas.
