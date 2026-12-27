# Design: refine-patient-self-scheduling

## Gate 1

Aprovado em 27/12/2026 pelo supervisor, com delegação do Igor (comentário no card t_87526334): os 4 pontos ficam como propostos, e a marcação nova se alinha à mesma regra de antecedência.

## Contato da unidade

- As rotas `/api/scheduling/me/...` resolvem a unidade a partir da consulta do paciente, dentro do tenant corrente. A RLS do tenant vale para a consulta e para a leitura de Units. O `IUnitDirectory` devolve nome e telefone.
- O 422 `self-service-notice` leva `extensions.unitPhone`, que fica nulo quando a unidade não tem telefone.
- Front: quando há telefone, o aviso mostra "Fale com a clínica" com link `tel:`. Sem telefone, mostra só o texto do aviso, sem quebrar a tela.
- Teste de integração A x B: o paciente de A nunca recebe nome ou telefone de unidade de B.

## Ano nas datas

Um helper puro em `patient-scheduling-rules` omite o ano quando ele é o corrente e o inclui quando é outro (locale pt-BR). Os testes unitários cobrem os dois casos.

## Decisão (a): política de agenda por unidade

| Opção                       | Prós                                                                                                | Contras                                                                              |
| --------------------------- | --------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------ |
| (i) Seletor de unidade      | Admin ajusta qualquer unidade que administra sem trocar a unidade ativa. O back já aceita `unitId`. | Exige checar a permissão do admin por unidade e um teste A x B.                      |
| (ii) Documentar a limitação | Sem código.                                                                                         | Atrito real: o admin precisa trocar a unidade ativa a cada ajuste, e o 404 confunde. |

**Aprovado: (i).** O seletor lista as unidades em que o admin tem permissão. O endpoint troca o 404 pela autorização por unidade (permissão naquela unidade + RLS do tenant). Uma unidade de outro tenant continua dando 404.

## Decisão (b): remarcar dentro da antecedência

Problema: o paciente consegue remarcar para um horário que já está dentro da antecedência mínima, o que fura a regra que vale para marcar e cancelar.

**Aprovado: bloquear no back**, com o mesmo 422 `self-service-notice` (incluindo `unitPhone`). A marcação nova usa a mesma regra. A remarcação feita pela equipe continua livre. Não haverá follow-up.
