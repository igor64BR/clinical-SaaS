## ADDED Requirements

### Requirement: Destino unico de indicadores

Menu SHALL ter um destino `indicadores` ("Indicadores", permissao `indicators.read`) para secretario, clinico e admin, no lugar de Painel, Indicadores operacionais e Meus indicadores. Tab do admin MUST usar `indicadores`.

#### Scenario: Multipapel sem duplicata

- **GIVEN** usuario clinico e admin
- **WHEN** abre o menu
- **THEN** ve um so item Indicadores
