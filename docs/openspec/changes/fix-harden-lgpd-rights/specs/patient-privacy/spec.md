## MODIFIED Requirements

### Requirement: Exportacao gerada pelo sistema

Exportacao SHALL ser JSON com cadastro, consultas, pagamentos e prontuario integral, montada pelo sistema sem leitura humana nao clinica. Arquivo SHALL ficar cifrado e expirar em 7 dias; payload vencido SHALL ser apagado por rotina periodica mesmo sem tentativa de download. Download SHALL ser so do titular (ou responsavel legal), com `Cache-Control: no-store`. Equipe MUST NOT baixar conteudo. Titular MUST NOT ter mais de um pedido de exportacao ativo nem mais de uma exportacao gerada em 24 h (409). Pedido e download auditados.

#### Scenario: Export vencido apagado sem download

- **GIVEN** exportacao com `expires_at` no passado e nunca baixada
- **WHEN** a rotina de purga roda
- **THEN** payload fica vazio e nenhuma outra org e afetada

#### Scenario: Pedido duplicado

- **GIVEN** pedido de exportacao aberto do titular
- **WHEN** titular abre outro
- **THEN** 409

### Requirement: Eliminacao com guarda do prontuario

Admin SHALL resolver pedido `erasure` com `confirm=true`. Sistema SHALL, numa unica transacao, anonimizar cadastro (nome substituto, CPF, celular, e-mail, endereco e nome social apagados, data de nascimento reduzida ao ano, responsaveis removidos, vinculos em que o titular e responsavel removidos, conta desvinculada), apagar o texto livre dos pedidos do titular, cancelar consultas futuras e preservar prontuario, pagamentos e trilhas. Menor que ficar sem responsavel SHALL ser marcado `needs_guardian`. Falha em qualquer passo MUST desfazer tudo. Resposta SHALL citar base legal (RN-20). Sem `confirm` MUST dar 400. Resolucao concorrente do mesmo pedido MUST dar 409.

#### Scenario: Falha no meio desfaz tudo

- **GIVEN** passo de cancelamento de consultas falha
- **WHEN** admin confirma eliminacao
- **THEN** cadastro, consultas e pedido ficam como antes

#### Scenario: Menor perde responsavel anonimizado

- **GIVEN** menor M com unico responsavel R
- **WHEN** R e anonimizado
- **THEN** vinculo M-R some e M fica `needs_guardian`

## ADDED Requirements

### Requirement: Consulta ao registro de acessos auditada

`GET /me/access-log` SHALL gravar `access_log_viewed` com ator e paciente, indicando quando o ator e responsavel. Falha na gravacao MUST responder 500 sem dado.

#### Scenario: Responsavel ve log do menor

- **GIVEN** responsavel R do menor M
- **WHEN** R consulta o log de M
- **THEN** trilha `access_log_viewed` com ator R, paciente M, via responsavel
