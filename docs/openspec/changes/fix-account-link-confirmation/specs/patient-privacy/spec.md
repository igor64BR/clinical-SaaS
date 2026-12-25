## MODIFIED Requirements

### Requirement: Vinculo conta-paciente

Secretario ou admin SHALL pedir o vinculo da ficha a conta cujo e-mail verificado e igual ao e-mail da ficha. E-mail diferente MUST dar 409. O pedido MUST criar vinculo pendente e enviar token de uso unico ao e-mail da conta. O vinculo SO SHALL ficar ativo quando a propria conta confirmar com o token. Antes disso a conta MUST NOT ter acesso de titular a ficha. Vinculo, confirmacao e desvinculo SHALL ser auditados. Ficha de outra org MUST dar 404.

#### Scenario: Vinculo com e-mail igual

- **GIVEN** ficha com e-mail X e conta com e-mail X
- **WHEN** secretario vincula e a conta confirma com o token
- **THEN** ficha guarda a conta e evento de alteracao e gravado

#### Scenario: Pedido cria vinculo pendente

- **GIVEN** ficha com e-mail X e conta com e-mail X
- **WHEN** secretario pede o vinculo
- **THEN** vinculo fica pendente, ficha continua sem conta e e-mail com token e enviado

#### Scenario: Titular confirma

- **GIVEN** vinculo pendente com token valido
- **WHEN** a conta-alvo confirma com o token
- **THEN** ficha guarda a conta e evento de alteracao e gravado

#### Scenario: Token de outra conta ou expirado

- **WHEN** outra conta, ou token expirado, tenta confirmar
- **THEN** resposta e 404 e nada muda

#### Scenario: Ataque do secretario

- **GIVEN** secretario troca o e-mail da ficha para conta que ele controla e pede vinculo
- **WHEN** a conta tenta exportar antes de confirmar
- **THEN** resposta e 404 e nenhum export e gerado

#### Scenario: Vinculo isolado por org

- **GIVEN** ficha da org B
- **WHEN** secretario da org A pede, confirma ou desfaz vinculo
- **THEN** resposta e 404

## ADDED Requirements

### Requirement: E-mail da ficha travado com vinculo

Com vinculo pendente ou ativo, alterar o e-mail da ficha MUST dar 409.

#### Scenario: Troca de e-mail bloqueada

- **GIVEN** ficha com vinculo ativo
- **WHEN** secretario altera o e-mail
- **THEN** resposta e 409

### Requirement: Desvincular conta

Secretario, admin ou o proprio titular SHALL desfazer vinculo ativo ou pendente. Desvinculo MUST invalidar token pendente e SHALL ser auditado.

#### Scenario: Desvinculo pela equipe

- **GIVEN** ficha vinculada
- **WHEN** secretario chama DELETE do vinculo
- **THEN** ficha fica sem conta, a conta perde acesso de titular e evento e gravado
