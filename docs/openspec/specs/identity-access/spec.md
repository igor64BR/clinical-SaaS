# identity-access Specification

## Purpose

Contas, login, tokens, sessoes, contexto do usuario, permissoes por unidade, policies no servidor e 403 auditado.

## Requirements

### Requirement: Conta global e vinculo por unidade

Usuario SHALL ser global, sem `tenant_id`. Papel de equipe SHALL vir de vinculo usuario x unidade x papel, com `tenant_id` e RLS (RF-IAM-06, RNF-TEN-02). Super admin SHALL ser flag global da conta. Paciente MUST NOT ter vinculo de equipe.

#### Scenario: Papeis diferentes por unidade

- **GIVEN** usuario clinico na unidade U1 e admin na U2, mesma org
- **WHEN** ativa U1 e pede `GET /me/context`
- **THEN** papeis = clinico; permissoes = so as de clinico

#### Scenario: Vinculos proprios entre tenants

- **GIVEN** usuario com vinculo no tenant A e no B
- **WHEN** conexao `clinical_app` com `app.user_id` = usuario e sem `app.tenant_id` le `identity.unit_memberships`
- **THEN** so vinculos do proprio usuario voltam, de A e de B

#### Scenario: Vinculo de outro usuario

- **GIVEN** conexao `clinical_app` com `app.user_id` = X e `app.tenant_id` vazio
- **WHEN** le vinculos
- **THEN** nenhum vinculo de outro usuario volta

#### Scenario: Escrita de vinculo fora do tenant

- **GIVEN** conexao com `app.tenant_id` = A
- **WHEN** insere vinculo com `tenant_id` = B
- **THEN** banco rejeita por policy

### Requirement: Login com senha

Sistema SHALL autenticar por e-mail e senha com Identity (RF-IAM-02). Senha MUST ter no minimo 10 caracteres (RNF-SEG-03). 5 falhas em 15 min SHALL bloquear a conta por 15 min (RF-IAM-10). Resposta de falha MUST NOT dizer se o e-mail existe. Login e refresh SHALL ter rate limit por IP (RNF-SEG-09).

#### Scenario: Login com uma org

- **GIVEN** secretario com vinculo so na org A, unidade U1
- **WHEN** `POST /api/auth/login` com credencial valida
- **THEN** 200 com access JWT contendo `sub`, `tid` = A, `uid` = U1, validade 15 min, e refresh

#### Scenario: Login com varias orgs

- **GIVEN** usuario com vinculo nas orgs A e B
- **WHEN** faz login
- **THEN** access sem `tid` e lista de orgs; outro endpoint de dado responde 403

#### Scenario: Bloqueio

- **GIVEN** 5 senhas erradas em 15 min
- **WHEN** sexta tentativa com senha certa
- **THEN** 401 generico e conta bloqueada ate fim da janela

#### Scenario: E-mail inexistente

- **WHEN** login com e-mail nao cadastrado
- **THEN** mesma resposta 401 de senha errada

### Requirement: Refresh rotativo com deteccao de reuso

Refresh SHALL ser opaco, aleatorio (256 bits), uso unico, guardado so como hash SHA-256 (D-91). Cada uso SHALL emitir novo par. Reuso de refresh ja usado SHALL revogar a familia (sessao) inteira. Web SHALL receber refresh em cookie httpOnly, `Secure`, `SameSite=Strict`, path `/api/auth`. Cliente nativo (`X-Client: native`) SHALL receber no corpo.

#### Scenario: Rotacao

- **WHEN** cliente usa refresh R1
- **THEN** recebe R2 e novo access; R1 marcado usado

#### Scenario: Reuso

- **GIVEN** R1 ja trocado por R2
- **WHEN** alguem apresenta R1
- **THEN** 401; R2 e toda a familia revogados

#### Scenario: Cookie no web

- **WHEN** login sem `X-Client: native`
- **THEN** refresh so no `Set-Cookie` httpOnly; corpo sem refresh

### Requirement: Escolha de organizacao e troca de unidade

Tenant SHALL vir so do token (RNF-TEN-02). Token sem `tid` SHALL acessar so `GET /api/me/organizations` e `POST /api/auth/select-organization`. Selecionar org ou trocar unidade (`POST /api/auth/switch-unit`) SHALL reemitir access e refresh na mesma familia (RF-IAM-12, RF-IAM-15, D-92). Org ou unidade sem vinculo MUST ser recusada.

#### Scenario: Selecionar org com vinculo

- **GIVEN** token sem `tid`, usuario com vinculo em B
- **WHEN** seleciona B
- **THEN** novo access com `tid` = B e `uid` = primeira unidade ativa do vinculo

#### Scenario: Selecionar org sem vinculo

- **WHEN** usuario seleciona org onde nao tem vinculo
- **THEN** 403 auditado; token nao muda

#### Scenario: Trocar unidade

- **GIVEN** usuario em U1 com vinculo tambem em U2 da mesma org
- **WHEN** `switch-unit` para U2
- **THEN** novo access com `uid` = U2; sem novo login

#### Scenario: Trocar para unidade de outro tenant

- **GIVEN** token com `tid` = A
- **WHEN** `switch-unit` para unidade do tenant B
- **THEN** 403; nada vaza da unidade de B

### Requirement: Logout

Logout SHALL revogar a familia do aparelho atual e limpar cookie. "Sair de todos" SHALL revogar todas as familias do usuario (RF-IAM-05). Access emitido continua valido ate expirar (max 15 min).

#### Scenario: Sair de todos

- **GIVEN** sessoes em dois aparelhos
- **WHEN** `POST /api/auth/logout-all`
- **THEN** refresh dos dois aparelhos responde 401

### Requirement: Contexto do usuario

`GET /api/me/context` SHALL devolver usuario (id, nome, e-mail), tipo de conta (`accountKind`), org ativa, unidade ativa, unidades com vinculo na org, papeis na unidade ativa e permissoes efetivas (uniao dos papeis). `accountKind` SHALL ser `platform` para super admin, senao `team` se ha vinculo proprio em qualquer org, senao `patient`; vale com e sem org ativa. Paciente e super admin SHALL receber contexto sem permissao de equipe.

#### Scenario: Admin

- **GIVEN** admin da U1
- **WHEN** pede contexto
- **THEN** `accountKind` = `team`; permissoes incluem `units.manage`; nenhuma permissao clinica

#### Scenario: Paciente

- **GIVEN** paciente logado
- **WHEN** pede contexto
- **THEN** 200, `accountKind` = `patient`, sem org ativa, lista de permissoes vazia

#### Scenario: Equipe sem org escolhida

- **GIVEN** usuario com vinculo em 2 orgs, token sem `tid`
- **WHEN** pede contexto
- **THEN** `accountKind` = `team`, sem org ativa, permissoes vazias

#### Scenario: Super admin com vinculo

- **GIVEN** super admin que tambem tem vinculo de equipe
- **WHEN** pede contexto
- **THEN** `accountKind` = `platform`

#### Scenario: Isolamento A x B

- **GIVEN** usuario com vinculo so na org B
- **WHEN** pede contexto com token da org B
- **THEN** `accountKind` = `team`; nenhuma unidade da org A no contexto

### Requirement: Autorizacao por permissao

Todo endpoint com dado SHALL exigir policy por permissao, checada no servidor contra vinculo na unidade ativa do token, lido do banco por requisicao (RNF-SEG-04). Mapa papel -> permissao SHALL ser estatico em codigo. Admin, secretario e super admin MUST NOT receber permissao de dado clinico (regra 10 do repo).

#### Scenario: Vinculo removido

- **GIVEN** access valido de admin da U1
- **WHEN** vinculo e removido e ele chama endpoint de admin antes do token expirar
- **THEN** 403

#### Scenario: Endpoint sem policy

- **WHEN** teste de arquitetura varre endpoints mapeados
- **THEN** todo endpoint fora da lista anonima tem policy de permissao

### Requirement: 403 auditado

Toda negativa de autorizacao com usuario autenticado SHALL gravar evento em `audit.access_denied_events`: tenant, usuario, unidade, permissao, metodo, rota template, trace id, instante. Evento MUST NOT ter corpo, query nem dado pessoal (RNF-SEG-08). Tabela com `tenant_id` e RLS; negativa sem tenant grava `tenant_id` nulo visivel so a `clinical_platform`.

#### Scenario: Secretario tenta gerir unidade

- **GIVEN** secretario da U1
- **WHEN** `POST /api/units`
- **THEN** 403 e um evento com permissao `units.manage` e rota `/api/units`

#### Scenario: Evento isolado

- **GIVEN** eventos 403 nos tenants A e B
- **WHEN** conexao com tenant A le a tabela
- **THEN** so eventos de A voltam

### Requirement: Permissoes de pacientes

Catalogo SHALL ganhar `patients.read`, `patients.write` e `patients.change-document`, concedidas a secretario, clinico e admin. Paciente e super admin MUST NOT receber essas permissoes nesta change.

#### Scenario: Paciente sem acesso ao cadastro da equipe

- **GIVEN** usuario paciente autenticado
- **WHEN** pede `GET /patients?q=a`
- **THEN** resposta 403 auditada

### Requirement: Permissoes de catalogo

Catalogo SHALL ganhar `catalog.read`, concedida a secretario, clinico e admin, e `catalog.manage`, concedida so a admin. Paciente e super admin MUST NOT receber essas permissoes.

#### Scenario: Clinico nao gerencia

- **GIVEN** clinico autenticado
- **WHEN** chama `PUT /api/catalog/services/{id}`
- **THEN** resposta 403 auditada

### Requirement: Permissoes de agenda

Catalogo SHALL ganhar `scheduling.read`, `scheduling.write`, `scheduling.write-unit` e `scheduling.manage-hours`. Secretario SHALL ter read, write e write-unit. Clinico SHALL ter read e write. Admin SHALL ter as quatro. Paciente e super admin MUST NOT receber nenhuma.

#### Scenario: Paciente sem acesso a agenda da equipe

- **GIVEN** usuario paciente autenticado
- **WHEN** pede `GET /api/scheduling/appointments`
- **THEN** resposta 403 auditada

#### Scenario: Papeis da equipe

- **GIVEN** secretario, clinico e admin da mesma unidade
- **WHEN** cada um pede o proprio contexto
- **THEN** permissoes de agenda batem com a regra acima

### Requirement: Diretorio de papeis

`Identity.Contracts` SHALL expor `IMembershipDirectory` para outros modulos checarem se usuario tem papel clinico em unidade. Consulta MUST rodar no tenant pedido.

#### Scenario: Usuario de outra organizacao

- **GIVEN** clinico da org B
- **WHEN** agenda da org A pergunta se ele e clinico da unidade X da org A
- **THEN** resposta falso

### Requirement: Permissoes odontologicas

Catalogo SHALL ganhar `dentistry.read` e `dentistry.write` so para clinico, e `dentistry.catalog.manage` so para admin da unidade. Secretario, super admin e paciente MUST NOT receber nenhuma `dentistry.*`. Admin MUST NOT receber `dentistry.read` nem `dentistry.write`.

#### Scenario: Admin sem acesso clinico odonto

- **GIVEN** admin da unidade
- **WHEN** pede o proprio contexto
- **THEN** tem `dentistry.catalog.manage` e nenhuma `dentistry.read`/`dentistry.write`

#### Scenario: Multipapel

- **GIVEN** usuario clinico em U1 e admin em U2
- **WHEN** ativa U2
- **THEN** contexto tem `dentistry.catalog.manage` e nao tem `dentistry.read`

### Requirement: Permissoes financeiras

Catalogo SHALL ter `payments.read` e `payments.write`, concedidas a secretario e admin. Clinico, paciente e super admin MUST NOT receber.

#### Scenario: Clinico le extrato

- **GIVEN** clinico da unidade
- **WHEN** pede `GET /api/payments/ledger`
- **THEN** resposta 403

### Requirement: Permissao de notificacoes

Catalogo SHALL ter `notifications.read`, concedida a todo papel autenticado (paciente, secretario, clinico, admin). Leitura MUST se limitar as notificacoes da propria conta.

#### Scenario: Paciente le as proprias

- **GIVEN** paciente autenticado
- **WHEN** pede `GET /api/notifications`
- **THEN** resposta 200 so com notificacoes dele

### Requirement: Permissoes de plataforma

Catalogo SHALL ganhar `platform.organizations.read`, `platform.organizations.manage`, `platform.audit.read` e `platform.support-access`, concedidas so pela flag global de super admin, lida do banco por requisicao. Papel de unidade MUST NOT conceder `platform.*`. Super admin MUST NOT receber permissao clinica.

#### Scenario: Admin de org tenta plataforma

- **GIVEN** admin de unidade
- **WHEN** chama `/api/platform/organizations`
- **THEN** 403 e negativa auditada

### Requirement: Permissoes de privacidade do titular

Catalogo SHALL ganhar `privacy-requests.manage` (secretario, admin) e `privacy.erase` (so admin). Policy `privacy.self` SHALL exigir conta com paciente vinculado na org ativa. Clinico e super admin MUST NOT receber permissao nova.

#### Scenario: Secretario tenta anonimizar

- **GIVEN** secretario da unidade
- **WHEN** resolve pedido de exclusao
- **THEN** 403 e negativa auditada

#### Scenario: Conta sem paciente vinculado

- **GIVEN** conta sem paciente vinculado na org ativa
- **WHEN** chama `/api/me/privacy`
- **THEN** 403

### Requirement: Permissoes de prontuario

Catalogo SHALL ganhar `medical-records.read` e `medical-records.write`, so para clinico. Secretario, admin, super admin e paciente MUST NOT receber.

#### Scenario: Admin sem acesso clinico

- **GIVEN** admin da unidade
- **WHEN** pede o proprio contexto
- **THEN** nenhuma permissao `medical-records.*`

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

### Requirement: Codigo fixo em conflito de convite

Todo 409 de convite SHALL levar `extensions.code` estavel. Cliente SHALL decidir pelo `code`, nunca pelo `title`.

#### Scenario: Conta paciente aceita convite

- **WHEN** e-mail do convite pertence a conta paciente
- **THEN** resposta 409 com `code = invitation-patient-account`

### Requirement: Registro profissional do clinico

Admin da unidade SHALL registrar CRO e UF do clinico, validar e inativar o registro (RF-IAM-14). Registro novo ou com numero/UF mudado MUST ficar `pending`. Tabela com `tenant_id` e RLS ENABLE + FORCE.

#### Scenario: Validar registro

- **GIVEN** clinico com registro `pending`
- **WHEN** admin valida
- **THEN** status `active` com quem e quando

#### Scenario: Editar volta a pendente

- **GIVEN** registro `active`
- **WHEN** admin muda o numero
- **THEN** status `pending`

#### Scenario: Outra organizacao

- **GIVEN** clinico do tenant A
- **WHEN** admin do tenant B tenta validar
- **THEN** resposta 404

### Requirement: Permissao de registro profissional

Catalogo SHALL ganhar `professional-registries.manage`, so admin da unidade. Secretario, clinico, super admin e paciente MUST NOT receber.

#### Scenario: Clinico tenta validar o proprio registro

- **GIVEN** clinico da unidade
- **WHEN** chama `POST /api/professional-registries/{userId}/validate`
- **THEN** resposta 403 auditada

### Requirement: Slug da organizacao no contexto

`OrganizationDto` devolvido no login, na escolha de org e em `GET /api/me/context` SHALL incluir `slug` da org. Campo MUST vir so para orgs com vinculo do proprio usuario.

#### Scenario: Admin pede contexto

- **GIVEN** admin da org `clinica-sorriso`
- **WHEN** pede contexto
- **THEN** `organization.slug` = `clinica-sorriso`

#### Scenario: Isolamento A x B

- **GIVEN** usuario so da org A
- **WHEN** faz login
- **THEN** lista de orgs nao traz slug da org B
