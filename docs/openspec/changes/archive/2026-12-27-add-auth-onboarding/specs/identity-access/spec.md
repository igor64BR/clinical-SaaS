## ADDED Requirements

### Requirement: Recuperacao de senha

Sistema SHALL recuperar senha por link de uso unico enviado ao e-mail, valido 30 min (RF-IAM-04). `POST /api/auth/password/forgot` MUST responder 202 com o mesmo corpo exista a conta ou nao, sem diferenca de caminho de tempo. Token SHALL ter 32 bytes aleatorios e ser guardado so como hash SHA-256 em tabela global `identity.password_reset_tokens`. Pedido novo SHALL invalidar token aberto anterior.

#### Scenario: E-mail desconhecido

- **WHEN** forgot recebe e-mail sem conta
- **THEN** 202 com o mesmo corpo e nenhum e-mail sai

#### Scenario: Limite por e-mail

- **WHEN** o sexto pedido do mesmo e-mail chega em 15 min
- **THEN** 202 neutro e nenhum e-mail novo sai

### Requirement: Redefinicao de senha

`POST /api/auth/password/reset` SHALL trocar a senha, gastar o token e revogar todos os refresh tokens do usuario. Token invalido, expirado ou usado MUST dar 400 generico. E-mail e token MUST NOT ir para log. Forgot SHALL ter limite de 5 por 15 min por IP e por e-mail; reset e aceite de convite SHALL ter limite por IP.

#### Scenario: Reset feliz

- **GIVEN** token valido recebido por e-mail
- **WHEN** reset com senha nova
- **THEN** login com a senha nova funciona, senha velha falha e refresh tokens antigos morrem

#### Scenario: Token reusado ou expirado

- **WHEN** reset usa token ja gasto ou passado de 30 min
- **THEN** 400 generico e senha nao muda

### Requirement: Convite de equipe

Admin SHALL convidar por e-mail secretario, clinico ou admin para uma unidade da propria org, com link valido 7 dias (RF-IAM-07). Convite SHALL viver em `identity.invitations` com `tenant_id`, RLS ENABLE + FORCE e token so como hash. Estado: `pending`, `accepted`, `revoked`; `expired` calculado. Criar, listar, reenviar e revogar SHALL exigir `invitations.manage`.

#### Scenario: Admin convida

- **WHEN** admin cria convite com e-mail, papel e unidade da org
- **THEN** 201, estado pendente, validade de 7 dias e e-mail enfileirado

#### Scenario: Nao admin

- **WHEN** secretario ou clinico chama endpoint de convite
- **THEN** 403 auditado

#### Scenario: Isolamento A x B

- **WHEN** admin da org 2 lista, reenvia ou revoga convite da org 1
- **THEN** lista vazia ou 404 e nada muda

#### Scenario: Duplicado

- **WHEN** convite igual (unidade, e-mail, papel) ja esta pendente, ou o vinculo ja existe
- **THEN** 409

#### Scenario: Reenvio

- **WHEN** admin reenvia convite
- **THEN** token novo vale por 7 dias e o antigo da 404 no aceite

### Requirement: Aceite de convite

Aceite SHALL ser anonimo, com rate limit por IP. `GET /api/invitations/accept/{token}` SHALL mostrar org, unidade, papel, e-mail mascarado e se a conta existe. `POST /api/invitations/accept` SHALL criar a conta ou vincular a existente, criar o vinculo usuario x unidade x papel e marcar aceito, em uma transacao. Aceite MUST ligar o tenant do token antes de ler e MUST NOT usar a role de plataforma.

#### Scenario: Conta nova

- **GIVEN** convite pendente de e-mail sem conta
- **WHEN** aceite com nome e senha
- **THEN** conta criada, vinculo criado e login funciona

#### Scenario: Conta existente

- **GIVEN** convite para e-mail com conta
- **WHEN** aceite sem senha
- **THEN** vinculo criado e a senha segue a mesma

#### Scenario: Super admin e paciente

- **WHEN** o e-mail convidado e de super admin, ou de conta ligada a ficha de paciente
- **THEN** criar convite para super admin da 409, aceite de super admin da 404 e aceite de conta de paciente da 409, sem criar vinculo

#### Scenario: Token invalido

- **WHEN** token e invalido, revogado ou ja aceito
- **THEN** 404 generico

#### Scenario: Token gasto

- **WHEN** o mesmo token aceita de novo
- **THEN** 404 e nada muda

#### Scenario: Convite expirado

- **GIVEN** convite com mais de 7 dias
- **WHEN** previa ou aceite
- **THEN** 404

### Requirement: Permissao de convites

Permissao `invitations.manage` SHALL pertencer so ao papel admin. Secretario e clinico MUST NOT te-la.

#### Scenario: Mapa de papeis

- **WHEN** mapa papel -> permissao e lido
- **THEN** so admin tem `invitations.manage`
