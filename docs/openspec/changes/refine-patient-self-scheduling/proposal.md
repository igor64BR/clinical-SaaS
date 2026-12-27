# Proposta: refine-patient-self-scheduling

## Por quê

Sobras da add-patient-self-scheduling-ui (PR #94/#95): o aviso de fora do prazo não diz como falar com a clínica, as datas de outro ano ficam ambíguas, a política de agenda só edita a unidade ativa do admin e o back aceita remarcar para um horário que já está dentro da antecedência mínima.

## O que muda

1. **Contato da unidade para o paciente**: respostas de `/api/scheduling/me/appointments` passam a trazer `unitName` e `unitPhone` (telefone/WhatsApp cadastrado na unidade, nulos se vazios). O 422 `self-service-notice` inclui `extensions.unitPhone`. O aviso na tela mostra "Fale com a clínica: (27) 3333-4444" com link `tel:`. Teste de isolamento tenant A x B (paciente de A nunca recebe dados de unidade de B).
2. **Ano nas datas**: Minhas consultas, Nova consulta e Remarcar mostram o ano só quando não for o ano corrente (pt-BR via i18n/DatePipe).
3. **Política por unidade**: a tela Política de agenda ganha seletor de unidade (unidades que o admin administra); o back já aceita `unitId`, basta liberar as outras unidades do admin no lugar de 404 quando ele tiver permissão nelas. Alternativa rejeitada: só documentar (obriga trocar unidade ativa para cada ajuste).
4. **Remarcar dentro da antecedência**: o back passa a rejeitar (422 `self-service-notice`) remarcação do paciente para um horário novo que começa antes de agora + antecedência mínima; mesma regra já aplicada à marcação nova (alinhar se faltar).

## Fora de escopo

Notificações, regras da equipe (remarcar pela recepção segue livre).

## Impacto

Specs `scheduling` e `scheduling-ui`. Back (Scheduling + leitura de Units), front (patient-scheduling, política de agenda). Sem migration.
