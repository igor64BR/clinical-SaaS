## MODIFIED Requirements

### Requirement: Shell filtrado por permissao

Shell SHALL seguir D-64: abas < 992 px (max 5, excedente em Mais), menu lateral >= 992 px. Destinos SHALL vir das permissoes efetivas de `/me/context` na unidade ativa. Destino sem permissao MUST NOT aparecer em lugar nenhum. Destino ainda nao construido (sem tela real) MUST NOT aparecer no menu nem nas abas; entra quando a change da tela entrar. Entrada no shell SHALL abrir primeiro destino construido permitido; sem nenhum, SHALL abrir tela Inicio neutra (org e unidade ativa, frase curta), nunca 403. Rota digitada direto sem permissao SHALL mostrar tela 403. Front so esconde; servidor decide (RNF-SEG-04).

#### Scenario: Secretario nao ve unidades

- **GIVEN** `secretaria@`
- **WHEN** abre o shell ou digita a rota de unidades
- **THEN** sem link de Unidades; entrada abre Inicio; rota digitada mostra 403

#### Scenario: Paciente, clinico e super admin

- **GIVEN** `paciente@`, `clinico@` ou `superadmin@`, sem destino construido
- **WHEN** entra
- **THEN** shell abre Inicio; nenhum destino de equipe; sem 403

#### Scenario: Destino nao construido escondido

- **GIVEN** `admin@` com permissao para agenda, pacientes e financeiro, ainda sem tela
- **WHEN** abre o shell
- **THEN** entrada abre Unidades; menu mostra so Unidades; nenhum item leva a placeholder
