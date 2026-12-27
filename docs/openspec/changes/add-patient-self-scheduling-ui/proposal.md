# Proposta: telas do autoagendamento do paciente e politica da unidade

## Por que

Back da change `add-patient-self-scheduling-api` pronto (PR #92): rotas `/api/scheduling/me/*` e `GET/PUT /api/scheduling/units/{unitId}/policy`. Falta tela. Paciente hoje nao marca nem cancela nada sozinho (RF-AGE-08/13). Admin nao ajusta politica (RF-AGE-09).

## O que muda

1. **Minhas consultas** (paciente, `/minhas-consultas`, item no menu do paciente): proximas e passadas, data/hora no fuso da unidade, servico, clinico, unidade, status. Sem dado clinico. Vazio: "Voce ainda nao tem consultas" + Nova consulta.
2. **Nova consulta** (paciente): passos servico -> unidade -> clinico -> data e horario livre (`/me/availability`). Revisao e confirmar. Resultado diz se ficou confirmada ou aguardando confirmacao da clinica. 409: avisa e recarrega horarios.
3. **Cancelar e remarcar** (paciente): na consulta futura. Cancelar pede confirmacao (`app-confirm-dialog`). Remarcar reusa escolha de data/horario do mesmo clinico/servico; texto diz que pagamento acompanha a consulta (RN-38). 422 `self-service-notice`: `app-alert-banner` aviso "Fora do prazo para mudar pelo app. Fale com a clinica." com contato da unidade quando houver; botoes de mudar somem.
4. **Politica de agenda** (admin, `units.manage`, dentro da unidade em Organizacao/Unidades): modo do autoagendamento (confirmada / aguardando confirmacao) e antecedencia minima em horas (0 a 168, validacao no form). Salvar com feedback.

## Fora do escopo

Estorno automatico (gateway). Bloquear remarcar para horario ja dentro da antecedencia (lacuna do back, card proprio). Notificacao push nova.

## Riscos

- Paciente sem cadastro ligado: 403 -> estado "Seu cadastro ainda nao foi vinculado; fale com a clinica".
- Cliente TS da PR #92 nao basta: papel paciente nao le catalogo, unidades nem clinicos. Esta change soma `GET /api/scheduling/me/options` (so leitura, id e nome) e `clinicianName` na lista `/me/appointments`. Contrato OpenAPI e cliente regenerados.
- Contato da unidade: unidade nao guarda telefone ainda; aviso fora do prazo cita o nome da unidade e manda falar com a clinica.
