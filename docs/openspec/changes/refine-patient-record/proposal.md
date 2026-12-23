> Gate 1 aprovado pelo Igor (handoff 2026-12-22, ficha do paciente). Gate 2: prints 360/1280 claro/escuro + testes.

## Why

Gate 2 da PR #27 reprovou (correcao nesta PR #35) parte da ficha. Responsavel usa card proprio, fora do padrao da lista. Celular tem 3 icones soltos. Botao outline some no escuro. Formulario de paciente e longo, sem agrupamento claro.

## What Changes

- Ficha: responsavel usa o mesmo item de lista (card flutuante). Estado "Documento pendente" e acao "Conferir documento" dentro do padrao.
- Ficha, bloco Dados: rotulo "Nascimento". Lapis ao lado de CPF, Nascimento e Celular. Sai botao "Corrigir CPF" (lapis do CPF assume). Saem icones ligar/WhatsApp.
- Celular vira link. Toque: action sheet com Ligar e Enviar WhatsApp. Desktop: menu ancorado no link com Ligar, Enviar WhatsApp, Copiar numero.
- Design system: outline no escuro com token proprio (texto >= 4.5:1, borda >= 3:1), hover/focus/disabled coerentes.
- Design system: componente de abas (`app-tabs`) + regra: formulario longo ou agrupado distribui grupos em abas. Erro em aba oculta sinaliza a aba e foca o primeiro campo invalido. Salvar unico.
- Formularios convertidos: Novo/Editar paciente, Nova/Editar unidade.
- Texto em `pt-BR.json`. Vitrine `/design` ganha abas e menu.

## Fora desta change

- Back-end, contrato da API, novos campos.
- Edicao inline de dado na ficha: lapis leva ao formulario existente.

## Capabilities

### Modified Capabilities

- `design-system`: outline escuro, abas, regra de formulario em abas, menu de contato.
- `patients-ui`: ficha refinada (spec base ainda na change `add-patients-ui`; aqui entram requisitos novos).

## Impact

- Requisitos: RF-PAC-02, RF-PAC-04, RF-PAC-18.
- Codigo: so `front-end/` (tema, `ui/tabs`, ficha, formularios, i18n, vitrine, e2e).
