# add-patient-self-scheduling-api

## Por que

E6.3 pede RF-AGE-09 (unidade escolhe se autoagendamento entra confirmada ou aguardando confirmacao) e RF-AGE-13 (paciente cancela/remarca pelo app dentro da politica da unidade). Codigo hoje nao tem autoagendamento: so equipe marca (RF-AGE-10). RF-AGE-08 (paciente autoagenda) e pre-requisito, entra aqui. E6.0 apontou RF-AGE-22 (RN-38) como lacuna: entra aqui na parte que cabe sem gateway.

## O que muda

- Politica de agenda por unidade (`scheduling.unit_policies`, RLS ENABLE + FORCE): modo do autoagendamento (`Confirmed` | `AwaitingConfirmation`, padrao `AwaitingConfirmation`) e antecedencia minima em horas para paciente cancelar/remarcar (0-168, padrao 24). Admin le e edita (`units.manage`); equipe da agenda le.
- Rotas do paciente (`/api/scheduling/me/...`, permissao nova `scheduling.self`, papel paciente): disponibilidade, listar minhas consultas, autoagendar (RF-AGE-08/09), cancelar e remarcar (RF-AGE-13).
- Paciente resolvido pelo cadastro ligado a conta (`UserId`) no tenant do token. Sem cadastro ligado: 403 (mesmo padrao de `privacy.self`: `scheduling.self` vale so para conta ligada a paciente do tenant, sem papel no `RolePermissionMap`).
- Fora da antecedencia: 422 com `code = self-service-notice`. Equipe segue sem essa trava.
- RN-38: remarcar mantem a mesma consulta, cobranca ligada a ela acompanha. Paciente so remarca dentro da antecedencia (= prazo de estorno integral), entao sempre transfere. Fora do prazo o app oferece so cancelar. Estorno automatico (RN-10/11, RF-PAG-06) fica para o gateway.
- Front (tela do paciente e tela de politica) em change propria: `add-patient-self-scheduling-ui`.

## Impacto

- Back: modulo Scheduling (migration nova, rotas, testes de isolamento tenant A x B), Identity (permissao + mapa de papel). OpenAPI e cliente TS regenerados.
