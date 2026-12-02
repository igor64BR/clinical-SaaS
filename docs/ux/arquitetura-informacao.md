# Arquitetura de informacao

## Shell (D-64)

- `< 992 px`: `ion-tabs` no rodape, max 5 abas. Excedente em "Mais".
- `>= 992 px`: `ion-split-pane`, menu lateral fixo com os mesmos destinos, sem "Mais".
- Cabecalho: organizacao e unidade ativa (troca sem novo login, RF-IAM-12/15), notificacoes, avatar.
- Destinos = uniao dos papeis na unidade ativa. Destino clinico so com papel clinico ativo (secao 3, D-11). Sem destino = sem link em lugar nenhum (UC-08).
- Configuracoes (`W-CFG-01`) fica no menu do avatar para todos: conta, MFA, tema (D-66), sair.

## Destinos por papel

| Destino            | Tela inicial | Paciente | Secretario | Clinico | Admin | Super admin |
| ------------------ | ------------ | :------: | :--------: | :-----: | :---: | :---------: |
| Inicio             | W-HOME-01    |    T1    |     -      |    -    |   -   |      -      |
| Agendar            | W-AGE-01     |    T2    |     -      |    -    |   -   |      -      |
| Minhas consultas   | W-AGE-05     |    T3    |     -      |    -    |   -   |      -      |
| Agenda da unidade  | W-REC-01     |    -     |     T1     |   T2    |  T1   |      -      |
| Minha agenda       | W-CLI-01     |    -     |     -      |   T1    |   -   |      -      |
| Pacientes          | W-PAC-01     |    -     |     T2     |   T3    |  T2   |      -      |
| Servicos           | -            |    -     |     T3     |  Mais   |  T3   |      -      |
| Pagamentos         | -            |    -     |     T4     |  Mais   | Mais  |      -      |
| Indicadores        | -            |    -     |    Mais    |  Mais   |  T4   |      -      |
| Equipe e unidades  | -            |    -     |     -      |    -    | Mais  |      -      |
| Organizacoes       | -            |    -     |     -      |    -    |   -   |     T1      |
| Perfil e convenios | -            |    T4    |     -      |    -    |   -   |      -      |

`T<n>` = posicao da aba no mobile. `Mais` = aba "Mais". `-` = destino inexistente para o papel.
Telas sem ID nesta etapa ficam para changes futuras.

Uniao de papeis (admin + clinico): ordem das abas = Minha agenda, Agenda da unidade, Pacientes, Indicadores, Mais.

Prontuario nao e destino de menu. Entra so pelo contexto: consulta (`W-CLI-02`) ou paciente (`W-PAC-03`, aba visivel so para clinico).

## Mapa de telas desta etapa

```mermaid
flowchart TB
  subgraph Publico
    PUB01[W-PUB-01 Pagina da clinica] --> IAM01[W-IAM-01 Criar conta] --> IAM02[W-IAM-02 Confirme o e-mail]
  end
  subgraph Paciente
    HOME01[W-HOME-01 Inicio] --> AGE05[W-AGE-05 Minhas consultas] --> AGE06[W-AGE-06 Detalhe] --> AGE07[W-AGE-07 Cancelar] --> AGE08[W-AGE-08 Cancelada]
    HOME01 --> AGE01[W-AGE-01 Unidade e profissional] --> AGE02[W-AGE-02 Data e horario] --> AGE03[W-AGE-03 Revisar] --> PAG01[W-PAG-01 Pagamento] --> AGE04[W-AGE-04 Confirmado]
  end
  subgraph Secretario
    REC01[W-REC-01 Agenda da unidade] --> PAC01[W-PAC-01 Buscar paciente] --> PAC02[W-PAC-02 Cadastro rapido]
    PAC01 --> PAC03[W-PAC-03 Ficha do paciente]
    PAC01 --> AGE09[W-AGE-09 Novo agendamento] --> PAG02[W-PAG-02 Cobranca]
  end
  subgraph Clinico
    CLI01[W-CLI-01 Minha agenda] --> CLI02[W-CLI-02 Consulta] --> PRO01[W-PRO-01 Prontuario]
    PRO01 --> PRO02[W-PRO-02 Anamnese]
    PRO01 --> ODO01[W-ODO-01 Odontograma]
    PRO01 --> PRO03[W-PRO-03 Evolucao]
  end
  IAM02 --> AGE01
  PRO01 -.papel nao clinico.-> ERR01[W-ERR-01 Acesso negado]
```

Shell e configuracoes: `W-SHL-01` (mobile), `W-SHL-02` (desktop), `W-CFG-01`.
