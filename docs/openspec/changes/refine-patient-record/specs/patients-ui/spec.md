## ADDED Requirements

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
