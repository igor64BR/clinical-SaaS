## MODIFIED Requirements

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
