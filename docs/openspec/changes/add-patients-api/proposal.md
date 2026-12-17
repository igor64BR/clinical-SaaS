> RASCUNHO para Gate 1. Escopo e decisoes abertas marcados com (?) dependem do grill-me.

## Why

D-93: depois de IAM+ORG vem Pacientes. Agenda, prontuario e financeiro precisam de paciente cadastrado. Fatia passa de ~1500 linhas (cadastro + busca cifrada + responsavel + telas), entao quebra em duas changes em cascata (D-96): esta entrega back-end e contrato; `add-patients-ui` entrega busca, ficha, cadastro e Playwright.

## What Changes

- Modulo novo `Patients` (`Clinical.Patients` + `.Contracts`), schema `patients`, DbContext proprio. Paciente por tenant (D-05): mesmo humano em duas orgs = dois cadastros.
- Tabela `patients.patients` com `tenant_id`, RLS ENABLE + FORCE, policy `tenant_isolation`. Campos: nome civil, nome social (opcional), CPF, data de nascimento, e-mail, celular, endereco opcional, `user_id` opcional (conta vinculada), unidade de origem, `created_at/by`, `updated_at/by`.
- CPF e celular cifrados no campo (RNF-SEG-02) + blind index HMAC por tenant (RNF-SEG-10). Chave em configuracao (Key Vault na Azure; user-secrets/compose em dev). (?) modelo de chave.
- CPF unico por organizacao via indice unico no blind index (RF-PAC-09). Duplicado -> 409 ProblemDetails sem eco do CPF.
- Equipe (secretario, clinico, admin) cadastra, le e edita paciente (RF-PAC-02, matriz linha 73). Escopo de leitura: (?) org inteira x unidade.
- Busca em um campo (RF-PAC-08): CPF e celular por igualdade no blind index; nome por similaridade (`pg_trgm` via migration, `unaccent`). Paginada, ate 20 itens.
- Responsavel legal (RF-PAC-03, RN-37, D-45): vinculo paciente -> responsavel (outro paciente da mesma org). Obrigatorio para menor de 18 anos no cadastro pela equipe. Vinculo marcado `pending_document` ate secretario conferir documento.
- Troca de CPF so pela equipe, auditada (RF-PAC-04).
- Auditoria de escrita de cadastro em `audit` (quem, quando, unidade, paciente por id opaco), sem dado pessoal no log (RNF-SEG-08).
- Permissoes novas no catalogo: `patients.read`, `patients.write`, `patients.change-document`; mapa papel -> permissao atualizado. Todo endpoint com `.RequirePermission`.
- Endpoints: `GET /patients?q=`, `GET /patients/{id}`, `POST /patients`, `PUT /patients/{id}`, `PUT /patients/{id}/document`, `POST|DELETE /patients/{id}/guardians`, `POST /patients/{id}/guardians/{gid}/verify`.
- Teste de isolamento A x B em todo endpoint (D-89). Seed de dev com pacientes em 2 orgs, incluindo menor com responsavel.
- OpenAPI e cliente TS regenerados (D-85).

## Fora desta change

- Autocadastro pela pagina publica e aceite de termos (RF-PAC-01, RF-PAC-10, RF-PAC-17): (?) aqui ou change propria junto da pagina publica.
- Convite para ativar conta (RF-PAC-02 parte convite): depende de e-mail (E5.7). (?)
- Convenios (RF-PAC-05/06), cartoes (RF-PAC-07, E5.6), exportacao/exclusao LGPD (RF-PAC-11/12, E5.8), historico (RF-PAC-13, E5.4), acesso de suporte do super admin (RF-AUD-04, E5.8).
- Acoes Ligar/WhatsApp (RF-PAC-18): so front, vai em `add-patients-ui`.

## Capabilities

### New Capabilities

- `patient-registry`: cadastro, busca, unicidade de CPF, responsavel legal, auditoria de escrita.

### Modified Capabilities

- `identity-access`: catalogo de permissoes ganha `patients.*`.

## Impact

- Requisitos: RF-PAC-02 (sem convite), RF-PAC-03, RF-PAC-04 (troca de CPF), RF-PAC-08, RF-PAC-09, RN-37, RNF-SEG-02 (CPF), RNF-SEG-08, RNF-SEG-10, RNF-TEN-02.
- Decisoes: D-05, D-45, D-85, D-89, D-93, D-96.
- Dependencias novas: nenhuma prevista (HMAC/AES do .NET). Extensoes Postgres `pg_trgm` e `unaccent` via migration.
