> Gate 1 aprovado.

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

## Decisoes do Gate 1

- Equipe ve paciente da org inteira (nao so da unidade).
- Nome em claro (RLS + cifra em repouso); busca por `ILIKE` sobre `search_name` (sem acento, minusculo) com indice GIN `gin_trgm_ops`. `pg_trgm` e `unaccent` instalados no schema `patients` pela migration (trusted extensions; migrator nao tem CREATE em `public`). Acento e removido no app (imutavel, indexavel).
- CPF e celular: AES-GCM (tenant como dado associado) + blind index HMAC-SHA256 com chave unica e `tenant_id` + campo no input. Chaves em `Patients:EncryptionKey` e `Patients:BlindIndexKey` (base64, 32 bytes).
- Responsavel legal obrigatorio no cadastro de menor; ultimo responsavel de menor nao sai. Conferir documento exige `patients.change-document`.
- Troca de CPF: so secretario e admin (`patients.change-document`), auditada em `audit.patient_changed_events` (id e nome do campo, sem valor).
- Fora: autocadastro/termos, convite de conta, convenio, job dos 18 anos. UI vai em `add-patients-ui`.
