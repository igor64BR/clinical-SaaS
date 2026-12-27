# Proposta: fix-patient-cards-policy-wheel

## Por quê

Ajustes do Igor (22/12, itens 6 e 7). Minhas consultas usa cartao com borda e fundo cinza, fora da regra de item de lista do DS. Politica de agenda pede antecedencia digitando horas num input numerico: ruim no celular, aceita valor invalido.

## O que muda

1. Minhas consultas: cartoes de Proximas e Anteriores viram cartao flutuante do DS (`surface-raised`, raio lg, sombra floating, sem borda), todo status.
2. Novo `app-duration-field`: roleta numero + unidade (horas/dias) abaixo de 992 px; no desktop numero digitavel + seletor de unidade. Valor sempre horas inteiras 0 a 168, nada invalido escolhivel.
3. Politica de agenda usa `app-duration-field`. Back continua recebendo `minNoticeHours` inteiro.

## Decisao

Unidade minutos fica fora: back guarda horas inteiras, minuto so teria 0/60/120, sem ganho. Dias: 0 a 7 (= 168 h). Valor multiplo de 24 abre em dias, resto em horas.

## Fora de escopo

Back, migration, outras telas.

## Impacto

Specs `design-system` e `scheduling-ui`. So front.
