> Aguardando Gate 1.

## Why

D-93: Prontuario+Odonto. D-96: fatia grande quebra em cascata. `add-medical-records-api` entregou nucleo (prontuario, anamnese, evolucao, adendo, `IEvolutionExtension`). Falta lado odonto: odontograma, procedimentos por dente/face, catalogo. Esta change = back-end odonto. Tela vem depois (`add-medical-records-ui`). Orcamento/aprovacao/pendentes (RF-ODO-06..08) ficam com Pagamentos.

## What Changes

- Modulo `Dentistry` (so template de anamnese hoje) ganha DbContext, schema `dentistry`, RLS ENABLE + FORCE em toda tabela, `tenant_id`, migration + bundle no `migrate`, `IDevSeeder`.
- Odontograma por paciente (prontuario RN-23), notacao FDI, denticao permanente (11-48) e decidua (51-85) (RF-ODO-01). Dente valido por denticao; face M, D, O/I, V, L/P por tipo de dente (RF-ODO-02).
- Odontograma append-only e versionado (RF-ODO-03): cada marcacao = linha nova (dente, face opcional, condicao, status planejado/realizado, data servidor, autor, unidade, `evolutionId`). Estado atual = ultima linha por dente/face. Estado em data passada = `GET ...?asOf=`. Nada de UPDATE/DELETE; GRANT so SELECT/INSERT. Remover condicao = linha nova de "sem condicao".
- Marcacao exige evolucao (D-11): vem na mesma chamada que cria a evolucao, via `IEvolutionExtension` do odonto (payload estruturado), ou aponta evolucao propria ja existente. Sem evolucao, sem marcacao.
- Legenda fixa de condicoes (catalogo em codigo, enum estavel; rotulo pt-BR fica na UI).
- Catalogo de procedimentos por unidade (RF-ODO-11): codigo, nome, preco padrao, `serviceId` opcional do catalogo de servicos agendaveis (duracao). Catalogo inicial padrao ao criar unidade odonto, editavel (admin da unidade). Catalogo nao e dado clinico.
- Procedimento por dente/face ligado a evolucao: planejado ou realizado, catalogo + quantidade. Realizado grava preco do catalogo no momento (snapshot). Sem baixa de pendente (RF-ODO-07 fora).
- Plano de tratamento (RF-ODO-05): itens por dente/face, quantidade, valor, ordem/etapa. Versionado: so autor adiciona versao dele; outro clinico cria nova versao. Ver Pontos a decidir.
- Leitura/escrita: mesmo escopo RN-23 do prontuario (clinico ativo na unidade ativa + consulta nao cancelada em unidade onde atua; escrita so clinico). Reusa a politica de `MedicalRecords`; Dentistry nao duplica regra.
- 403 auditado em `audit.access_denied_events` (recurso `odontogram`, `dental-procedure`, `treatment-plan`); toda leitura/escrita em `audit.clinical_access_events`. Sem dado clinico em log.
- Permissoes: `dentistry.odontogram.read/write`, `dentistry.plan.read/write` so clinico; `dentistry.catalog.read` clinico + secretario + admin; `dentistry.catalog.write` admin da unidade. Ver Pontos a decidir.
- Rotas (prefixo `/api/dentistry`): `GET /patients/{patientId}/odontogram?dentition=&asOf=`, `GET .../odontogram/history?tooth=`, `POST .../odontogram/marks`, `POST .../procedures`, `GET .../procedures`, `GET/POST .../treatment-plans`, `GET/POST/PUT /procedure-catalog`.
- Isolamento A x B em todo endpoint, matriz de papeis, append-only no banco. Seed: odontograma + 2 procedimentos no paciente seed; catalogo padrao. OpenAPI + cliente TS regenerados.
- Substitui no `Dentistry` a anamnese provisoria so quando P-05 fechar (follow-up, nao aqui).

## Pontos a decidir

1. **Plano de tratamento nesta change?** (a) fica aqui, simples (itens + versao); (b) sai para change propria. **Recomendo (a)**: plano e procedimento planejado usam mesmo modelo; separar duplica trabalho. Se estourar ~1500 linhas, corta plano (D-96).
2. **Modelo da marcacao.** (a) linha append-only por marcacao, estado por consulta; (b) snapshot JSONB do odontograma inteiro por evolucao. **Recomendo (a)**: `asOf` e historico por dente simples, diff barato, sem reescrever tudo.
3. **Como ligar a evolucao.** (a) marcacoes vao no payload de `IEvolutionExtension` na criacao da evolucao; (b) endpoint separado com `evolutionId`. **Recomendo ambos**: (a) caminho principal (atomico), (b) so para evolucao propria do mesmo dia. Simplifica: so (a) se (b) pesar.
4. **Marcacao errada.** (a) linha nova corrige, antiga fica; (b) adendo obrigatorio. **Recomendo (a)** com `reason` obrigatorio e so autor da marcacao original; outro clinico marca estado novo normal.
5. **Quem escreve catalogo.** (a) admin da unidade; (b) clinico. **Recomendo (a)**; clinico le. Secretario le (nome, preco) para agenda, sem dado clinico.
6. **Catalogo padrao.** Lista inicial de procedimentos/precos vem do P-05 ou de dentista parceiro? **Recomendo** semente provisoria marcada como tal, preco 0, admin ajusta; validar com dentista depois (como anamnese).
7. **Preco no procedimento.** (a) snapshot do catalogo na hora, editavel so no plano; (b) referencia viva. **Recomendo (a)**: preco do catalogo muda sem reescrever historico.
8. **Faces por dente.** Regra M/D/O/I/V/L/P por tipo (incisivo/canino usa I; posterior usa O; superior P, inferior L). **Recomendo** validar no dominio e rejeitar face invalida com 422.
9. **Dente ausente/extraido, implante.** Tratar como condicao do dente inteiro (sem face). **Recomendo** sim, legenda inicial: higido, carie, restauracao, coroa, endodontia, implante, ausente, extraido, fratura, selante.
10. **Denticao mista.** Paciente pode ter dentes 11-48 e 51-85 ao mesmo tempo. **Recomendo** permitir; `dentition` na leitura e so filtro.
11. **Permissao do admin ao catalogo vs RN clinico.** Catalogo nao e clinico, entao admin escreve sem violar RN-23. **Recomendo** manter assim; admin nunca le odontograma/plano.
12. **Registro CRO (RN-22).** Mesmo follow-up do prontuario: so papel clinico agora. **Recomendo** manter follow-up 6.1 de `add-medical-records-api`.

## Fora desta change

Telas e odontograma grafico, orcamento, aprovacao, procedimentos pendentes e baixa (RF-ODO-06..08, com Pagamentos), periograma (RF-ODO-09), anexos/radiografias, ICP-Brasil, anamnese definitiva (P-05), validacao de CRO.

## Capabilities

### New Capabilities

- `dentistry`: odontograma versionado, procedimentos por dente/face, catalogo, plano de tratamento.

### Modified Capabilities

- `identity-access`: permissoes `dentistry.*`.

## Impact

- Requisitos: RF-ODO-01..05, RF-ODO-10 (parte odonto), RF-ODO-11, RF-PRO-06..08 (reuso), RN-23, RN-22 (parcial).
- Decisoes: D-11, D-41, D-85, D-87, D-93, D-96.
- Codigo: `back-end/src/Modules/Dentistry/*`, `MedicalRecords.Contracts` (so consumo), `Identity.Contracts`, `openapi/clinical.json`, cliente TS.
