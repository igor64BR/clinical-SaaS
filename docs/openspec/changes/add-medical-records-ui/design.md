## Context

Ja em main: rotas `GET /api/medical-records/{patientId}` (cabecalho, alertas, anamnese atual, evolucoes paginadas), `GET .../anamnesis/versions`, `POST .../anamnesis`, `POST .../evolutions`, `POST .../evolutions/{id}/addenda`, `GET /templates/anamnesis`. `MedicalRecordAccess.DenyAsync` grava 403 de escopo RN-23 em `audit.access_denied_events` (sem paciente) e em `audit.clinical_access_events` (paciente opaco, acao `denied`). 403 da policy de permissao (secretario) hoje so grava na trilha generica, sem paciente. Nenhuma trilha guarda IP/origem.

## Entidades (recap + delta)

| Entidade                           | Campos                                                                                                                  | Mutabilidade |
| ---------------------------------- | ----------------------------------------------------------------------------------------------------------------------- | ------------ |
| MedicalRecord                      | id, tenant_id, patient_id (unico por org), created_at                                                                   | insert       |
| AnamnesisVersion                   | id, tenant_id, record_id, version, template_key/version, answers jsonb, alert_note, author_user_id, unit_id, created_at | append-only  |
| Evolution                          | id, tenant_id, record_id, text, appointment_id?, specialty_payload jsonb?, author_user_id, unit_id, created_at          | append-only  |
| Addendum                           | id, tenant_id, evolution_id, reason, text, author_user_id (= autor da evolucao), unit_id, created_at                    | append-only  |
| audit.clinical_access_events       | tenant_id, user_id, unit_id, patient_id, resource, action, occurred_at                                                  | append-only  |
| audit.access_denied_events (delta) | + patient_id?, resource?, action?, client_ip?, user_agent?                                                              | append-only  |

Assinatura: sem ICP-Brasil no MVP (RNF-REG-03 Pode). "Assinado" = gravado: todo registro clinico e imutavel desde o INSERT; integridade por GRANT (so SELECT/INSERT) + sem rota de UPDATE/DELETE. Timestamps sempre do servidor (UTC), exibidos no fuso da unidade.

## Matriz de permissoes

| Papel                      | Ler prontuario                     | Escrever evolucao/anamnese | Adendo                 | Ver botao                                                           | 403 auditado |
| -------------------------- | ---------------------------------- | -------------------------- | ---------------------- | ------------------------------------------------------------------- | ------------ |
| Clinico em escopo (RN-23)  | sim                                | sim                        | so do proprio registro | sim                                                                 | -            |
| Clinico fora de escopo     | nao                                | nao                        | nao                    | botao aparece (nao da para saber escopo sem consulta); abrir -> 403 | sim          |
| Secretario                 | nao                                | nao                        | nao                    | nao                                                                 | sim          |
| Admin da unidade/org       | nao                                | nao                        | nao                    | nao                                                                 | sim          |
| Super admin                | nao                                | nao                        | nao                    | nao                                                                 | sim          |
| Paciente                   | nao (RF-PAC-15/D-13 fora)          | nao                        | nao                    | nao                                                                 | sim          |
| Multipapel (clinico+admin) | segue papel ativo da unidade ativa | idem                       | idem                   | idem                                                                | idem         |

## Decisoes

- 403 em um ponto: endpoint filter no `MapGroup("/api/medical-records")` captura resultado 403 (policy ou escopo), le `patientId` da rota e chama `IAccessDeniedRecorder` com entrada completa. `DenyAsync` deixa de gravar a trilha generica direto (evita duplicata); trilha clinica `denied` continua. Para policy, `IAuthorizationMiddlewareResultHandler` existente ja grava; ele passa a ler `patientId` da rota quando rota e do grupo (chave de metadata `ClinicalResource`), entao uma linha por 403.
- IP: `HttpContext.Connection.RemoteIpAddress` apos `UseForwardedHeaders` (Container Apps manda `X-Forwarded-For`; KnownProxies/Networks configurado por ambiente). IP e dado pessoal: retencao igual a auditoria, nunca em log de aplicacao.
- Acao derivada do metodo + rota: GET -> `read`, POST anamnesis/evolutions -> `write`, POST addenda -> `addendum`.
- Imutabilidade da auditoria: sem rota de escrita; GRANT so SELECT/INSERT para `clinical_app`, SELECT para `clinical_platform`; teste de banco nega UPDATE/DELETE/TRUNCATE.
- `authorName`: lido de `IMemberDirectory` (Organization.Contracts) em lote por pagina; sem N+1.
- Erros: 400/422 validacao (ProblemDetails com `errors`), 401, 403 (sem corpo clinico), 404 paciente/evolucao inexistente ou de outro tenant, 409 anamnese concorrente (versao esperada). Front: 403 -> tela "Voce nao tem acesso a este prontuario"; 404 -> "Paciente nao encontrado"; 409 -> recarrega e avisa.
- Front: rotas filhas de paciente; guard por permissao `medical-records.read` no contexto da unidade ativa. Troca de unidade ativa recarrega/expulsa da tela.
- Lista: paginacao por pagina (pageSize 20, "Carregar mais"), mais nova primeiro. Texto truncado em 3 linhas na lista.
- Formulario anamnese: campos por `type` do template (text, textarea, boolean, select, multiselect); campos `isAlert` marcados visualmente. Sem lib de form dinamico nova.
- Nada clinico em titulo de aba, push, URL query ou log do front.
- D-96: PR A back (delta + testes) mergeia sozinho com CI verde; PR B telas com prints 360/1280 claro/escuro e Gate 2.

## Riscos

- Proxy reverso errado = IP do balanceador. Mitigar: teste com `X-Forwarded-For` + config por ambiente documentada.
- Clinico fora de escopo ve botao e leva 403: aceito; alternativa (consultar escopo antes) vazaria existencia de consulta? Nao vaza dado clinico, mas custa chamada extra; reavaliar se incomodar.
