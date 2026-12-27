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

Shell SHALL seguir D-64: abas < 992 px (max 5, excedente em Mais), menu lateral >= 992 px. Destinos SHALL vir das permissoes efetivas de `/me/context` na unidade ativa. Destino sem permissao MUST NOT aparecer em lugar nenhum. Destino nao construido MUST NOT aparecer no menu nem nas abas. Rota digitada sem permissao SHALL mostrar 403. Front so esconde; servidor decide (RNF-SEG-04).

#### Scenario: Secretario nao ve unidades

- **GIVEN** `secretaria@`
- **WHEN** abre o shell ou digita a rota de unidades
- **THEN** sem link de Unidades; rota digitada mostra 403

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

### Requirement: Entrada sem 403

Entrada no shell SHALL abrir destino inicial do papel: secretario -> Pacientes; clinico -> Agenda; admin -> Painel. Varios papeis: precedencia clinico > admin > secretario. Destino inicial ainda nao construido ou sem permissao SHALL cair na tela Inicio neutra (org, unidade ativa, frase curta). Paciente e plataforma SHALL abrir primeiro destino construido permitido, senao Inicio. Entrada MUST NOT cair em 403.

#### Scenario: Secretario entra em Pacientes

- **GIVEN** `secretaria@` com `patients.read`
- **WHEN** entra
- **THEN** abre Pacientes

#### Scenario: Destino do papel ainda nao construido

- **GIVEN** `clinico@` (Agenda nao construida)
- **WHEN** entra
- **THEN** abre Inicio; sem 403

#### Scenario: Perfil sem destino construido

- **GIVEN** `paciente@` ou `superadmin@`
- **WHEN** entra
- **THEN** abre Inicio; sem 403

#### Scenario: Admin com Unidades

- **GIVEN** `admin@` (Painel nao construido; Unidades construida)
- **WHEN** entra
- **THEN** abre Inicio, nao Unidades; Unidades segue no menu

### Requirement: Login centralizado com fundo

Tela de login SHALL centralizar o card do formulario na vertical e na horizontal, em 360 px e em 1280 px. Fundo SHALL ser imagem propria (SVG local, sem hotlink), com variante clara e escura. Formulario MUST ficar sobre superficie opaca, sem depender da imagem para contraste.

#### Scenario: Centralizado nos dois tamanhos

- **WHEN** usuario abre `/entrar` em 360 px ou 1280 px
- **THEN** card fica no meio da altura; fundo aparece nas margens

#### Scenario: Tema escuro

- **GIVEN** tema escuro ativo
- **WHEN** usuario abre `/entrar`
- **THEN** fundo usa variante escura; texto do card segue com contraste AA

### Requirement: Destinos da agenda construidos

Destinos Agenda e Minha agenda SHALL aparecer como construidos para quem tem `scheduling.read`; Minha agenda so para clinico.

#### Scenario: Clinico ve Minha agenda

- **GIVEN** clinico com `scheduling.read`
- **WHEN** abre o shell
- **THEN** menu mostra Agenda e Minha agenda

### Requirement: Destino prontuario por contexto

Shell SHALL expor prontuario so como acao dentro de paciente e consulta, nunca como item de menu global, e so para contexto com `medical-records.read`.

#### Scenario: Clinico na consulta

- **GIVEN** clinico no detalhe da consulta
- **WHEN** tela carrega
- **THEN** acao Abrir prontuario leva ao prontuario do paciente com a consulta pre-selecionada para nova evolucao

### Requirement: Destino Pacientes

Shell SHALL mostrar destino Pacientes para quem tem `patients.read` e MUST esconder para os demais.

#### Scenario: Secretario ve Pacientes

- **GIVEN** secretario logado
- **THEN** menu mostra Pacientes

### Requirement: Barra inferior para todos os papeis

Shell abaixo de lg SHALL mostrar barra inferior de abas para todo papel com destino, conforme design system "Barra inferior".

#### Scenario: Secretaria no 360

- **GIVEN** secretaria em 360 px
- **WHEN** shell renderiza
- **THEN** barra inferior visivel com abas de largura igual

### Requirement: Tab ativa segue a origem da consulta

Consulta aberta pela Minha agenda SHALL manter a tab Minha agenda ativa e voltar para ela.

#### Scenario: Clinico abre consulta pela Minha agenda

- **GIVEN** clinico na Minha agenda
- **WHEN** toca numa consulta
- **THEN** URL fica em /app/minha-agenda/:id, tab Minha agenda ativa e voltar leva a Minha agenda

### Requirement: Nome da organizacao truncado no header

Header SHALL mostrar nome da organizacao em uma linha, com reticencias quando nao cabe, sem empurrar seletor de unidade.

#### Scenario: Nome longo em 360 px

- **WHEN** organizacao tem nome maior que o espaco do header em 360 px
- **THEN** nome aparece em uma linha com reticencias e nome completo fica no rotulo acessivel
