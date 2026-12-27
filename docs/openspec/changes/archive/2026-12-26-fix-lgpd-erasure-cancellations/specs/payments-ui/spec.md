## ADDED Requirements

### Requirement: Estornos pendentes no Extrato

Extrato da unidade SHALL mostrar o contador de estornos pendentes (`/refunds/pending/count`) e, ao abrir, a lista (`/refunds/pending`) em cards (DS). Cada item SHALL levar ao estorno ja preenchido: valor estornavel de cada pagamento, no meio original, com motivo sugerido. O aviso `refundDue` em tempo real SHALL atualizar o contador. Textos em pt-BR via i18n; layout 360 e 1280.

#### Scenario: Estornar a partir da pendencia

- **WHEN** secretario abre um estorno pendente e confirma
- **THEN** o estorno e registrado, o item sai da lista e o contador diminui
