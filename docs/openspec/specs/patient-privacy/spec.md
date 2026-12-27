# patient-privacy Specification

## Purpose

Direitos do titular (LGPD art. 18): vinculo conta-paciente, aceite versionado, pedidos, exportacao cifrada, anonimizacao com guarda do prontuario e registro de acessos visivel ao titular.

## Requirements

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

### Requirement: Aceite versionado

Titular SHALL aceitar termos e politica na versao vigente. Aceite SHALL guardar documento, versao, base legal, instante, canal e autor; append-only. Sem aceite vigente, `GET /api/me/privacy` MUST devolver `consentRequired=true`. Responsavel legal SHALL aceitar pelo menor.

#### Scenario: Nova versao de politica

- **GIVEN** titular aceitou versao 1
- **WHEN** versao vigente vira 2
- **THEN** `consentRequired=true` ate novo aceite

### Requirement: Pedidos do titular

Titular SHALL abrir pedido `export`, `erasure` ou `correction`; secretario ou admin SHALL abrir no balcao. Pedido SHALL nascer `open` com prazo de 15 dias. Equipe com `privacy-requests.manage` SHALL listar e resolver/rejeitar com resposta. Tudo auditado. Listagem MUST ser isolada por tenant.

#### Scenario: Prazo legal

- **WHEN** titular abre pedido de exportacao
- **THEN** pedido `open` com prazo = abertura + 15 dias

#### Scenario: Pedidos isolados

- **GIVEN** pedido aberto na org B
- **WHEN** secretario da org A lista pedidos
- **THEN** pedido de B nao aparece

### Requirement: Exportacao gerada pelo sistema

Exportacao SHALL ser JSON com cadastro, consultas, pagamentos e prontuario integral, montada sem leitura humana nao clinica, cifrada e com validade de 7 dias; payload vencido SHALL ser apagado por rotina periodica. Download SHALL ser so do titular (ou responsavel), com `Cache-Control: no-store`; equipe MUST NOT baixar. Mais de um pedido ativo ou de uma exportacao em 24 h MUST dar 409. Pedido e download auditados.

#### Scenario: Export vencido apagado sem download

- **GIVEN** exportacao com `expires_at` no passado e nunca baixada
- **WHEN** a rotina de purga roda
- **THEN** payload fica vazio e nenhuma outra org e afetada

#### Scenario: Pedido duplicado

- **GIVEN** pedido de exportacao aberto do titular
- **WHEN** titular abre outro
- **THEN** 409

#### Scenario: Secretario tenta baixar

- **GIVEN** exportacao pronta do paciente P
- **WHEN** secretario pede o arquivo
- **THEN** 403 e nenhum dado

#### Scenario: Titular baixa exportacao

- **GIVEN** exportacao pronta
- **WHEN** titular baixa
- **THEN** recebe JSON com prontuario integral e download auditado

#### Scenario: Titular baixa exportacao em PDF

- **GIVEN** exportacao pronta
- **WHEN** titular baixa com `format=pdf`
- **THEN** recebe `application/pdf` em pt-BR com o mesmo conteudo do JSON, incluindo prontuario, e download auditado

#### Scenario: Formato invalido

- **WHEN** titular pede `format` diferente de `json` ou `pdf`
- **THEN** 400 e nada e baixado

#### Scenario: PDF isolado

- **GIVEN** exportacao do titular P na org A
- **WHEN** outro titular da org A ou titular da org B pede o PDF
- **THEN** 404

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true` (sem ele MUST dar 400), anonimizando cadastro (nome, CPF, contatos, endereco, convenios, responsaveis, conta) e preservando prontuario, pagamentos e trilhas. Consultas futuras SHALL ser canceladas na mesma transacao, descartando lembretes e avisando a agenda, e MUST NOT avisar o paciente. Valor pago SHALL virar estorno pendente (RN-12), sem estorno automatico. Resposta SHALL citar base legal (RN-20).

#### Scenario: Falha no meio desfaz tudo

- **GIVEN** passo de cancelamento de consultas falha
- **WHEN** admin confirma eliminacao
- **THEN** cadastro, consultas e pedido ficam como antes

#### Scenario: Menor perde responsavel anonimizado

- **GIVEN** menor M com unico responsavel R
- **WHEN** R e anonimizado
- **THEN** vinculo M-R some e M fica `needs_guardian`

#### Scenario: Anonimizacao preserva prontuario

- **GIVEN** paciente com prontuario e consulta futura
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** cadastro anonimizado, consulta futura cancelada, prontuario intacto

#### Scenario: Consulta futura paga na eliminacao

- **GIVEN** consulta futura com lembrete na fila e R$ 40,00 pagos
- **WHEN** admin resolve exclusao com confirmacao
- **THEN** lembrete descartado, nenhum `appointment.cancelled` para o paciente, `agenda.changed` da unidade, `payment.refund_due` de R$ 40,00 e nenhum estorno lancado

### Requirement: Registro de acessos visivel ao titular

Titular SHALL ver lista paginada de acessos ao proprio dado clinico e cadastral: instante, unidade, papel, nome do profissional e acao. Item MUST NOT conter dado clinico. Lista MUST ser isolada por tenant.

#### Scenario: Leitura de prontuario aparece

- **GIVEN** clinico leu o prontuario do titular
- **WHEN** titular abre o registro de acessos
- **THEN** ve instante, unidade, papel e nome do clinico, sem conteudo clinico

### Requirement: Consulta ao registro de acessos auditada

`GET /me/access-log` SHALL gravar `access_log_viewed` com ator e paciente, indicando quando o ator e responsavel. Falha na gravacao MUST responder 500 sem dado.

#### Scenario: Responsavel ve log do menor

- **GIVEN** responsavel R do menor M
- **WHEN** R consulta o log de M
- **THEN** trilha `access_log_viewed` com ator R, paciente M, via responsavel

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
