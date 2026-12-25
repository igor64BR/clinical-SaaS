# fix-lgpd-erasure-cancellations

## Por que

Pendência do PR #78. A eliminação LGPD (`AppointmentErasureStep`) passa as consultas futuras para `cancelada_clinica`, mas:

- não tira os lembretes 24h/2h da fila nem avisa a agenda (o cancelamento normal faz isso em `AppointmentNotifications.OnCancelledAsync`);
- não estorna o que foi pago, e a RN-12 manda estorno integral em todo cancelamento pela clínica, no meio original (RN-13).

Hoje nenhum cancelamento pela clínica estorna sozinho: o estorno é lançado à mão (`POST /payments/{id}/refunds`), porque o pagamento é só registro, sem gateway. Ou seja, o dinheiro volta fora do sistema.

## O que muda (proposta)

1. **Fila de avisos.** A etapa de eliminação usa o mesmo caminho do cancelamento normal: descarta lembretes 24h/2h e publica `agenda.changed` para a equipe da unidade. Tudo na mesma transação.
2. **Paciente não recebe aviso.** Foi o próprio titular que pediu a eliminação, e o contato dele é apagado no mesmo fluxo. Mandar mensagem para um contato que já foi eliminado contraria o pedido. Fica explícito no spec.
3. **Estorno vira pendência da equipe, sem lançamento automático.** Para cada consulta cancelada com pagamento líquido > 0, a equipe (secretário+ da unidade) recebe um aviso no app `payment.refund_due` com consulta, valor e meio (só ids/valores, RN-31). Um contador "estornos pendentes" aparece no Extrato, e o item leva ao estorno já preenchido (valor integral, meio original). O ledger só registra o estorno quando alguém confirma que devolveu de fato.
   - Alternativa descartada: lançar o estorno automaticamente. O extrato diria "estornado" sem o dinheiro ter voltado, e o recibo de estorno iria para um contato já eliminado.
4. **Generalização (opcional, ver pergunta).** A mesma pendência vale para todo cancelamento pela clínica (cancelamento manual, D-80 desabilitação de serviço), não só para a LGPD.

## Impacto

- Back: Scheduling (etapa de eliminação + notificações), Payments (consulta de estornos pendentes, novo tipo de aviso), Notifications (template). Sem tabela nova: "pendente" = consulta `cancelada_clinica` com pago − estornado > 0.
- Front: contador e lista de estornos pendentes no Extrato (360/1280).
- Testes: integração da eliminação (lembretes descartados, sem aviso ao paciente, pendência criada) e isolamento tenant A x B na consulta nova.

## Perguntas do Gate 1

- A. Estorno: pendência manual (recomendado) ou lançamento automático?
- B. Escopo: só eliminação LGPD ou todo cancelamento pela clínica (recomendado, a RN-12 é geral)?

## Decisões do Gate 1 (2026-12-25)

- A. Estorno vira pendência manual para a equipe, sem lançamento automático.
- B. Vale para todo cancelamento pela clínica (RN-12), não só para a eliminação LGPD.
