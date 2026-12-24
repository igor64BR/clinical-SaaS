# notifications-ui Specification

## Purpose

Sino com contador, central de notificacoes e conexao em tempo real no front. Reconecta sozinho.

## Requirements

### Requirement: Sino com contador

Shell SHALL mostrar sino com numero de nao lidas para usuario com `notifications.read` e tenant ativo. Acima de 99 SHALL mostrar `99+`. Sem tenant SHALL NOT mostrar sino nem conectar no hub.

#### Scenario: Nao lidas

- **GIVEN** usuario com 3 nao lidas
- **WHEN** abre o app
- **THEN** sino mostra 3 e leitor de tela le "Notificacoes, 3 nao lidas"

### Requirement: Central de notificacoes

Central SHALL listar notificacoes da conta, paginadas, mais novas primeiro. Toque SHALL marcar lida. "Marcar todas como lidas" SHALL zerar contador.

#### Scenario: Marcar lida

- **GIVEN** notificacao nao lida
- **WHEN** usuario toca nela
- **THEN** item perde marcador e contador cai 1

### Requirement: Tempo real e reconexao

App SHALL manter conexao SignalR enquanto logado, reconectar sozinho e reconectar ao trocar token. Ao reconectar SHALL buscar contador de novo.

#### Scenario: Notificacao chega

- **GIVEN** app aberto
- **WHEN** hub envia `notification`
- **THEN** contador sobe 1 e toast mostra titulo

#### Scenario: Troca de unidade

- **GIVEN** conectado na unidade A
- **WHEN** usuario troca para unidade B
- **THEN** conexao reinicia com token novo e passa a receber eventos de B, nao de A
