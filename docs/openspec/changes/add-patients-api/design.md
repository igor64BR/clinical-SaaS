> RASCUNHO para Gate 1.

## Context

Modulos existentes: Identity, Organizations, Audit. Tenant no token (`tid`), unidade ativa (`uid`), permissao checada no banco por requisicao. RLS por `app.tenant_id`.

## Decisions

- Modulo `Patients` so referencia `.Contracts` de Identity/Organizations/Audit. Teste de arquitetura cobre.
- Cifra de campo: AES-GCM com chave por ambiente; blind index = HMAC-SHA256(chave_hmac, tenant_id || valor normalizado). CPF normalizado = 11 digitos; celular = E.164. Chave HMAC separada da chave de cifra. (?) chave derivada por tenant (HKDF) x chave unica com tenant no input.
- Nome por similaridade: coluna `search_name` (lower + unaccent) com indice GIN `gin_trgm_ops`. Nome nao e cifrado (?) — busca por similaridade exige texto claro; protecao fica na RLS + criptografia em repouso do servico.
- Responsavel: tabela `patients.guardianships` (tenant_id, patient_id, guardian_patient_id, status `pending_document|verified|ended`, verified_by/at). RLS igual. Encerramento aos 18 anos: (?) job nesta change ou na Agenda/Notificacoes.
- Menor = idade < 18 calculada no fuso da unidade ativa.
- Escopo de leitura (?): proposta = org inteira para equipe (cadastro e por org, D-05; prontuario e que limita por unidade, RN-23). Matriz diz "unid"; confirmar.
- Auditoria de escrita: reaproveita modulo Audit (evento `patient_changed` com id opaco e campos alterados por nome, sem valores).

## Risks / Trade-offs

- Nome em claro: risco aceito se Igor confirmar; alternativa (tokens trigram cifrados) e cara.
- Rotacao de chave HMAC exige reindexar: fica documentado, fora do MVP.
