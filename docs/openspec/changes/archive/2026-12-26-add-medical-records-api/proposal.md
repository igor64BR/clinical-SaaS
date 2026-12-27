> Aguardando Gate 1.

## Why

D-93: depois de Agenda vem Prontuario + Odonto. Fatia inteira (anamnese, evolucao, adendo, alertas, odontograma, plano, orcamento, telas) passa muito de ~1500 linhas. Quebra em cascata (D-96), uma change por vez:

1. `add-medical-records-api` (esta): back do nucleo PRO + ponto de extensao.
2. `add-dentistry-api`: odontograma FDI com historico, catalogo de procedimentos, plano de tratamento versionado (RF-ODO-01..05, 10, 11).
3. `add-medical-records-ui`: telas prontuario + odontograma (grafico e lista acessivel), 360 primeiro.
4. Orcamento/aprovacao/pendentes (RF-ODO-06..08) em change propria depois, junto de Pagamentos (E5.6).

## What Changes

- Modulo `MedicalRecords` (esqueleto existe) ganha DbContext, schema `medical_records`, RLS ENABLE + FORCE em toda tabela, migration + bundle no `migrate`.
- Prontuario unico por paciente por org (RN-23), criado sob demanda no primeiro registro (cadastro simples nao exige, RF-PRO-01).
- Anamnese versionada (RF-PRO-01/02): formulario definido pela especialidade (`IAnamnesisTemplate` em `MedicalRecords.Contracts`); respostas JSONB validadas pelo template. Nova versao nunca apaga anterior.
- Alertas clinicos (RF-PRO-03): derivados de campos marcados como alerta no template (alergias, condicoes criticas) + texto livre; retornados no topo do `GET` do prontuario.
- Evolucao append-only (RF-PRO-04/05): texto, consulta opcional (`appointmentId`, mesma unidade), autor, unidade, data/hora servidor; payload de especialidade via `IEvolutionExtension` (Contracts). Correcao so por adendo do autor com motivo (D-11/D-12). Sem UPDATE/DELETE: GRANT so SELECT/INSERT para `clinical_app` nas tabelas de registro.
- Escopo de leitura (RN-23, RF-PRO-06): papel clinico ativo na unidade ativa E paciente tem ou teve consulta nao cancelada em unidade onde o clinico atua. Novo `IAppointmentDirectory.HasAppointmentInUnits` em `Scheduling.Contracts`.
- Escrita (RN-22): so clinico com registro profissional ativo. Recomendacao: usar campo de registro existente no membro clinico se houver; senao exigir papel clinico e deixar validacao de CRO para change de Organizacao (registrar como follow-up).
- 403 auditado (RF-PRO-07): fora do escopo -> 403 em `audit.access_denied_events` com recurso `medical-record` e id opaco do paciente, sem conteudo.
- Auditoria de acesso (RF-PRO-08): toda leitura/escrita grava `audit.clinical_access_events` (quem, quando, unidade, paciente opaco, recurso, acao). Tabela append-only, retencao 20 anos (RF-AUD-05) so documentada.
- Retencao (RF-PRO-09): sem rota de exclusao; DELETE revogado.
- Permissoes: `medical-records.read`, `medical-records.write` so clinico. Secretario/admin/super admin/paciente nenhuma.
- Rotas: `GET /api/medical-records/{patientId}` (cabecalho, alertas, anamnese atual, evolucoes paginadas), `GET .../anamnesis/versions`, `POST .../anamnesis`, `POST .../evolutions`, `POST .../evolutions/{id}/addenda`, `GET /api/medical-records/templates/anamnesis` (template da especialidade da unidade).
- Odonto registra template de anamnese odontologica padrao (P-05 ainda aberto: versao provisoria marcada como tal) em `Dentistry` sem o nucleo referenciar `Dentistry`.
- Isolamento A x B em todo endpoint; matriz de papeis (secretario/admin/superadmin/clinico fora de escopo -> 403 auditado). Seed: prontuario do paciente seed com anamnese e 2 evolucoes. OpenAPI + cliente TS regenerados.

## Fora desta change

Odontograma, plano, catalogo de procedimentos (`add-dentistry-api`), telas, orcamento, anexos (RF-PRO-11), receita/atestado PDF (RF-PRO-10), ICP-Brasil, modelos de evolucao, leitura com consentimento (RF-PRO-14), log visto pelo paciente (RF-PAC-15).

## Capabilities

### New Capabilities

- `medical-records`: prontuario, anamnese, alertas, evolucao, adendo, auditoria clinica.

### Modified Capabilities

- `identity-access`: `medical-records.read/write`.
- `scheduling`: contrato `IAppointmentDirectory`.

## Impact

- Requisitos: RF-PRO-01..09, RF-ODO-10 (parte anamnese/evolucao), RF-AUD-01 (parcial), RN-20, RN-22 (parcial), RN-23, RNF-REG-01 (parcial).
- Decisoes: D-11, D-12, D-41, D-85, D-87, D-93, D-96.
