# Arquitetura de informacao

## Shell (D-64)

- `< 992 px`: `ion-tabs` no rodape, max 5 abas. Excedente em "Mais".
- `>= 992 px`: `ion-split-pane`, menu lateral fixo com os mesmos destinos, sem "Mais".
- Cabecalho: organizacao e unidade ativa (troca sem novo login, RF-IAM-12/15, `W-IAM-13`), central de notificacoes (`W-NOT-02`), avatar.
- Destinos = uniao dos papeis na unidade ativa. Destino clinico so com papel clinico ativo (secao 3, D-11). Sem destino = sem link em lugar nenhum (UC-08).
- Configuracoes (`W-CFG-01`) fica no menu do avatar para todos: conta, seguranca e MFA (`W-CFG-02`), sessoes (`W-CFG-03`), notificacoes (`W-NOT-01`), privacidade e dados (`W-PAC-13`), tema (D-66), sair deste aparelho e de todos.
- Super admin tem 3 abas (Organizacoes, Plataforma, Auditoria). Nenhum destino de paciente nem clinico.

## Destinos por papel

`T<n>` = posicao da aba no mobile. `Mais` = aba "Mais". `Av` = menu do avatar. `Org` = dentro da organizacao. `-` = destino inexistente para o papel.

| Destino                                | Tela inicial | Paciente | Secretario | Clinico | Admin | Super admin |
| -------------------------------------- | ------------ | :------: | :--------: | :-----: | :---: | :---------: |
| Inicio                                 | W-HOME-01    |    T1    |     -      |    -    |   -   |      -      |
| Agendar                                | W-AGE-01     |    T2    |     -      |    -    |   -   |      -      |
| Minhas consultas                       | W-AGE-05     |    T3    |     -      |    -    |   -   |      -      |
| Perfil, convenios, cartoes             | W-PAC-04     |    T4    |     -      |    -    |   -   |      -      |
| Meus pagamentos                        | W-PAG-07     |    T4    |     -      |    -    |   -   |      -      |
| Meu historico e receitas               | W-PAC-17     |    T4    |     -      |    -    |   -   |      -      |
| Agenda da unidade                      | W-REC-01     |    -     |     T1     |   T2    |  T1   |      -      |
| Minha agenda                           | W-CLI-01     |    -     |     -      |   T1    |   -   |      -      |
| Pacientes                              | W-PAC-01     |    -     |     T2     |   T3    |  T2   |      -      |
| Servicos                               | W-CAT-01     |    -     |     T3     |  Mais   |  T3   |      -      |
| Caixa e pagamentos                     | W-PAG-08     |    -     |     T4     |  Mais   | Mais  |      -      |
| Indicadores operacionais (sem receita) | W-IND-07     |    -     |    Mais    |    -    |   -   |      -      |
| Meus indicadores (clinico)             | W-IND-08     |    -     |     -      |  Mais   |   -   |      -      |
| Meu perfil e contato (clinico)         | W-IAM-24     |    -     |     -      |  Mais   |   -   |      -      |
| Indicadores (dashboard)                | W-IND-01     |    -     |     -      |    -    |  T4   |      -      |
| Orcamentos (valor e status)            | W-ODO-12     |    -     |    Mais    |    -    |   -   |      -      |
| Bloqueios por faltas                   | W-AGE-25     |    -     |    Mais    |    -    | Mais  |      -      |
| Expediente e excecoes                  | W-AGE-27     |    -     |    Mais    |  Mais   | Mais  |      -      |
| Calendario externo                     | W-AGE-30     |    -     |    Mais    |  Mais   | Mais  |      -      |
| Procedimentos (catalogo)               | W-ODO-15     |    -     |     -      |  Mais   | Mais  |      -      |
| Unidades e politicas                   | W-ORG-01     |    -     |     -      |    -    | Mais  |      -      |
| Equipe e convites                      | W-IAM-19     |    -     |     -      |    -    | Mais  |      -      |
| Conta de recebimento                   | W-ORG-05     |    -     |     -      |    -    | Mais  |      -      |
| Pagina publica, QR e marca             | W-ORG-06     |    -     |     -      |    -    | Mais  |      -      |
| Auditoria da unidade                   | W-AUD-01     |    -     |     -      |    -    | Mais  |      -      |
| Conciliacao                            | W-PAG-11     |    -     |     -      |    -    | Mais  |      -      |
| Organizacoes                           | W-SUP-01     |    -     |     -      |    -    |   -   |     T1      |
| Painel da plataforma                   | W-SUP-06     |    -     |     -      |    -    |   -   |     T2      |
| Auditoria da plataforma                | W-AUD-03     |    -     |     -      |    -    |   -   |     T3      |
| Acesso de suporte                      | W-SUP-07     |    -     |     -      |    -    |   -   |     Org     |
| Notificacoes                           | W-NOT-02     |    Av    |     Av     |   Av    |  Av   |     Av      |
| Configuracoes e seguranca              | W-CFG-01     |    Av    |     Av     |   Av    |  Av   |     Av      |

Notas:

- Mobile do clinico mostra 4 abas: Agenda (minha), Unidade, Pacientes, Mais (`W-CLI-01`). Admin e secretario: 5 abas (`W-SHL-01`). Rotulos curtos para caber em 360 px: aba de indicadores do admin = "Painel"; aba "Agenda" do clinico = Minha agenda.
- Admin herda do secretario: o que nao cabe nas abas fica em Mais > Operacao (`W-ADM-01`).
- Metricas por papel (RF-IND-10): secretario = unidade, sem receita nem ticket medio (`W-IND-07`); clinico = agendadas, realizadas, canceladas e faltas da unidade, ocupacao propria + unidade, receita, ticket medio e novos pacientes so proprios (`W-IND-08`, `W-IND-10`; `W-CLI-03` e a aba Mais do clinico); admin = tudo da unidade (`W-IND-01`, `W-IND-09`); super admin = plataforma (`W-SUP-06`).
- Contatos rapidos (D-76): paciente ve Ligar e WhatsApp da unidade (e do clinico, se ele divulgar, `W-IAM-24`); equipe tem Ligar e WhatsApp na ficha, busca, consulta e agenda. WhatsApp = link wa.me, fora do canal de notificacao (D-37).
- Admin e super admin nunca recebem destino de prontuario. Indicador clinico so agregado, com supressao k < 5 (`W-IND-05`, RN-30).
- Uniao de papeis (admin + clinico): ordem das abas = Agenda (minha), Unidade, Pacientes, Indicadores, Mais.
- Prontuario nao e destino de menu. Entra so pelo contexto: consulta (`W-CLI-02`) ou paciente (`W-PAC-03`, aba visivel so para clinico). Orcamento aprovado e agendamento de sessoes: secretario ve so valor e status (`W-ODO-13`).
- Antes do menu: acesso e sessao (`W-IAM-03` a `W-IAM-18`), escolha de organizacao (`W-IAM-12`) e termos novos (`W-IAM-17`).

## Mapa de telas

Fluxos desenhados com setas em `docs/wireframes/*.excalidraw` (um arquivo por perfil, D-78), por area. Lista completa de telas, mobile e desktop, em [cobertura-requisitos.md](cobertura-requisitos.md).

<!-- gen:mapa:inicio -->

```mermaid
flowchart LR
  subgraph G0["Acesso e sessao"]
    WIAM03["W-IAM-03 Entrar"] --> WIAM04["W-IAM-04 Entrar: senha incorreta"]
    WIAM04["W-IAM-04 Entrar: senha incorreta"] --> WIAM05["W-IAM-05 Entrar: acesso bloqueado"]
    WIAM06["W-IAM-06 Esqueci a senha"] --> WIAM07["W-IAM-07 Link enviado"]
    WIAM07["W-IAM-07 Link enviado"] --> WIAM08["W-IAM-08 Nova senha"]
    WIAM10["W-IAM-10 Ativar verificacao em duas etapas"] --> WIAM11["W-IAM-11 Codigo de verificacao"]
    WIAM11["W-IAM-11 Codigo de verificacao"] --> WIAM12["W-IAM-12 Escolher organizacao"]
    WIAM12["W-IAM-12 Escolher organizacao"] --> WIAM13["W-IAM-13 Trocar unidade"]
    WIAM14["W-IAM-14 Aceitar convite"] --> WIAM15["W-IAM-15 Registro profissional"]
  end
  subgraph G1["Paciente: perfil, convenios e cartoes"]
    WPAC04["W-PAC-04 Perfil"] --> WPAC05["W-PAC-05 Dados pessoais"]
    WPAC06["W-PAC-06 Dependentes"] --> WPAC07["W-PAC-07 Adicionar dependente"]
    WPAC08["W-PAC-08 Convenios"] --> WPAC09["W-PAC-09 Novo convenio"]
    WPAC10["W-PAC-10 Cartoes salvos"] --> WPAC11["W-PAC-11 Novo cartao"]
  end
  subgraph G2["Paciente: privacidade e dados (UC-11)"]
    WPAC13["W-PAC-13 Privacidade e dados"] --> WPAC14["W-PAC-14 Exportar meus dados"]
    WPAC15["W-PAC-15 Excluir conta"] --> WPAC16["W-PAC-16 Pedido de exclusao registrado"]
  end
  subgraph G3["Paciente: historico, pagamentos e documentos"]
    WNOT02["W-NOT-02 Central de notificacoes"] --> WNOT01["W-NOT-01 Preferencias de notificacao"]
    WNOT01["W-NOT-01 Preferencias de notificacao"] --> WNOT03["W-NOT-03 WhatsApp: aceite"]
  end
  subgraph G4["Configuracoes e seguranca"]
    WCFG02["W-CFG-02 Seguranca"] --> WCFG03["W-CFG-03 Sair de todos os aparelhos"]
  end
  subgraph G5["Paciente: remarcar, pagar e estados da consulta"]
    WAGE11["W-AGE-11 Remarcar: novo horario"] --> WAGE12["W-AGE-12 Remarcar: revisar"]
    WPAG03["W-PAG-03 Pagamento com cartao"] --> WPAG04["W-PAG-04 Pagamento recusado"]
    WPAG04["W-PAG-04 Pagamento recusado"] --> WPAG05["W-PAG-05 Horario expirado"]
  end
  subgraph G6["Secretario: consultas, conflitos e bloqueios"]
    WAGE19["W-AGE-19 Detalhe da consulta (secretario)"] --> WAGE20["W-AGE-20 Remarcar (secretario)"]
    WAGE21["W-AGE-21 Cancelar (secretario)"] --> WAGE22["W-AGE-22 Registrar falta"]
    WAGE22["W-AGE-22 Registrar falta"] --> WAGE23["W-AGE-23 Reverter falta"]
    WAGE25["W-AGE-25 Pacientes bloqueados"] --> WAGE26["W-AGE-26 Desbloquear paciente"]
  end
  subgraph G7["Secretario: caixa e pagamentos"]
    WPAG08["W-PAG-08 Caixa"] --> WPAG09["W-PAG-09 Registrar pagamento no balcao"]
    WPAG09["W-PAG-09 Registrar pagamento no balcao"] --> WPAG10["W-PAG-10 Estornar pagamento"]
  end
  subgraph G8["Secretario: servicos, expediente e calendarios"]
    WCAT09["W-CAT-09 Desabilitar: motivo obrigatorio"] --> WCAT10["W-CAT-10 Desabilitar: preenchido"]
    WCAT10["W-CAT-10 Desabilitar: preenchido"] --> WCAT11["W-CAT-11 Servico desabilitado"]
    WCAT02["W-CAT-02 Servico: dados"] --> WCAT07["W-CAT-07 Servico: materiais e preco"]
    WCAT07["W-CAT-07 Servico: materiais e preco"] --> WCAT03["W-CAT-03 Servico: regras"]
    WAGE27["W-AGE-27 Expediente do clinico"] --> WAGE28["W-AGE-28 Excecoes de expediente"]
    WAGE28["W-AGE-28 Excecoes de expediente"] --> WAGE29["W-AGE-29 Nova excecao"]
    WAGE30["W-AGE-30 Calendario externo"] --> WAGE31["W-AGE-31 Conectar calendario"]
    WAGE31["W-AGE-31 Conectar calendario"] --> WAGE32["W-AGE-32 Calendario: reconectar"]
  end
  subgraph G9["Secretario: orcamentos e menu Mais"]
    WODO12["W-ODO-12 Orcamentos"] --> WODO13["W-ODO-13 Orcamento (secretario)"]
  end
  subgraph G10["Clinico: prontuario, anamnese e evolucao"]
    WPRO05["W-PRO-05 Evolucoes"] --> WPRO06["W-PRO-06 Evolucao e adendos"]
    WPRO06["W-PRO-06 Evolucao e adendos"] --> WPRO07["W-PRO-07 Adendo"]
    WPRO09["W-PRO-09 Receita e atestado"] --> WPRO11["W-PRO-11 Assinar com ICP-Brasil"]
  end
  subgraph G11["Clinico: odontograma e plano de tratamento"]
    WODO06["W-ODO-06 Plano de tratamento"] --> WODO07["W-ODO-07 Adicionar ao plano"]
    WODO07["W-ODO-07 Adicionar ao plano"] --> WODO08["W-ODO-08 Orcamento (clinico)"]
    WODO08["W-ODO-08 Orcamento (clinico)"] --> WODO09["W-ODO-09 Aprovacao presencial"]
    WODO10["W-ODO-10 Orcamento para aprovar"] --> WODO11["W-ODO-11 Orcamento aprovado"]
    WODO11["W-ODO-11 Orcamento aprovado"] --> WPAG06["W-PAG-06 Pagar orcamento"]
    WODO15["W-ODO-15 Catalogo de procedimentos"] --> WODO16["W-ODO-16 Procedimento: editar"]
  end
  subgraph G12["Admin: menu, unidades e politicas"]
    WORG03["W-ORG-03 Politicas: cobranca e estorno"] --> WORG04["W-ORG-04 Politicas: faltas e agenda"]
  end
  subgraph G13["Admin: conta de recebimento, pagina publica e marca"]
    WORG05["W-ORG-05 Conta de recebimento"] --> WORG06["W-ORG-06 Pagina publica e QR"]
    WORG06["W-ORG-06 Pagina publica e QR"] --> WORG07["W-ORG-07 Marca"]
  end
  subgraph G14["Admin: equipe, registro profissional e auditoria"]
    WIAM19["W-IAM-19 Equipe"] --> WIAM20["W-IAM-20 Convidar usuario"]
    WIAM21["W-IAM-21 Profissional: registro"] --> WIAM22["W-IAM-22 Papeis por unidade"]
    WIAM22["W-IAM-22 Papeis por unidade"] --> WIAM23["W-IAM-23 Inativar registro"]
    WAUD01["W-AUD-01 Auditoria da unidade"] --> WAUD02["W-AUD-02 Evento de auditoria"]
  end
  subgraph G15["Indicadores (UC-09, admin, secretario e clinico)"]
    WIND02["W-IND-02 Indicadores: tabela"] --> WIND03["W-IND-03 Filtros e periodo"]
    WIND03["W-IND-03 Filtros e periodo"] --> WIND04["W-IND-04 Exportar indicadores"]
  end
  subgraph G16["Super admin: organizacoes, plataforma e suporte"]
    WSUP02["W-SUP-02 Nova organizacao"] --> WSUP03["W-SUP-03 Organizacao"]
    WSUP03["W-SUP-03 Organizacao"] --> WSUP04["W-SUP-04 Suspender organizacao"]
    WSUP07["W-SUP-07 Acesso de suporte"] --> WSUP08["W-SUP-08 Dados cadastrais (suporte)"]
  end
  subgraph G17["Publico: busca de clinicas"]
    WPUB02["W-PUB-02 Buscar clinicas"] --> WPUB03["W-PUB-03 Busca sem localizacao"]
  end
  subgraph G18["Paciente: pagar na clinica (D-75)"]
    WPAG12["W-PAG-12 Reservado: pagar na clinica"] --> WAGE33["W-AGE-33 Consulta: pagamento na clinica"]
  end
  subgraph G19["Clinico: numero divulgado ao paciente (D-76)"]
    WIAM24["W-IAM-24 Meu perfil: contato (desligado)"] --> WIAM25["W-IAM-25 Meu perfil: contato (ligado)"]
  end
  subgraph G20["Secretario: desabilitar servico e consultas marcadas (D-80)"]
    WCAT12["W-CAT-12 Desabilitar: cancelar todos"] --> WCAT13["W-CAT-13 Desabilitar: cancelar a partir de"]
    WCAT13["W-CAT-13 Desabilitar: cancelar a partir de"] --> WCAT14["W-CAT-14 Desabilitacao concluida"]
  end
```

<!-- gen:mapa:fim -->

Shell e configuracoes: `W-SHL-01` (mobile), `W-SHL-02` (desktop), `W-CFG-01`.
Casos de erro: `W-ERR-01` (403, sem link para prontuario), `W-IAM-09` e `W-IAM-16` (link e convite vencidos), `W-PAG-05` (horario expirado).
