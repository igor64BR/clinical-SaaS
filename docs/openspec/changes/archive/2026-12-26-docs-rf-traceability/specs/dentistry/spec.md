## MODIFIED Requirements

### Requirement: Odontograma FDI

Odontograma SHALL (RF-ODO-02) aceitar denticao permanente (11-48) e decidua (51-85). Marcacao SHALL ser por dente inteiro ou faces M, D, O, V, L (O/I e L/P so rotulo). Tipo SHALL ser condicao da legenda fixa ou procedimento do catalogo da unidade. Dente ou face invalida MUST responder 400.

#### Scenario: Carie em face oclusal

- **GIVEN** clinico em escopo e evolucao E sua do paciente
- **WHEN** envia lancamento dente 36, faces [O], condicao `caries`, evolucao E
- **THEN** resposta 201 e odontograma mostra carie em 36-O

#### Scenario: Dente inexistente

- **GIVEN** clinico em escopo
- **WHEN** envia lancamento dente 19
- **THEN** resposta 400 com erro no campo `tooth`

#### Scenario: Ausente com face

- **GIVEN** clinico em escopo
- **WHEN** envia condicao `missing` com faces [M]
- **THEN** resposta 400

#### Scenario: Denticao decidua

- **GIVEN** lancamento no dente 55
- **WHEN** clinico pede odontograma `dentition=deciduous`
- **THEN** 55 aparece com a marcacao
