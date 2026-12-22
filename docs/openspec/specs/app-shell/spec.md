# app-shell Specification

## Purpose

Login, escolha de organizacao, shell com navegacao por papel (menu lateral em `lg`+, bottom bar abaixo), troca de unidade, guards de rota e pagina 403.

## Requirements

### Requirement: Login na tela

Usuario SHALL entrar com e-mail e senha (RF-IAM-02). Erro de credencial MUST ser generico (nao diz se e-mail existe). Conta bloqueada (RF-IAM-10) SHALL mostrar mensagem de bloqueio temporario. Texto so via i18n.

#### Scenario: Credencial errada

- **WHEN** usuario envia senha errada
- **THEN** tela mostra erro generico; campo senha limpo; foco no erro

#### Scenario: Uma org

- **GIVEN** usuario com vinculo em 1 org
- **WHEN** entra
- **THEN** vai direto ao shell na primeira aba do papel

### Requirement: Escolha de organizacao

Usuario com mais de uma org SHALL escolher antes do shell (RF-IAM-15). Troca de org pelo avatar MUST reemitir token e recarregar contexto; nada da org anterior fica na tela.

#### Scenario: Varias orgs

- **GIVEN** `multiorg@`
- **WHEN** entra
- **THEN** ve lista das 2 orgs; escolhe uma; shell abre com dados so dela

### Requirement: Sessao segura

Access token MUST ficar so em memoria. Web: refresh SHALL viver so no cookie httpOnly. Nativo: refresh SHALL ficar em secure storage e ir com `X-Client: native`. 401 SHALL disparar no maximo um refresh por vez; requisicoes em espera reaproveitam o resultado.

#### Scenario: Recarregar pagina

- **GIVEN** sessao web ativa
- **WHEN** usuario recarrega a pagina
- **THEN** app renova em silencio e volta para a mesma rota sem pedir login

#### Scenario: Refresh concorrente

- **GIVEN** access expirado e 3 requisicoes simultaneas
- **WHEN** todas recebem 401
- **THEN** so 1 chamada a `/api/auth/refresh`; as 3 repetem com o token novo

### Requirement: Shell filtrado por permissao

Shell SHALL seguir D-64: abas < 992 px (max 5, excedente em Mais), menu lateral >= 992 px. Destinos SHALL vir das permissoes efetivas de `/me/context` na unidade ativa. Destino sem permissao MUST NOT aparecer em lugar nenhum. Destino ainda nao construido (sem tela real) MUST NOT aparecer no menu nem nas abas; entra quando a change da tela entrar. Rota acessada direto sem permissao SHALL mostrar tela 403. Front so esconde; servidor decide (RNF-SEG-04).

#### Scenario: Secretario nao ve unidades

- **GIVEN** `secretaria@`
- **WHEN** abre o shell ou digita a rota de unidades
- **THEN** sem link de Unidades; rota mostra 403

#### Scenario: Paciente e super admin

- **GIVEN** `paciente@` ou `superadmin@`
- **WHEN** entra
- **THEN** shell mostra so destinos construidos do papel; nenhum destino de equipe

#### Scenario: Destino nao construido escondido

- **GIVEN** `admin@` com permissao para agenda, pacientes e financeiro, ainda sem tela
- **WHEN** abre o shell
- **THEN** menu mostra so Unidades; nenhum item leva a placeholder

### Requirement: Troca de unidade

Usuario com mais de uma unidade SHALL trocar sem novo login (RF-IAM-12): folha inferior no mobile, menu no desktop, papel por unidade visivel. Troca MUST reemitir token e recalcular destinos.

#### Scenario: Papel muda com a unidade

- **GIVEN** `multipapel@` com papeis diferentes em 2 unidades
- **WHEN** troca de unidade
- **THEN** abas passam a ser as dos papeis da unidade nova

### Requirement: Sair

Usuario SHALL sair do aparelho ou de todos (RF-IAM-05). Sair MUST limpar sessao em memoria e storage e voltar ao login.

#### Scenario: Sair de todos

- **WHEN** usuario escolhe "Sair de todos os aparelhos" e confirma
- **THEN** `logout-all` chamado; volta ao login; refresh antigo nao funciona mais
