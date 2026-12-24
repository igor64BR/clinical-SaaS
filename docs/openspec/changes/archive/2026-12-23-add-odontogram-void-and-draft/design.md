## Context

Estado atual levantado:

- Void: `POST /api/dentistry/patients/{patientId}/odontogram/entries/{entryId}/void`, body `{ reason }`. Permissao `dentistry.write` + escopo RN-23. So o autor (outro clinico -> 403 auditado). Motivo trim, obrigatorio, <= 300. Cria entrada append-only `voids_entry_id` + `void_reason`. Reverte item do plano `done` -> `pending` na mesma transacao. Duplicado -> 409 `entry-already-voided`. Auditoria `write`. Historico ja devolve `voided` e `voidReason`.
- Front: `OdontogramPage.pending = signal<PendingMark[]>`. So memoria. `pendingMarksGuard` + `beforeunload` avisam ao sair. Historico ja recebe `voided`, sem acao.
- Unico uso de localStorage hoje: tema.

## Goals / Non-Goals

Goals: anular pela UI; nao perder lote em reload/troca de aparelho; zero dado clinico no aparelho.
Non-Goals: editar lancamento; anular lote inteiro de uma vez; anular por outro clinico ou admin; rascunho offline sem rede.

## Decisions

Status: APROVADAS no Gate 1 (2026-12-23, supervisor por delegacao do Igor). V1-V5 e P1-P6 conforme recomendacao.

### V1. Motivo obrigatorio, 5 a 300 caracteres

Recomendado: obrigatorio, minimo 5 apos trim, maximo 300 (limite atual da coluna). Minimo evita "x". Back muda so a validacao (400 `reason` com min/max). Front espelha com contador.
Alternativa: manter so nao vazio. Rejeitada: motivo vira lixo no historico legal.

### V2. Quem anula

So o autor do lancamento, como no back. Botao "Anular" so aparece em lancamento proprio, nao anulado, com `dentistry.write`, fora do modo "ver em". Front so esconde; barreira e o back.

### V3. Confirm-dialog

`confirm-dialog` destrutivo (botao vermelho) com campo de motivo.

- Titulo: "Anular lancamento?"
- Corpo: "<condicao/procedimento> no dente 36, faces O-D, de 12/03/2026. O lancamento sai do odontograma e fica no historico como anulado. Nao da para desfazer."
- Campo: "Motivo da anulacao" (obrigatorio, contador 0/300).
- Botoes: "Anular" (destrutivo, desabilitado ate motivo valido) e "Cancelar".
- Se o lancamento concluiu item do plano: linha extra "O item do plano de tratamento volta para pendente."

### V4. Exibicao do anulado

- Estado atual (desenho e lista): some. Nao ha filtro para mostrar.
- Historico do dente: continua, texto riscado + status-badge neutro "Anulado", linha "Motivo: ..." e "Anulado por <autor> em <data>".
- Historico mostra anulados sempre. Sem filtro (volume por dente e pequeno). Se virar problema, filtro entra depois.

### V5. Feedback e erro

- Sucesso: toast "Lancamento anulado", recarrega odontograma e historico.
- 400: erro no campo do motivo, dialog aberto.
- 403: alerta "So quem fez o lancamento pode anular." e recarrega.
- 404/409: alerta "Esse lancamento ja foi anulado ou nao existe mais." e recarrega.
- Rede/5xx: alerta com "Tentar de novo", dialog e motivo preservados.

### P1. Persistencia: opcao B, rascunho no servidor

Comparacao:

| Criterio          | A: storage local cifrado                                                                                                  | B: rascunho no back                                    |
| ----------------- | ------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| LGPD              | dado clinico no aparelho; exige cifra e gestao de chave                                                                   | dado fica no banco com RLS, mesmo regime do prontuario |
| Chave             | derivar da sessao: token sobrevive no aparelho, cifra vira teatro; chave so em memoria perde no reload (que e o problema) | nao aplica                                             |
| Troca de aparelho | perde                                                                                                                     | recupera                                               |
| Mobile            | precisa plugin secure storage nativo (D-69 ainda so interface)                                                            | igual web                                              |
| Auditoria         | nenhuma                                                                                                                   | acesso auditado                                        |
| Custo             | so front, mas cifra/TTL/limpeza no logout/aparelho compartilhado                                                          | tabela + 3 endpoints + testes A x B                    |

Recomendado: B. A nao resolve o reload com seguranca real: chave que sobrevive ao reload esta no mesmo aparelho que o dado. Aparelho compartilhado na recepcao agrava.

### P2. Modelo

`dentistry.odontogram_drafts`: `id`, `tenant_id`, `unit_id`, `patient_id`, `author_id`, `items jsonb` (mesmo formato do item do lote, max 100 itens; texto de evolucao nao entra), `version int`, `updated_at`, `expires_at`.
Unico por (`tenant_id`, `patient_id`, `author_id`). RLS ENABLE + FORCE por tenant. GRANT via helper EF (D-87). Rascunho e mutavel (nao e historico); DELETE permitido so nessa tabela.

### P3. Endpoints

Todos `dentistry.write` + escopo RN-23, auditados (`odontogram-draft`, read/write/delete).

- `GET .../odontogram/draft` -> 200 `{ items, version, updatedAt }` ou 404. Expirado = 404 (e apagado).
- `PUT .../odontogram/draft` body `{ items }`, header `If-Match: <version>` (ausente = criar). 200 com nova versao. Versao diferente -> 412 com versao atual. Lista vazia = apaga.
- `DELETE .../odontogram/draft` -> 204.
- `POST .../entries` com sucesso apaga o rascunho do autor na mesma transacao.
  Itens validados com as mesmas regras do lote (dente, faces, codigo), sem exigir evolucao.

### P4. Expiracao

TTL 7 dias desde o ultimo PUT. Limpeza por leitura (GET expirado apaga) + job diario que apaga expirados. Logout nao apaga (dado esta no servidor, nao no aparelho).

### P5. Concorrencia entre dispositivos

Um rascunho por autor+paciente. Autosave com debounce 1 s + `If-Match`. 412: front recarrega o rascunho do servidor e mostra alerta "Suas marcacoes foram alteradas em outro aparelho. Mostrando a versao mais recente." Ultima versao do servidor ganha; nao ha merge.

### P6. Restauracao, conflito, descarte

- Ao abrir odontograma (fora do "ver em"): GET draft. Se existe, alert-banner: "Voce tem N marcacoes nao salvas de <data/hora>." Acoes "Restaurar" e "Descartar". Ate escolher, nada e salvo por cima.
- Conflito com estado salvo: item cujo dente+face ja tem o mesmo codigo ativo no odontograma atual aparece marcado "ja registrado" e sai do lote ao restaurar (contador avisa quantos sairam). Demais itens voltam como pendentes.
- Descartar: botao "Descartar" do lote e do banner pedem confirm-dialog e chamam DELETE.
- Guard de saida: com rascunho salvo no servidor, sair nao pede confirmacao. So pede se o autosave falhou (pendente nao sincronizado).
- Falha de autosave: indicador "Nao salvo" discreto + nova tentativa no proximo change; nao bloqueia o uso.

## Risks / Trade-offs

- Autosave gera escrita a cada mudanca -> debounce 1 s e itens pequenos.
- Rascunho exige rede; sem rede, comportamento atual (memoria + guard). Offline fica fora.
- Auditoria de rascunho aumenta volume de `clinical_access_events` -> audita so GET com conteudo e PUT/DELETE, nao 404.

## Migration Plan

Migration EF nova (tabela + RLS + GRANT por helper). Sem dado existente. Rollback: drop table.

## Open Questions

Gate 1 aprovado em 2026-12-23: V1-V5 e P1-P6 aceitas sem ajuste. Opcao B (rascunho no servidor), motivo 5-300. Rascunho com tenant_id + RLS ENABLE+FORCE + teste de isolamento A x B; motivo da anulacao auditado.
