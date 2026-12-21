## MODIFIED Requirements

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
- **THEN** menu mostra so Inicio e Unidades; nenhum item leva a placeholder
