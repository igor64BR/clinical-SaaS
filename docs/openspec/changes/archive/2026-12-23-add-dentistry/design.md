## Contexto

Nucleo PRO em `main`: `MedicalRecordAccess` (escopo RN-23, 403 duplo auditado), evolucao append-only, `audit.clinical_access_events`. Dentistry so pode referenciar `.Contracts` de outros modulos.

## Decisoes

### D1. Guard de escopo como contrato

`IClinicalScopeGuard.AuthorizeAsync(http, patientId, permission, resource, ct)` em `MedicalRecords.Contracts`. Implementacao = `MedicalRecordAccess` atual, com `resource` parametro. Assinatura final: `AuthorizeAsync(patientId, resource, ct)` (permissao ja vem da policy do endpoint; usuario vem de `ICurrentUser`) e `DenyAsync(patientId, resource, ct)` para 403 decidido pela rota (autor). `DeniedResponseAuditFilter` passa a ser publico em `MedicalRecords.Contracts` e e reusado. Prontuario e Odonto usam o mesmo caminho: mesma regra, mesma auditoria. Evita duplicar regra LGPD.

### D2. Odontograma como livro de lancamentos

Tabela `odontogram_entries` (append-only, GRANT SELECT/INSERT). Campos: `id, tenant_id, unit_id, patient_id, tooth (smallint FDI), faces (text[] subset M,D,O,V,L; vazio = dente inteiro), kind (condition|procedure), code, status (null|planned|done), procedure_id?, plan_item_id?, evolution_id, author_id, recorded_at, voids_entry_id?, void_reason?`.
Estado atual/em data = dobra dos lancamentos ate `at`, removendo anulados. Sem tabela de estado materializado no MVP (volume por paciente pequeno; indice `(tenant_id, patient_id, recorded_at)`).
Lancamento `voids_entry_id` so do autor do original (como adendo).

### D3. Codigos fixos

Condicoes: `caries, restoration, missing, crown, root-canal, implant, fracture, sealant, prosthesis, extraction-indicated`. Procedimento usa `procedure_id` do catalogo + `code` do catalogo. Validacao: dente FDI valido; face valida para o dente (O em posteriores, I em anteriores: armazenado `O`, rotulo muda no front); `missing`/`implant`/`extraction-indicated` sem face.

### D4. Vinculo com evolucao

Lancamento exige `evolutionId`. `IEvolutionDirectory.BelongsToAsync(tenant, evolutionId, patientId, authorId)` em `MedicalRecords.Contracts`. Front: salvar alteracoes abre folha de evolucao (texto curto obrigatorio), cria evolucao via API do prontuario e em seguida envia o lote. Lote unico por chamada: `POST /api/dentistry/patients/{id}/odontogram/entries` com `evolutionId` + itens; transacional.
Planejado (`procedure/planned`) vem do plano, nao do odontograma direto: odontograma mostra itens do plano ativo como planejados (projecao, sem lancamento).

### D5. Plano versionado

`treatment_plans (id, tenant_id, unit_id, patient_id, version, status draft|active|superseded, author_id, created_at, based_on_id?)` + `treatment_plan_items (id, plan_id, tenant_id, procedure_id, tooth?, faces[], quantity, unit_price numeric(12,2), stage smallint, position smallint, status pending|done, done_entry_id?)`.
Autor edita rascunho; `activate` congela; ativa anterior vira `superseded`. Outro clinico: `POST .../treatment-plans` com `basedOn` copia itens para novo rascunho. Itens de versao ativa nao mudam, exceto `status` -> `done` pelo lancamento realizado (mesma transacao). Um rascunho por paciente por vez.

### D6. Catalogo

`procedures (id, tenant_id, unit_id, code, name, default_price, service_id?, active)`. Unico `(tenant_id, unit_id, code)`. Seeder padrao ao criar unidade odonto + DevSeed. Desativar, nunca apagar (plano referencia).

### D7. Contrato de API

| Metodo   | Rota                                                                                                                  | Permissao                                  |
| -------- | --------------------------------------------------------------------------------------------------------------------- | ------------------------------------------ |
| GET      | `/api/dentistry/patients/{patientId}/odontogram?at=&dentition=`                                                       | dentistry.read                             |
| GET      | `/api/dentistry/patients/{patientId}/odontogram/teeth/{tooth}/history`                                                | dentistry.read                             |
| POST     | `/api/dentistry/patients/{patientId}/odontogram/entries`                                                              | dentistry.write                            |
| POST     | `/api/dentistry/patients/{patientId}/odontogram/entries/{entryId}/void`                                               | dentistry.write                            |
| GET      | `/api/dentistry/patients/{patientId}/treatment-plans` (versoes)                                                       | dentistry.read                             |
| GET      | `/api/dentistry/patients/{patientId}/treatment-plans/{planId}`                                                        | dentistry.read                             |
| POST     | `/api/dentistry/patients/{patientId}/treatment-plans` (`basedOn?`)                                                    | dentistry.write                            |
| PUT      | `/api/dentistry/patients/{patientId}/treatment-plans/{planId}/items` (substitui itens do rascunho, `If-Match` versao) | dentistry.write                            |
| POST     | `/api/dentistry/patients/{patientId}/treatment-plans/{planId}/activate`                                               | dentistry.write                            |
| GET      | `/api/dentistry/procedures?includeInactive=`                                                                          | dentistry.read ou dentistry.catalog.manage |
| POST/PUT | `/api/dentistry/procedures[/{id}]`                                                                                    | dentistry.catalog.manage                   |
| GET      | `/api/dentistry/legend` (codigos de condicao, faces)                                                                  | dentistry.read                             |

Erros: 400 validacao (ProblemDetails com campo), 404 paciente/recurso de outro tenant, 403 auditado fora de escopo, 409 rascunho concorrente/versao desatualizada.

### D8. Front

`pages/dentistry`: `odontogram.page` (SVG proprio por quadrante; 360: 2 arcadas em linhas roláveis horizontais com dente >= 44 px de toque; >= 992: arcadas completas), `tooth-sheet` (ion-modal folha), `odontogram-list` (tabela `data-table`, alternativa RF-ODO-04), `treatment-plan.page`. Cor so com texto/icone (D-98): condicao = simbolo + cor de status. Aba "Odonto" na ficha do paciente aparece so com `dentistry.read`.

## Riscos

- Dobra de lancamentos com muitos registros: indice + limite; materializar depois se medir lento.
- P-05/legenda clinica sem validacao de dentista: codigos provisorios marcados, troca por nova change.
