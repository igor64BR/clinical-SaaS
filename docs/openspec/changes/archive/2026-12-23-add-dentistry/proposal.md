> Aguardando Gate 1.

## Why

D-93: Prontuario + Odonto depois de Agenda. Nucleo PRO ja em `main` (`add-medical-records-api`, PR #40). Falta o modulo de especialidade: odontograma FDI com historico, catalogo de procedimentos, plano de tratamento. Fatia vertical (API + telas). Estimativa ~3000 linhas liquidas (back ~1700, telas ~1300) > 1500 (D-96): mesma change, 2 PRs em cascata: PR A back, PR B telas.

## What Changes

- Modulo `Dentistry` (esqueleto + template de anamnese) ganha DbContext, schema `dentistry`, RLS ENABLE + FORCE em toda tabela, migration + bundle no `migrate`.
- Odontograma (RF-ODO-01/02): notacao FDI, permanente 11-48 e decidua 51-85. Marcacao por dente e face (M, D, O/I, V, L/P) ou dente inteiro. Tipo `condition` (existente) ou `procedure` (`planned`/`done`). Legenda fixa no codigo (codigos estaveis, texto via i18n).
- Historico (RF-ODO-03): odontograma = lancamentos append-only. Lancamento clinico novo exige `evolutionId` do mesmo paciente e autor (contrato `IEvolutionDirectory` em `MedicalRecords.Contracts`). Correcao = lancamento `void` apontando o anterior, com motivo. Estado em data passada: `GET ...?at=`. Historico por dente.
- Catalogo de procedimentos por unidade (RF-ODO-11): codigo, nome, preco padrao, servico agendavel opcional (Catalog.Contracts). Catalogo padrao semeado na unidade odonto. Admin gerencia via API; tela de gestao fica fora.
- Plano de tratamento (RF-ODO-05): versoes; itens com procedimento, dente/faces opcionais, quantidade, valor unitario (copia do preco, editavel), etapa e ordem. So o autor altera a versao em rascunho; outro clinico cria nova versao a partir da atual. Versao anterior fica legivel. Item `done` quando lancamento `procedure/done` do odontograma referencia o item.
- Vinculo com prontuario: mesmo escopo RN-23 do prontuario. `MedicalRecordAccess` vira contrato `IClinicalScopeGuard` em `MedicalRecords.Contracts` (autoriza, 404/403, auditoria). Dentistry reusa; nucleo continua sem referenciar `Dentistry`.
- 403 auditado igual ao prontuario: `audit.access_denied_events` + `audit.clinical_access_events` com recurso `odontogram` ou `treatment-plan`, paciente opaco, sem conteudo. Toda leitura/escrita clinica gera evento de acesso.
- Permissoes: `dentistry.read`, `dentistry.write` so clinico. `dentistry.catalog.manage` so admin da unidade. Leitura do catalogo: clinico e admin. Secretario, super admin, paciente: nada clinico.
- Telas (PR B, 360 primeiro): aba Odonto na ficha do paciente (so clinico). Odontograma grafico por quadrante + lista acessivel equivalente (RF-ODO-04), alterna denticao, seletor "ver em data". Folha do dente: faces, condicao/procedimento, historico do dente. Plano de tratamento: versoes, etapas, itens, total, criar nova versao.
- Isolamento A x B em todo endpoint; matriz de papeis; seed com odontograma e plano do paciente seed. OpenAPI + cliente TS regenerados. 1 jornada E2E (D-94).

## Fora desta change

Orcamento, aprovacao, pendentes, visao do secretario (RF-ODO-06..08, junto de Pagamentos E5.6). Periograma (RF-ODO-09). Tela de gestao do catalogo. Telas de anamnese/evolucao do prontuario (`add-medical-records-ui`; aqui so a folha minima de evolucao necessaria para lancar no odontograma). Validacao de CRO (follow-up RN-22).

## Capabilities

### New Capabilities

- `dentistry`: odontograma, historico, catalogo de procedimentos, plano de tratamento, auditoria.
- `dentistry-ui`: telas do odontograma e do plano.

### Modified Capabilities

- `identity-access`: permissoes `dentistry.*`.

## Impact

- Requisitos: RF-ODO-01..05, RF-ODO-10 (mapa anatomico), RF-ODO-11, RF-PRO-07/08 (odonto), RN-22 (parcial), RN-23, RNF-TEN-03.
- Decisoes: D-41, D-85, D-87, D-93, D-94, D-96, D-98.
- Back: `Clinical.Dentistry`, `MedicalRecords.Contracts` (guard + `IEvolutionDirectory`), `Catalog.Contracts` (leitura de servico), DevSeed.
- Front: `pages/patients` (aba Odonto), `pages/dentistry`, i18n pt-BR.
