# patients-ui Specification

## Purpose

Telas de pacientes: lista paginada com busca em cards, cadastro, edicao e ficha. Mobile-first 360, troca de layout em lg.

## Requirements

### Requirement: Lista e busca de pacientes

Equipe com `patients.read` SHALL buscar paciente por nome, CPF ou celular em um campo (RF-PAC-08). Sem termo, lista SHALL mostrar mais recentes (`GET /api/patients` sem `q`). Lista MUST carregar 10 itens por vez e seguir `nextCursor` em rolagem infinita (prefetch no 5o item da ultima pagina) e botao "Carregar mais". Lista MUST mostrar estados vazio, sem resultado, carregando e erro. Termo SHALL ficar na URL. Item MUST ser card flutuante; menor MUST ter selo "Menor" na linha do nome.

#### Scenario: Busca por CPF

- **GIVEN** secretario e paciente com CPF X na org
- **WHEN** digita X com ou sem mascara
- **THEN** lista mostra o paciente

#### Scenario: Sem termo mostra recentes

- **GIVEN** secretario abre lista sem termo
- **WHEN** `GET /api/patients` responde `{ items, nextCursor }`
- **THEN** secao "Mais recentes" mostra os itens; 5o item da ultima pagina entrar na tela pede a proxima pagina com `cursor`; `nextCursor` nulo encerra

#### Scenario: Sem permissao

- **GIVEN** usuario sem `patients.read`
- **WHEN** abre `/patients`
- **THEN** ve acesso negado e destino some do menu

### Requirement: Cadastro e edicao

Equipe com `patients.write` SHALL cadastrar e editar paciente (RF-PAC-02). Formulario MUST validar como o back e mostrar erro por campo vindo do ProblemDetails. CPF MUST ficar so leitura na edicao comum.

#### Scenario: CPF duplicado

- **WHEN** back responde 409 ao salvar
- **THEN** erro aparece no campo CPF sem repetir o numero; demais campos preservados

### Requirement: Responsavel legal na tela

Cadastro de menor de 18 anos MUST exigir responsavel legal escolhido antes de salvar (RF-PAC-03, RN-37). Ficha SHALL mostrar status do vinculo e permitir conferir documento so com `patients.change-document`. Ultimo responsavel de menor MUST NOT ter acao de remover.

#### Scenario: Menor sem responsavel

- **GIVEN** nascimento ha menos de 18 anos
- **WHEN** equipe tenta salvar sem responsavel
- **THEN** salvar bloqueado com erro no bloco responsavel

#### Scenario: Conferir documento

- **GIVEN** secretario e vinculo pendente
- **WHEN** confere e confirma
- **THEN** selo vira conferido

### Requirement: Troca de CPF

Acao de corrigir CPF SHALL aparecer so com `patients.change-document` (secretario, admin) e MUST pedir confirmacao (RF-PAC-04).

#### Scenario: Clinico nao troca CPF

- **GIVEN** clinico na ficha
- **THEN** acao de corrigir CPF nao aparece

### Requirement: Layout e texto

Telas SHALL nascer em 360 px e usar lista + ficha lado a lado em 1280 px (D-64). Todo texto MUST vir de `pt-BR.json`. Telas MUST passar axe sem violacao em claro e escuro.

#### Scenario: Desktop

- **GIVEN** viewport 1280 px
- **WHEN** equipe escolhe paciente na lista
- **THEN** ficha abre ao lado sem sair da lista

### Requirement: Responsavel como item de lista

Ficha SHALL mostrar cada responsavel com o mesmo item de lista de pacientes (card flutuante). Estado "Documento pendente" e acao "Conferir documento" MUST ficar dentro do item. Acao so com `patients.change-document`.

#### Scenario: Responsavel pendente

- **GIVEN** menor com responsavel pendente e secretario
- **WHEN** abre a ficha
- **THEN** responsavel aparece como card da lista com selo pendente e botao "Conferir documento"

### Requirement: Dados editaveis na ficha

Bloco Dados SHALL usar rotulo "Nascimento" e lapis ao lado de CPF, Nascimento e Celular. Lapis do CPF SHALL abrir correcao de CPF so com `patients.change-document`. Lapis de Nascimento e Celular SHALL abrir edicao so com `patients.write`. Botao "Corrigir CPF" e icones ligar/WhatsApp MUST NOT existir. Alvo >= 44 px.

#### Scenario: Clinico sem lapis de CPF

- **GIVEN** clinico na ficha
- **THEN** lapis do CPF nao aparece

### Requirement: Celular com menu de contato

Celular SHALL ser link com sublinhado que abre o menu de contato do design system. `tel:` e `wa.me` MUST NOT levar texto pre-preenchido nem dado clinico.

#### Scenario: Celular no 360 px

- **GIVEN** viewport 360 px
- **WHEN** toca no celular
- **THEN** action sheet com Ligar e Enviar WhatsApp

### Requirement: Cadastro e edicao em abas

Novo e Editar paciente SHALL usar abas: Dados pessoais, Responsavel (so menor novo) e Endereco. Erro em aba oculta SHALL abrir a aba e focar o campo.

#### Scenario: Menor sem responsavel

- **GIVEN** menor novo, aba Dados pessoais aberta, sem responsavel
- **WHEN** salva
- **THEN** aba Responsavel abre com erro e indicador

### Requirement: Data de nascimento em formato brasileiro

Data de nascimento SHALL usar campo de texto com mascara `appMask="date"` (dd/mm/aaaa) e dica visivel `Formato dd/mm/aaaa` (placeholder nao: text-field usa rotulo flutuante). Input date nativo MUST NOT ser usado (mostra formato do locale do navegador, ex.: mm/dd/yyyy). API segue recebendo `yyyy-MM-dd`.

#### Scenario: Digitar data de nascimento

- **WHEN** usuario digita 05102010 em Data de nascimento
- **THEN** campo mostra 05/10/2010
- **AND** pedido para API leva 2010-10-05
