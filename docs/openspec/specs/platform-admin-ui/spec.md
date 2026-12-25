# platform-admin-ui Specification

## Purpose

Telas do super admin: painel, organizacoes, convite, suspensao, acesso de suporte e auditoria da plataforma, sem dado clinico.

## Requirements

### Requirement: Navegacao do super admin

Conta de plataforma SHALL ver so destinos de plataforma (Organizacoes, Painel, Auditoria) e cair no Painel ao entrar. SHALL NOT ver seletor de org/unidade, sino nem destino de equipe. Conta de equipe ou paciente SHALL NOT ver destinos de plataforma; URL direta SHALL levar a "sem permissao".

#### Scenario: Super admin entra

- **GIVEN** `superadmin@` autenticado
- **WHEN** login conclui
- **THEN** app abre Painel com abas Organizacoes, Painel, Auditoria

#### Scenario: Equipe tenta URL de plataforma

- **GIVEN** `admin@` autenticado
- **WHEN** abre `/app/organizacoes`
- **THEN** ve "sem permissao" e nenhuma chamada a `/api/platform/*` sai com sucesso

### Requirement: Organizacoes

Super admin SHALL listar, buscar e filtrar orgs por status, criar org com convite do primeiro admin e abrir detalhe. CNPJ SHALL ser mascarado e validado (digito) antes do envio. Conflito de CNPJ ou slug SHALL aparecer no campo.

#### Scenario: Criar org

- **GIVEN** form valido
- **WHEN** super admin envia
- **THEN** ve confirmacao com e-mail do admin e validade do convite em pt-BR

#### Scenario: Slug em uso

- **GIVEN** slug ja usado
- **WHEN** envia
- **THEN** campo slug mostra "Endereco ja em uso" e form segue preenchido

### Requirement: Suspender e reativar

Suspender e reativar SHALL exigir motivo de no minimo 10 caracteres e confirmar consequencia. Org suspensa SHALL mostrar banner com data e acao Reativar.

#### Scenario: Suspender

- **GIVEN** org ativa
- **WHEN** super admin confirma com motivo valido
- **THEN** status vira Suspensa, banner aparece e auditoria ganha evento

#### Scenario: Motivo curto

- **GIVEN** motivo com 5 caracteres
- **WHEN** dialogo aberto
- **THEN** botao Suspender segue desabilitado com dica de tamanho

### Requirement: Acesso de suporte

Acesso de suporte SHALL pedir motivo (min 10), mostrar banner com motivo e aviso de registro, e listar so unidades e equipe. Resultado SHALL NOT ser guardado no cliente; sair da tela SHALL descartar.

#### Scenario: Reabrir suporte

- **GIVEN** suporte aberto e usuario saiu da tela
- **WHEN** volta ao suporte
- **THEN** motivo e pedido de novo

### Requirement: Auditoria e painel

Painel SHALL mostrar so contagens da plataforma. Auditoria SHALL listar eventos mais novos primeiro com filtro por org, tipo e periodo (dd/mm/aaaa), acao em texto pt-BR, sem conteudo clinico.

#### Scenario: Filtrar por org

- **GIVEN** auditoria aberta a partir do detalhe da org X
- **WHEN** lista carrega
- **THEN** so eventos da org X aparecem e filtro mostra X
