# medical-records-ui Specification

## Purpose

Telas do prontuario (Angular + Ionic, 360 px primeiro): lista, evolucao, adendo, anamnese. Acao so para papel clinico. 403 vira tela sem acesso, sem vazar dado.

## Requirements

### Requirement: Entrada no prontuario

Botao Prontuario SHALL aparecer na ficha do paciente e no detalhe da consulta so quando contexto da unidade ativa tem `medical-records.read`. Rota direta sem permissao MUST mostrar tela sem acesso, sem dado clinico.

#### Scenario: Secretario na ficha

- **GIVEN** secretario na ficha do paciente
- **WHEN** tela carrega
- **THEN** botao Prontuario nao existe

#### Scenario: Secretario digita a URL

- **GIVEN** secretario
- **WHEN** abre `/app/pacientes/{P}/prontuario`
- **THEN** ve "Voce nao tem acesso a este prontuario" e nenhum registro

### Requirement: Tela do prontuario

Clinico em escopo SHALL ver cabecalho do paciente, alertas clinicos no topo, resumo da anamnese atual e evolucoes mais nova primeiro com autor, unidade e data/hora no fuso da unidade, paginadas.

#### Scenario: Prontuario vazio

- **GIVEN** paciente sem registro clinico
- **WHEN** clinico abre prontuario
- **THEN** mostra "Nenhum registro clinico ainda" com acoes Nova evolucao e Preencher anamnese

#### Scenario: Alergia no topo

- **GIVEN** anamnese atual com alergia a penicilina
- **WHEN** clinico abre prontuario
- **THEN** alerta de alergia aparece antes de qualquer outro bloco

### Requirement: Detalhe da evolucao

Clinico SHALL abrir evolucao e ver texto completo, autor, data/hora, consulta vinculada e adendos em ordem cronologica.

#### Scenario: Deep link

- **GIVEN** URL de evolucao valida
- **WHEN** clinico em escopo abre
- **THEN** ve evolucao com adendos

### Requirement: Nova evolucao

Clinico SHALL registrar evolucao com texto obrigatorio e consulta opcional. Vindo da agenda, consulta MUST vir pre-selecionada. Sair com texto nao salvo MUST pedir confirmacao.

#### Scenario: Texto vazio

- **GIVEN** formulario sem texto
- **WHEN** clinico salva
- **THEN** campo mostra "Descreva a evolucao" e nada e enviado

#### Scenario: Salva e volta

- **GIVEN** texto preenchido
- **WHEN** clinico salva
- **THEN** volta ao prontuario com a evolucao no topo da lista

### Requirement: Correcao por adendo

Evolucao (RF-PRO-05) MUST NOT ter acao de editar ou apagar. So autor SHALL ver Adicionar adendo, com motivo e texto obrigatorios.

#### Scenario: Outro clinico

- **GIVEN** evolucao do clinico X
- **WHEN** clinico Y abre detalhe
- **THEN** acao Adicionar adendo nao aparece

#### Scenario: Autor adenda

- **GIVEN** autor no detalhe
- **WHEN** envia motivo e texto
- **THEN** adendo aparece abaixo da evolucao e texto original segue igual

### Requirement: Anamnese por template

Formulario SHALL ser gerado do template da especialidade. Salvar (RF-PRO-02) MUST criar nova versao; historico SHALL listar versoes anteriores. Template provisorio MUST mostrar selo.

#### Scenario: Template provisorio

- **GIVEN** template com `isProvisional`
- **WHEN** clinico abre anamnese
- **THEN** ve selo "Modelo provisorio"

#### Scenario: Conflito de versao

- **GIVEN** outro clinico salvou versao nova
- **WHEN** salvar retorna 409
- **THEN** aviso de versao mais nova e dados recarregados
