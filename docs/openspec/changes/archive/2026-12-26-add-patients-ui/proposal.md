> Gate 1 aprovado. Gate 2: sem termo lista mais recentes da API, rolagem infinita por cursor (ver design.md).

## Why

`add-patients-api` (PR #25) entregou cadastro, busca e responsavel legal no back. Falta tela. Sem tela, secretario nao cadastra paciente e Agenda nao tem de quem marcar (D-93, D-96).

## What Changes

- Destino "Pacientes" no shell para equipe (`patients.read`). Some para quem nao tem permissao.
- Lista com busca em um campo so: nome, CPF ou celular (RF-PAC-08). Sem termo: mais recentes. Rolagem infinita, 10 por vez, prefetch no 5o item. Estado vazio, sem resultado, erro, carregando.
- Ficha do paciente: dados cadastrais, responsaveis com status (pendente / conferido), icones inline de ligar, WhatsApp e editar ao lado do celular (RF-PAC-18).
- Tela inicial por papel (delta app-shell).
- Cadastro e edicao: nome, nome social, CPF, nascimento, e-mail, celular, endereco opcional. Mascara CPF/celular (`appMask`). Validacao igual ao back; erro por campo vindo do ProblemDetails; 409 de CPF duplicado vira erro no campo CPF sem eco.
- Menor de 18 anos: escolher responsavel legal (busca de paciente existente) obrigatorio antes de salvar (RF-PAC-03, RN-37). Responsavel ainda nao cadastrado: cadastrar na hora.
- Responsavel na ficha: adicionar, remover (ultimo de menor nao sai), conferir documento (`patients.change-document`).
- Troca de CPF: acao separada na ficha, so com `patients.change-document` (secretario, admin), com confirmacao (RF-PAC-04). Na edicao comum CPF fica so leitura.
- Texto todo em `pt-BR.json` (Transloco). Layout 360 px primeiro; 1280 px com lista + ficha lado a lado (D-64). Tema claro e escuro.
- Testes: Vitest (componentes, servico, validacao), Playwright contra compose + seed (fluxos de secretario e clinico, menor com responsavel, troca de CPF negada a clinico), axe sem violacao.

## Fora desta change

- Autocadastro, aceite de termos, convite de conta, convenios, cartoes, historico, LGPD export/exclusao (ja decidido em `add-patients-api`).
- Mudanca de back-end. Se faltar campo no contrato, vira change propria.

## Capabilities

### New Capabilities

- `patients-ui`: lista, busca, ficha, cadastro, edicao, responsavel legal, troca de CPF.

### Modified Capabilities

- `app-shell`: destino Pacientes passa a aparecer para equipe.

## Impact

- Requisitos: RF-PAC-02 (tela), RF-PAC-03, RF-PAC-04, RF-PAC-08, RF-PAC-18, RN-37.
- Decisoes: D-45, D-64, D-85, D-93, D-96, D-98.
- Codigo: so `front-end/` (rotas, paginas, servico sobre cliente gerado, i18n, e2e). Sem dependencia nova.
