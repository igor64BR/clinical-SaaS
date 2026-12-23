## Contexto

Nucleo `MedicalRecords` nao conhece `Dentistry`. Odonto pluga por contratos (`IEvolutionExtension`, `IAnamnesisTemplate`). Arquitetura testada por `ArchitectureTests`.

## Modelo (schema `dentistry`, todas com `tenant_id` + RLS)

- `odontogram_marks`: id, tenant_id, patient_id, tooth (FDI), face (null = dente inteiro), condition, status (planned|done), evolution_id, author_id, unit_id, reason (null), created_at. Append-only.
- `procedure_catalog`: id, tenant_id, unit_id, code, name, default_price, service_id (null), active. Editavel (UPDATE ok; sem dado clinico).
- `dental_procedures`: id, patient_id, tooth, face, catalog_id, quantity, unit_price (snapshot), status, evolution_id, author_id, unit_id, created_at. Append-only.
- `treatment_plans` + `treatment_plan_items`: versao por paciente, autor, itens com ordem/etapa. Append-only; nova versao nunca apaga anterior.

## Escopo e auditoria

Porta `IClinicalScopePolicy` reusada do `MedicalRecords.Contracts` (extrair se hoje interna). Dentistry chama; nao copia regra RN-23. 403 e evento clinico gravados como no prontuario.

## Estado em data passada

`asOf`: por (tooth, face) pega ultima marca com `created_at <= asOf`. Indice `(tenant_id, patient_id, tooth, face, created_at desc)`.

## Riscos

- Tamanho: se passar ~1500 linhas, plano sai (ponto 1).
- Evolucao + marcas atomicas: mesma transacao do `IEvolutionExtension`; falha de marca desfaz evolucao.
