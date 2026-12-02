# UX do MVP

Base de UX da etapa 4 (D-60 a D-79). Sem entrevista com usuario real: tudo aqui e hipotese ate validacao pos-MVP (D-61).

| Arquivo                                                | Conteudo                                                                             |
| ------------------------------------------------------ | ------------------------------------------------------------------------------------ |
| [personas.md](personas.md)                             | Proto-personas dos 5 papeis                                                          |
| [jornadas.md](jornadas.md)                             | Jornadas de UC-01, UC-02, UC-03, UC-05, UC-08                                        |
| [arquitetura-informacao.md](arquitetura-informacao.md) | Destinos e navegacao por papel                                                       |
| [wireframes.md](wireframes.md)                         | Especificacao textual por tela, 360 px primeiro                                      |
| [cobertura-requisitos.md](cobertura-requisitos.md)     | Matriz RF, UC e RN para telas mobile e desktop                                       |
| [design-system.md](design-system.md)                   | Tokens, tema claro/escuro, contraste                                                 |
| [../wireframes/README.md](../wireframes/README.md)     | Desenhos por perfil: comum, paciente, secretario, clinico, admin, super-admin (D-78) |

## Regras de uso

- Toda tela tem ID `W-<area>-<nn>`. Jornada, arquitetura de informacao e wireframe usam o mesmo ID.
- Change que implementa tela cita o ID. Tela mudou: wireframe atualizado na mesma change.
- Hipotese de persona = `[H]`. Fato de requisito ou decisao cita o ID (RF, RN, D).
- Texto de UI dentro dos wireframes ja e pt-BR final (UX writing). Vira chave Transloco na implementacao.
- Wireframe nao define cor nem fonte. Isso e do design system.
