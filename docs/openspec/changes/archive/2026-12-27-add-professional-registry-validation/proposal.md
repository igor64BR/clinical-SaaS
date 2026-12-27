## Why

RF-IAM-14 + RN-22: so clinico com registro profissional (CRO/UF) ativo escreve no prontuario. Hoje papel clinico basta. Follow-up deixado por `add-medical-records-api`.

## What Changes

- Tabela `identity.professional_registries` (RLS ENABLE + FORCE). Um registro por (tenant, clinico). Status `pending|active|inactive`.
- Rotas admin `/api/professional-registries`: listar clinicos da unidade com status, registrar/editar CRO+UF, validar, inativar.
- Permissao `professional-registries.manage`, so admin da unidade.
- Contrato `IProfessionalRegistryGate` em `Identity.Contracts`. Toda rota de ESCRITA clinica (MedicalRecords + Dentistry) sem registro ativo -> 403 `professional_registry_inactive`, auditado em `audit.access_denied_events`. Leitura inalterada.
- Seed: clinico e multipapel ativos; clinicos extra pendente e inativo.
- Front: lista "Equipe" + ficha do membro com secao "Registro profissional" (admin); alerta no front clinico ao receber o 403.

## Fora desta change

Consulta ao conselho (CFO), upload de documento, vencimento do registro.

## Capabilities

### Modified Capabilities

- `identity-access`: registro profissional e permissao.
- `medical-records`, `dentistry`: escrita exige registro ativo.
