# Wireframes (especificacao textual)

Visual oficial: 6 arquivos em [`docs/wireframes/`](../wireframes/README.md), um por perfil mais `comum` (D-72, D-78). Este arquivo guarda IDs, regras e notas por tela.

Baixa fidelidade (D-62). Caixa de 36 colunas = tela de 360 px. `[ Botao ]` = acao primaria, `( Botao )` = secundaria, `< >` = voltar/avancar, `( )` radio, `[x]` checkbox, `___` campo, `>` item navegavel, `!` alerta.
Texto entre aspas ou dentro da caixa e texto final de UI em pt-BR.
Notas por tela: heuristica de Nielsen (N1..N10), acessibilidade (A11y) e regra de origem.

## Regra de lista

Todo item de lista e cartao separado (como W-PAC-01), nunca linha com divisoria. Vale para toda listagem: organizacoes, auditoria, notificacoes, financeiro, agenda, seletores. Tabela densa no desktop e excecao.

## Shell

### W-SHL-01 Shell mobile (< 992 px)

```
+----------------------------------+
| Sorriso Centro v          (o) @  |  <- org/unidade ativa, avisos, conta
+----------------------------------+
|                                  |
|        conteudo da aba           |
|                                  |
+----------------------------------+
| Agenda | Pacientes | Servicos |  |
|  [=]   |    [o]    |   [#]    |..|  <- max 5 abas; icone + rotulo
+----------------------------------+
```

- Abas vem da tabela de destinos (arquitetura-informacao). Rotulo sempre visivel, nunca so icone (N6).
- Troca de unidade: folha inferior com lista de unidades; destinos recalculados na hora.
- A11y: aba com `aria-current="page"`; alvo >= 44 px; foco volta ao titulo da pagina ao trocar aba.

### W-SHL-02 Shell desktop (>= 992 px)

```
+-----------------+------------------------------------------------+
| Sorriso Centro v|  Agenda da unidade                 (o)   @    |
|-----------------|------------------------------------------------|
| > Agenda        |                                                |
|   Pacientes     |              conteudo                          |
|   Servicos      |                                                |
|   Pagamentos    |                                                |
|   Indicadores   |                                                |
|-----------------|                                                |
|   Configuracoes |                                                |
+-----------------+------------------------------------------------+
```

- Mesmos destinos do mobile, sem "Mais". Menu 240-280 px.
- Atalho `/` abre busca de paciente para secretario e clinico.

### W-CFG-01 Configuracoes

```
+----------------------------------+
| <  Configuracoes                 |
+----------------------------------+
| Conta                            |
|   > Dados pessoais               |
|   > Seguranca e verificacao      |
|     em duas etapas               |
| Aparencia                        |
|   Tema                           |
|   (o) Igual ao sistema           |
|   ( ) Claro                      |
|   ( ) Escuro                     |
|                                  |
| ( Sair deste aparelho )          |
+----------------------------------+
```

- Tema aplica na hora, sem salvar (N1). Padrao "Igual ao sistema" (D-66).
- A11y: `ion-radio-group` com legenda "Tema".

## Publico e conta

### W-PUB-01 Pagina da clinica

```
+----------------------------------+
| [logo] Sorriso Odontologia       |
| 2 unidades em Curitiba           |
+----------------------------------+
| Buscar servico ________________  |
|                                  |
| Limpeza                          |
| 40 min . R$ 180,00            >  |
|----------------------------------|
| Avaliacao                        |
| 30 min . R$ 120,00            >  |
|----------------------------------|
| Clareamento                      |
| 60 min . R$ 900,00            >  |
|                                  |
| Ja tem conta? Entrar             |
+----------------------------------+
```

- Preco e duracao antes de pedir conta (N1, N10). So servicos visiveis (RF-CAT-02).
- Toque no servico guarda a escolha e segue para conta; apos login volta direto a W-AGE-01.

### W-IAM-01 Criar conta

```
+----------------------------------+
| <  Criar conta                   |
| Limpeza . R$ 180,00              |
+----------------------------------+
| Nome completo                    |
| ______________________________   |
| CPF                              |
| ___.___.___-__                   |
| Usado so para seu cadastro na    |
| clinica e na nota fiscal.        |
| Data de nascimento               |
| __/__/____                       |
| Celular                          |
| (__) _____-____                  |
| E-mail                           |
| ______________________________   |
| Senha                            |
| ______________________  (ver)    |
| No minimo 8 caracteres.          |
|                                  |
| [x] Li e aceito os termos de uso |
|     e a politica de privacidade  |
|                                  |
| [        Criar conta         ]   |
+----------------------------------+
```

- Campos do RF-PAC-01 + senha. Mascara e `inputmode` numerico em CPF/celular. Erro por campo, ao sair do campo (N9).
- Aceite versionado (RF-PAC-10); links abrem sem perder o formulario.
- A11y: rotulo visivel acima do campo; `autocomplete` (`name`, `bday`, `tel`, `email`, `new-password`).

### W-IAM-02 Confirme seu e-mail

```
+----------------------------------+
|  Confirme seu e-mail             |
|                                  |
|  Enviamos um link para           |
|  camila@exemplo.com.             |
|  Abra o link para continuar o    |
|  agendamento da Limpeza.         |
|                                  |
|  ( Reenviar em 0:45 )            |
|  ( Corrigir e-mail )             |
+----------------------------------+
```

- Confirmacao obrigatoria antes do autoagendamento (RF-IAM-01). Escolha de servico mantida (N6).

## Paciente

### W-HOME-01 Inicio do paciente

```
+----------------------------------+
| Ola, Camila                      |
+----------------------------------+
| Proxima consulta                 |
| +------------------------------+ |
| | Qui, 10 dez . 14:30          | |
| | Limpeza . Dra. Helena        | |
| | Unidade Centro               | |
| | Confirmada                   | |
| |                  Ver detalhes>| |
| +------------------------------+ |
|                                  |
| [      Agendar consulta      ]   |
+----------------------------------+
```

- Sem consulta: texto "Voce nao tem consultas marcadas." e o mesmo botao.

### W-AGE-01 Unidade e profissional

```
+----------------------------------+
| <  Agendar . 1 de 3              |
| Limpeza                          |
+----------------------------------+
| Unidade                          |
| (o) Centro . R. XV, 100          |
| ( ) Batel . Av. Batel, 50        |
|                                  |
| Profissional                     |
| (o) Qualquer profissional        |
| ( ) Dra. Helena                  |
| ( ) Dr. Paulo                    |
|                                  |
| [         Continuar          ]   |
+----------------------------------+
```

- Unidade unica: bloco some. "Qualquer profissional" primeiro (RF-AGE-08, mais horarios).
- Progresso "1 de 3" (N1).

### W-AGE-02 Data e horario

```
+----------------------------------+
| <  Agendar . 2 de 3              |
| Limpeza . Centro . Qualquer      |
+----------------------------------+
|  < Dezembro 2026 >               |
|  S  T  Q  Q  S  S  D             |
|        1  2  3  4  .             |
|  7  8 [9] 10 11  .  .            |
| 14 15 16 17 18  .  .             |
|  (dia sem horario = apagado)     |
|                                  |
| Qua, 9 dez . horario de Curitiba |
| Manha                            |
| [08:00] [08:40] [10:00]          |
| Tarde                            |
| [14:30] [15:10]                  |
|                                  |
+----------------------------------+
```

- So horario livre (RN-05), no fuso da unidade (RN-04). Toque no horario avanca direto (economia de toque, RNF-USA-05).
- Dia sem horario: desabilitado e anunciado "sem horarios" ao leitor de tela.
- A11y: chip de horario = botao 44 px; grade de dias navegavel por setas.

### W-AGE-03 Revisar

```
+----------------------------------+
| <  Agendar . 3 de 3              |
+----------------------------------+
| Limpeza                          |
| Qua, 9 dez . 14:30 (40 min)      |
| Dra. Helena . Unidade Centro     |
| R$ 180,00                        |
|                                  |
| Cancelamento gratis ate 24 h     |
| antes. Depois, devolvemos 50%.   |
| (Ver politica completa)          |
|                                  |
| Para quem e a consulta?          |
| (o) Para mim                     |
| ( ) Pedro (dependente)           |
|                                  |
| [   Confirmar e pagar        ]   |
+----------------------------------+
```

- Politica em 1 linha com numeros da unidade (RN-10/11) antes de pagar (N5).
- Dependente so aparece se houver (RF-PAC-03). Sem cobranca: botao "Confirmar agendamento".

### W-PAG-01 Pagamento

```
+----------------------------------+
| <  Pagamento                     |
| Horario reservado por 9:42       |
+----------------------------------+
| R$ 180,00                        |
|                                  |
| (o) Pix                          |
| ( ) Cartao de credito            |
| ( ) Cartao de debito             |
|                                  |
| [ QR code Pix ]                  |
| ( Copiar codigo Pix )            |
| Aguardando pagamento...          |
+----------------------------------+
```

- Reserva de 10 min com contador (RF-AGE-12); aviso aos 2 min restantes via `aria-live="polite"`, nao a cada segundo.
- Recusa: mensagem diz o motivo e oferece outro meio sem perder a reserva (UC-01).
- Expirou: "O tempo acabou e o horario foi liberado." + "( Escolher outro horario )".
- Cartao: formulario do gateway (tokenizado, RF-PAC-07), nunca campo proprio de PAN/CVV.

### W-AGE-04 Agendamento confirmado

```
+----------------------------------+
|  Consulta marcada                |
|                                  |
|  Limpeza . Dra. Helena           |
|  Qua, 9 dez . 14:30              |
|  Unidade Centro . R. XV, 100     |
|                                  |
|  Enviamos os detalhes para       |
|  camila@exemplo.com.             |
|                                  |
|  ( Adicionar ao calendario )     |
|  [   Ver minhas consultas    ]   |
+----------------------------------+
```

- Unidade com confirmacao: titulo "Aguardando confirmacao da clinica" e prazo (RF-AGE-09, RF-AGE-23).

### W-AGE-05 Minhas consultas

```
+----------------------------------+
| Minhas consultas                 |
| [ Proximas ] ( Anteriores )      |
+----------------------------------+
| Qua, 9 dez . 14:30            >  |
| Limpeza . Dra. Helena            |
| Confirmada                       |
|----------------------------------|
| Seg, 18 jan . 09:00           >  |
| Avaliacao . Dr. Paulo            |
| Aguardando confirmacao           |
+----------------------------------+
```

- Status em texto, nao so cor (A11y). Anteriores: historico (RF-PAC-13).

### W-AGE-06 Detalhe da consulta

```
+----------------------------------+
| <  Consulta                      |
+----------------------------------+
| Limpeza                          |
| Qua, 9 dez . 14:30 (40 min)      |
| Dra. Helena                      |
| Unidade Centro . R. XV, 100      |
| ( Como chegar )                  |
|                                  |
| Pagamento: Pix . R$ 180,00 pago  |
| Status: Confirmada               |
|                                  |
| [        Remarcar            ]   |
| ( Cancelar consulta )            |
+----------------------------------+
```

- Remarcar como primaria: preserva pagamento dentro do prazo (RN-38). Cancelar e secundaria, nunca escondida (N3).
- Fora da politica (RF-AGE-13): botoes somem e texto explica "Para mudar, ligue para a clinica: (41) ...".

### W-AGE-07 Cancelar consulta

```
+----------------------------------+
| <  Cancelar consulta             |
+----------------------------------+
| Limpeza . Qua, 9 dez . 14:30     |
|                                  |
| Voce pagou          R$ 180,00    |
| Voce recebe de volta R$ 180,00   |
| no Pix usado no pagamento, em    |
| ate 1 dia util.                  |
|                                  |
| Motivo (opcional)                |
| ______________________________   |
|                                  |
| [   Cancelar consulta        ]   |  <- estilo perigo
| ( Manter consulta )              |
+----------------------------------+
```

- Valor calculado pela politica (RN-10/11), meio original (RN-13), mostrado antes de confirmar (UC-03, N5).
- Estorno parcial: linha extra "Taxa de cancelamento tardio R$ 90,00" com o motivo.
- Botao diz a acao, nao "Confirmar" (UX writing).

### W-AGE-08 Consulta cancelada

```
+----------------------------------+
|  Consulta cancelada              |
|                                  |
|  Devolucao de R$ 180,00 no Pix   |
|  em ate 1 dia util.              |
|                                  |
|  [   Agendar outro horario   ]   |
|  ( Voltar ao inicio )            |
+----------------------------------+
```

## Secretario

### W-REC-01 Agenda da unidade

```
+----------------------------------+
| Agenda . Centro      [Q] Buscar  |
| < Qua, 9 dez >   (Dia) (Lista)   |
| Todos os profissionais v         |
+----------------------------------+
| 08:00 Joao S. . Limpeza          |
|       Dra. Helena . Chegou       |
| 08:40 Maria P. . Avaliacao       |
|       Dr. Paulo . Confirmada     |
| ! 10:00 Conflito com agenda      |
|       externa do Dr. Paulo       |
| 10:40  -- livre --          ( + )|
|                                  |
|                          [ + ]   |  <- novo agendamento
+----------------------------------+
```

- Mobile: dia e lista (RF-AGE-11). Desktop: dia em colunas por profissional + semana.
- Conflito externo em destaque com texto (RF-AGE-06). Paciente por nome curto; sem servico clinico sensivel.
- Acoes por item: chegou (RF-AGE-15), confirmar, remarcar, cancelar, falta.

### W-PAC-01 Buscar paciente

```
+----------------------------------+
| <  Pacientes                     |
| Nome, CPF ou telefone            |
| ______________________________   |
+----------------------------------+
| .------------------------------. |
| | Camila Souza               > | |
| | CPF ***.456.789-** . (41)... | |
| '------------------------------' |
| .------------------------------. |
| | Camila Rocha               > | |
| | CPF ***.111.222-** . (41)... | |
| '------------------------------' |
| Nao encontrou?                   |
| ( Cadastrar paciente )           |
+----------------------------------+
```

- Um campo (RF-PAC-08). CPF/telefone exatos, nome por similaridade. CPF mascarado na lista.
- Item abre W-PAC-03; acao rapida "Agendar" leva a W-AGE-09 com paciente preenchido.

### W-PAC-02 Cadastro rapido

```
+----------------------------------+
| <  Novo paciente                 |
+----------------------------------+
| Nome completo ________________   |
| CPF ___.___.___-__               |
| Data de nascimento __/__/____    |
| Celular (__) _____-____          |
| E-mail (opcional) ____________   |
|                                  |
| [x] Enviar convite para o        |
|     paciente criar a conta       |
|                                  |
| [   Salvar e agendar         ]   |
| ( Salvar )                       |
+----------------------------------+
```

- Paciente sem conta pode ser atendido (RF-PAC-02). CPF existente: "Este CPF ja tem cadastro." + link para o cadastro (RF-PAC-09, N5).

### W-PAC-03 Ficha do paciente

```
+----------------------------------+
| <  Camila Souza                  |
| 34 anos . (41) 99999-1121        |
| [Dados] (Consultas) (Pagamentos) |
|  ...  (Prontuario: so clinico)   |
+----------------------------------+
| CPF ***.456.789-**               |
| E-mail camila@exemplo.com        |
| Convenio Odontoprev . cartao  >  |
|                                  |
| [        Agendar             ]   |
+----------------------------------+
```

- Aba "Prontuario" existe so com papel clinico ativo (UC-08). Para os demais, nem a aba nem indicio de conteudo.

### W-AGE-09 Novo agendamento (secretario)

```
+----------------------------------+
| <  Novo agendamento              |
+----------------------------------+
| Paciente                         |
| Camila Souza              (trocar)|
| Servico                          |
| Limpeza . 40 min . R$ 180    v   |
| Profissional                     |
| Dra. Helena                  v   |
| Data                             |
| 09/12/2026                   [cal]|
| Horario                          |
|        08 : 00                   |
|       [09 : 30]   <- roda        |
|        10 : 00                   |
|                                  |
| [x] Avisar paciente              |
| [         Agendar            ]   |
+----------------------------------+
```

- Lista inclui servico oculto (RF-CAT-02). Horarios ja descontam calendario externo (RF-AGE-03).
- Data em dd/mm/aaaa (seletor do DS). Horario em roda de hora e minuto (so celular/tablet): so horarios livres existem na roda. Servico e Profissional em select do DS; caixa de marcar do DS.
- Acoes (Cancelar, Agendar) em barra fixa acima da tab bar, com safe-area.

### W-PAG-02 Cobranca

```
+----------------------------------+
|  Consulta marcada                |
|  Camila . Qua, 9 dez . 14:30     |
|  R$ 180,00                       |
|                                  |
|  Como o paciente vai pagar?      |
|  [  Enviar link de pagamento ]   |
|  ( Registrar pagamento agora )   |
|  ( Cobrar na consulta )          |
+----------------------------------+
```

- Tres caminhos sem bloquear a agenda (UC-02, RF-PAG-04).

## Clinico

### W-CLI-01 Minha agenda

```
+----------------------------------+
| Minha agenda . Qua, 23 dez    ...|
| ( < ) ( Hoje ) ( > ) [+ Nova]    |
| [ Dia | Semana | Mes ]           |
+----------------------------------+
| AGORA                            |
| 14:30 Camila Souza            >  |
|       Limpeza . Chegou           |
|----------------------------------|
| 15:10 Joao Silva              >  |
|       Restauracao . Confirmada   |
+----------------------------------+
|  Minha agenda | Agenda | Pacientes|
+----------------------------------+
```

- Titulo traz o dia. Navegacao compacta `< Hoje >`. Dia/Semana/Mes em controle segmentado. Menu `...` guarda Expediente (so no toque) e Mostrar canceladas.
- "Agora" destaca a consulta em curso (barra de 2 px + fundo suave). Marcador "Primeira consulta" (UC-05).
- Barra inferior para todo papel: abas de largura igual, ativo com barra de 2 px no topo, alvo >= 44 px, safe-area.

### W-CLI-02 Consulta

```
+----------------------------------+
| <  Consulta                      |
| Camila Souza                     |
| Qua, 23 dez . 14:30-15:10        |
| Limpeza . Chegou                 |
| ! Alergia: penicilina            |
|----------------------------------|
| Prontuario                    >  |
| Odontograma                   >  |
| Evolucao desta consulta       >  |
|                                  |
+----------------------------------+
| ( Falta )  [ Marcar realizada ]  |
+----------------------------------+
|  Minha agenda | Agenda | Pacientes|
+----------------------------------+
```

- Tres zonas: contexto no topo, links no meio, acoes na barra fixa acima da barra de abas (safe-area, alvo >= 44 px).
- Links clinicos so para papel clinico (`medical-records.read`). Secretaria ve contexto e barra: ( Cancelar ) ( Remarcar ) [ Confirmar ]; Cancelar abre confirm-dialog.
- Alerta clinico no topo (RF-PRO-03). Hoje a API de consulta nao entrega alerta: entra com o prontuario. Odontograma entra com a tela do modulo.
- Marcar realizada sem evolucao: pergunta "Registrar evolucao agora?" com "Depois" permitido.

### W-PRO-01 Prontuario

```
+----------------------------------+
| <  Prontuario . Camila Souza     |
+----------------------------------+
| ! Alergia: penicilina            |
|                                  |
| Anamnese                         |
| Ainda nao preenchida.            |
| ( Preencher anamnese )           |
|                                  |
| Evolucoes                        |
| Nenhuma evolucao registrada.     |
|                                  |
| Odontograma                      |
| ( Registrar estado inicial )     |
+----------------------------------+
```

- Estado vazio diz o proximo passo (UC-05). Toda abertura auditada (RF-PRO-08); nada avisa o usuario disso a cada vez.

### W-PRO-02 Anamnese

```
+----------------------------------+
| <  Anamnese          Salvo 14:41 |
+----------------------------------+
| Saude geral                      |
| Usa algum medicamento?           |
| ( ) Nao  ( ) Sim                 |
| Tem alergia?                     |
| ( ) Nao  (o) Sim                 |
|   Qual? penicilina_____________  |
| ...                              |
|                                  |
| [      Concluir anamnese     ]   |
+----------------------------------+
```

- Opcional e salva em partes (RF-PRO-01). Nova versao a cada conclusao (RF-PRO-02). Alergia marcada vira alerta.

### W-ODO-01 Odontograma

```
+----------------------------------+
| <  Odontograma                   |
| (Permanente) ( Deciduo )         |
+----------------------------------+
| 18 17 16 15 14 13 12 11 |        |
| 21 22 23 24 25 26 27 28 |        |
| ------------------------         |
| 48 47 46 45 44 43 42 41 |        |
| 31 32 33 34 35 36 37 38 |        |
|                                  |
| Dente 16 selecionado             |
| Estado: ( Higido ) [ Carie ]     |
|         ( Restaurado ) ( Ausente)|
| Faces: [O] (M) (D) (V) (L)       |
|                                  |
| ( Ver como lista )  [ Salvar ]   |
+----------------------------------+
```

- Numeracao FDI. Dente = botao 44 px; em 360 px o arco rola na horizontal com quadrante visivel.
- "Ver como lista" = alternativa acessivel por leitor de tela e teclado (A11y). Detalhe em RF-ODO-01/02.

### W-PRO-03 Evolucao

```
+----------------------------------+
| <  Evolucao . 9 dez              |
+----------------------------------+
| Procedimentos                    |
| [x] Profilaxia                   |
| [ ] Raspagem                     |
| ( + Procedimento )               |
|                                  |
| Anotacoes                        |
| ______________________________   |
| ______________________________   |
|                                  |
| Depois de registrar, so da para  |
| corrigir com adendo.             |
| [      Registrar evolucao    ]   |
+----------------------------------+
```

- Append-only (RF-PRO-05): aviso antes da acao, nao depois (N5).
- Evolucao registrada mostra "( Adicionar adendo )" so para o autor (D-11).

## Erro

### W-ERR-01 Acesso negado

```
+----------------------------------+
| <                                |
|  Voce nao tem acesso a esta      |
|  pagina.                         |
|                                  |
|  Se precisar, fale com o         |
|  administrador da unidade.       |
|                                  |
|  [      Voltar ao inicio     ]   |
+----------------------------------+
```

- Resposta 403 da API (RF-PRO-07), tentativa auditada (RF-AUD-01). Texto nao confirma que o prontuario existe nem mostra nome (UC-08).

<!-- gen:inicio -->

## Telas da cobertura completa (D-73)

Entradas curtas geradas com o desenho. Desenho em `docs/wireframes/mvp.excalidraw`; matriz em [cobertura-requisitos.md](cobertura-requisitos.md). Telas com ID repetido acima mantem a especificacao detalhada acima.

### D-CFG-01 Configuracoes (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-05, RF-IAM-13, RF-NOT-03.
- Cobre as telas mobile: W-CFG-01.
- Regras: Menu de configuracoes com tema.

### W-IAM-01b Criar conta (rolagem)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-01, RF-PAC-10, UC-01.
- Regras: Senha e aceite versionado dos termos.

### D-PUB-01 Pagina da clinica (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-BUS-01, RF-IAM-15, RF-ORG-09, RF-CAT-08.
- Cobre as telas mobile: W-PUB-01.
- Regras: Pagina publica desktop.

### D-IAM-01 Criar conta (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-PAC-01, RF-IAM-01, RF-PAC-10, RF-IAM-03.
- Cobre as telas mobile: W-IAM-01, W-IAM-01b, W-IAM-02.
- Regras: Cadastro em tela dividida.

### D-AGE-02 Agendar: data e horario (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-08, RN-05.
- Cobre as telas mobile: W-AGE-01, W-AGE-02, W-AGE-03.
- Regras: Calendario e resumo lado a lado.

### D-AGE-07 Consultas: detalhe e cancelar (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-13, RN-10, RN-13, UC-03, RF-ORG-09.
- Cobre as telas mobile: W-AGE-05, W-AGE-06, W-AGE-07.
- Regras: Lista, detalhe e dialogo de cancelar.

### D-PAC-03 Pacientes: busca e ficha (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-PAC-08, RF-PAC-02, RF-PAC-06, RF-PAC-18.
- Cobre as telas mobile: W-PAC-01, W-PAC-03.
- Regras: Busca e ficha mestre-detalhe.

### D-AGE-09 Novo agendamento (dialogo) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-10.
- Cobre as telas mobile: W-AGE-09.
- Regras: Dialogo de novo agendamento.

```
+------------------------------------------------------+
| Paciente                                             |
| Camila Souza                              ( Trocar ) |
| Servico                                              |
| Limpeza . 40 min . R$ 180                         v  |
| Profissional                                         |
| Dra. Helena                                       v  |
| Data                                                 |
| [cal] 09/12/2026                                     |
| Horario                                              |
| [ 09:30      ]  <- digita HH:mm                      |
| | 09:00      |  lista so horarios livres             |
| | 09:30  *   |                                       |
| | 10:00      |                                       |
| [x] Ja confirmada com o paciente                     |
| ( Cancelar )  [ Marcar consulta ]                    |
+------------------------------------------------------+
```

- Horario no desktop (>= 992 px) = campo HH:mm com mascara, nao roda. Lista = mesmos horarios livres da roda. Fora da lista: "Horário indisponível", valor anterior fica.

### D-PAG-02 Cobranca (dialogo) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-03, RF-PAG-04.
- Cobre as telas mobile: W-PAG-02.
- Regras: Dialogo de cobranca.

### D-ERR-01 Acesso negado (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-PRO-07, UC-08.
- Cobre as telas mobile: W-ERR-01.
- Regras: Acesso negado desktop.

### D-CLI-02 Minha agenda e consulta (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-AGE-11, RF-AGE-14, RF-PRO-03, UC-05, RF-PAC-18.
- Cobre as telas mobile: W-CLI-01, W-CLI-02.
- Regras: Agenda e consulta mestre-detalhe.

### D-PRO-01 Prontuario: odontograma e evolucao (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-01, RF-PRO-02, RF-PRO-04, RF-ODO-01, RF-ODO-02.
- Cobre as telas mobile: W-PRO-01, W-PRO-02, W-ODO-01, W-PRO-03.
- Regras: Odontograma e evolucao lado a lado.

### W-IAM-03 Entrar

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-02, RF-IAM-03, RF-IAM-11, RF-IAM-15, RN-04.
- Regras: Login e-mail+senha. Google, Microsoft e Facebook (D-74) vinculam por e-mail verificado. Biometria so apos primeiro login (app). Link/QR da clinica entra direto na organizacao.

### W-IAM-04 Entrar: senha incorreta

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-02, RF-IAM-10.
- Regras: Erro generico, sem dizer qual campo errou. Mostra tentativas restantes.

### W-IAM-05 Entrar: acesso bloqueado

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-10, RF-IAM-04.
- Regras: 5 falhas em 15 min bloqueiam login. Campos e botao desativados. Saida: redefinir senha.

### W-IAM-06 Esqueci a senha

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-04.
- Regras: Link de uso unico, validade 30 min. Resposta igual exista ou nao o e-mail.

### W-IAM-07 Link enviado

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-04.
- Regras: Nao revela se e-mail existe. Reenvio com contador.

### W-IAM-08 Nova senha

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-04, RF-IAM-05.
- Regras: Link de uso unico. Trocar senha encerra sessoes antigas (opcional marcado).

### W-IAM-09 Link expirado

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-04, RF-IAM-07.
- Regras: Estado de erro: link usado ou vencido. Proxima acao clara.

### W-IAM-10 Ativar verificacao em duas etapas

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-09, RF-IAM-13.
- Regras: TOTP obrigatorio para clinico, admin, super admin; opcional para paciente e secretario (Pode).

### W-IAM-11 Codigo de verificacao

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-09, RF-IAM-13.
- Regras: Desafio MFA no login e na ativacao. Alternativa: codigo de recuperacao.

### W-IAM-12 Escolher organizacao

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-15, RN-23, RN-34.
- Regras: Entra direto se so tem uma. Trocar organizacao emite novo token do tenant. Dados nunca se misturam.

### W-IAM-13 Trocar unidade

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-12, RF-IAM-06, RN-34.
- Regras: Folha inferior. Sem novo login. Papel por unidade mostrado; abas recalculadas.

### W-IAM-14 Aceitar convite

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-07, RF-PAC-10.
- Regras: Link de aceite valido 7 dias. Papel e unidade vem do convite, nao editaveis.

### W-IAM-15 Registro profissional

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-08, RF-IAM-14, RN-22.
- Regras: Conselho/numero/UF obrigatorios para papel clinico. Escrita clinica so apos validacao do admin.

### W-IAM-16 Convite expirado

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-07.
- Regras: Convite vale 7 dias. Estado de erro com saida.

### W-IAM-17 Novos termos de uso

- Arquivo: comum.excalidraw. Requisitos: RF-PAC-10, RF-AUD-01.
- Regras: Nova versao exige novo aceite no proximo login. Aceite registrado com versao.

### W-IAM-18 Organizacao suspensa

- Arquivo: comum.excalidraw. Requisitos: RF-ORG-04, RF-PAC-11, RF-PAC-12, RN-39.
- Regras: Org suspensa bloqueia login. Canal de direitos do titular (exportar/excluir) segue ativo via plataforma.

### W-PAC-12 Primeiro acesso na clinica

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-17, RF-PAC-09, RF-PAC-10.
- Regras: Conta ja existente entra em org nova: nome, e-mail, celular vem preenchidos com consentimento; CPF e resto confirmados.

### D-IAM-02 Entrar: erro e bloqueio (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-02, RF-IAM-03, RF-IAM-10, RF-IAM-11, RF-IAM-15.
- Cobre as telas mobile: W-IAM-03, W-IAM-04, W-IAM-05.
- Regras: Dois estados lado a lado: erro e bloqueio. Biometria so no app (nao existe no desktop).

### D-IAM-03 Recuperar senha (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-04, RF-IAM-05.
- Cobre as telas mobile: W-IAM-06, W-IAM-07, W-IAM-08, W-IAM-09.
- Regras: Tres estados do fluxo em colunas: pedir, definir, expirado.

### D-IAM-04 Verificacao em duas etapas (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-09, RF-IAM-13.
- Cobre as telas mobile: W-IAM-10, W-IAM-11.
- Regras: Ativar e desafio lado a lado.

### D-IAM-05 Escolher organizacao (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-15, RN-23.
- Cobre as telas mobile: W-IAM-12.
- Regras: Mesma regra do mobile em coluna central.

### D-IAM-06 Trocar unidade (menu) (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-12, RF-IAM-06.
- Cobre as telas mobile: W-IAM-13.
- Regras: Menu no seletor do menu lateral. Sem novo login.

### D-IAM-07 Aceitar convite (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-07, RF-IAM-08, RF-IAM-14.
- Cobre as telas mobile: W-IAM-14, W-IAM-15, W-IAM-16.
- Regras: Conta, registro profissional e estado expirado numa pagina.

### D-IAM-08 Novos termos (dialogo) (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-PAC-10.
- Cobre as telas mobile: W-IAM-17.
- Regras: Dialogo bloqueante no proximo login apos nova versao.

### D-IAM-09 Organizacao suspensa e primeiro acesso (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-ORG-04, RF-PAC-17, RF-PAC-12.
- Cobre as telas mobile: W-IAM-18, W-PAC-12.
- Regras: Suspensao e primeiro acesso em org nova.

### W-PAC-04 Perfil

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-04, RF-PAC-03, RF-PAC-05, RF-PAC-07, RF-PAC-14, RF-PAC-13.
- Regras: Aba Perfil e porta de entrada da conta do paciente. Responsavel ve dependentes aqui.

### W-PAC-05 Dados pessoais

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-04, RF-AUD-01.
- Regras: Edita contato, endereco, nome social, foto. CPF bloqueado: muda so via secretario com auditoria.

### W-PAC-06 Dependentes

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-03, RN-37.
- Regras: Responsavel opera conta do dependente. Varios dependentes. Vinculo termina aos 18. Secretario confere documento na primeira consulta.

### W-PAC-07 Adicionar dependente

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-03, RN-37, RF-PAC-10.
- Regras: Vinculo declarado no cadastro; consentimento LGPD do menor dado pelo responsavel (art. 14).

### W-PAC-08 Convenios

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-05, RF-PAC-06.
- Regras: Convenio como cartao visual. Cada campo tem botao copiar com feedback visual (aviso) e tatil (vibracao).

### W-PAC-09 Novo convenio

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-05.
- Regras: 0..N convenios: operadora, plano, carteirinha, titular, validade.

### W-PAC-10 Cartoes salvos

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-07.
- Regras: 0..N cartoes de credito tokenizados, um padrao. Debito nao e salvo. Sistema nunca guarda PAN nem CVV.

### W-PAC-11 Novo cartao

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-07, RF-PAG-02, RF-PAG-01.
- Regras: Campos do cartao sao do gateway (tokenizacao). Sistema guarda so token, bandeira, final.

### D-PAC-04 Perfil, dados e dependentes (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-04, RF-PAC-03, RN-37.
- Cobre as telas mobile: W-PAC-04, W-PAC-05, W-PAC-06, W-PAC-07.
- Regras: Mestre-detalhe: menu de perfil e formulario em 2 colunas.

### D-PAC-05 Convenios e cartoes (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-05, RF-PAC-06, RF-PAC-07.
- Cobre as telas mobile: W-PAC-08, W-PAC-09, W-PAC-10, W-PAC-11.
- Regras: Convenios e cartoes em duas colunas. Feedback de copia (aviso).

### W-PAC-13 Privacidade e dados

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-11, RF-PAC-12, RF-PAC-10, RN-39, UC-11.
- Regras: Entrada LGPD: exportar, excluir, termos. Papeis: org controladora, plataforma operadora.

### W-PAC-14 Exportar meus dados

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-11, RF-AUD-01, RN-20, UC-11.
- Regras: Prazo LGPD 15 dias. Inclui prontuario integral (D-44), gerado pelo sistema sem leitura humana. Acao auditada.

### W-PAC-15 Excluir conta

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-12, RN-20, UC-11.
- Regras: Verbo explicito, cor de perigo, confirmacao digitada. Informa que prontuario e retido (RN-20).

### W-PAC-16 Pedido de exclusao registrado

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-12, RN-20, UC-11.
- Regras: Resposta registrada com protocolo e prazo.

### D-PAC-06 Privacidade e dados (LGPD) (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-11, RF-PAC-12, RN-20, RN-39.
- Cobre as telas mobile: W-PAC-13, W-PAC-14, W-PAC-15.
- Regras: Exportar e excluir lado a lado; pedido em andamento.

### D-PAC-07 Excluir conta (dialogo) (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-12, RN-20, UC-11.
- Cobre as telas mobile: W-PAC-16.
- Regras: Dialogo destrutivo com confirmacao digitada.

### W-AGE-10 Consultas anteriores

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-13, RN-01, RN-12.
- Regras: Historico: data, servico, clinico, status e pagamento. Status sempre em texto.

### W-PAG-07 Meus pagamentos

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-13, RF-PAG-05, RF-PAG-09, RF-PAG-06, RF-PAG-15.
- Regras: Status do pagamento em tempo real; estorno e retencao por falta visiveis; recibo por e-mail.

### W-PAC-17 Meu historico clinico

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-14, RF-PAC-11, D-13.
- Regras: Pode: paciente le resumo do proprio historico. Copia integral vai pelo fluxo LGPD.

### W-PRO-10 Receita (paciente)

- Arquivo: paciente.excalidraw. Requisitos: RF-PRO-10, RF-PRO-12, RF-NOT-11, RF-PAC-14.
- Regras: Pode: receita/atestado em PDF com CRO do clinico, disponivel no app e por e-mail. Selo ICP quando assinado.

### W-NOT-02 Central de notificacoes

- Arquivo: comum.excalidraw. Requisitos: RF-NOT-08, RF-NOT-04, RF-NOT-11, RN-31.
- Regras: Pode: historico no app. Nao lidas com ponto E texto. Titulos sem dado clinico.

### W-NOT-01 Preferencias de notificacao

- Arquivo: comum.excalidraw. Requisitos: RF-NOT-02, RF-NOT-03, RF-NOT-01, RF-NOT-05, RF-NOT-06.
- Regras: E-mail transacional nao desliga (cadeado). Push exige permissao do SO. WhatsApp padrao desligado, opt-in explicito. Mensagem fora do app sem dado clinico.

### W-NOT-03 WhatsApp: aceite

- Arquivo: comum.excalidraw. Requisitos: RF-NOT-03, RF-NOT-06, RF-NOT-01, RN-31.
- Regras: Opt-in explicito registrado (data, hora, numero). Opt-out por resposta PARAR. Anotacao fora do aparelho: pendente de D-37.

### D-NOT-01 Notificacoes: central e preferencias (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-NOT-08, RF-NOT-02, RF-NOT-03, RF-NOT-01.
- Cobre as telas mobile: W-NOT-02, W-NOT-01.
- Regras: Central a esquerda, preferencias a direita.

### D-NOT-02 WhatsApp: aceite (dialogo) (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-NOT-03, RF-NOT-06, RN-31.
- Cobre as telas mobile: W-NOT-03.
- Regras: Opt-in explicito em dialogo. Anotacao pendente de D-37 fora da janela.

### W-CFG-02 Seguranca

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-13, RF-IAM-09, RF-IAM-11, RF-IAM-03, RF-IAM-05.
- Regras: MFA opcional (paciente/secretario) ou obrigatorio (clinico/admin/super). Biometria so no app. Google, Microsoft e Facebook (D-74) vinculam por e-mail verificado.

### W-CFG-03 Sair de todos os aparelhos

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-05.
- Regras: Logout do aparelho e 'sair de todos' (revoga todos os refresh tokens). Verbo explicito, cor de perigo.

### D-CFG-02 Seguranca e sessoes (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-IAM-05, RF-IAM-09, RF-IAM-13, RF-IAM-03.
- Cobre as telas mobile: W-CFG-02, W-CFG-03.
- Regras: Seguranca e sessoes em duas colunas.

### W-AGE-11 Remarcar: novo horario

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-13, RF-AGE-22, RN-38, RN-03, RN-05.
- Regras: Paciente remarca pelo app dentro da politica. So horarios livres. Pagamento acompanha.

### W-AGE-12 Remarcar: revisar

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-13, RF-AGE-22, RN-38, RF-AGE-04.
- Regras: Dentro do prazo de estorno integral (RN-10): pagamento transferido. Evento externo atualizado.

### W-AGE-13 Remarcar fora do prazo

- Arquivo: paciente.excalidraw. Requisitos: RN-38, RN-11, RF-AGE-13, RF-AGE-22.
- Regras: Fora do prazo: cancelamento (RN-11, P%) + novo agendamento. Valores mostrados antes de confirmar.

### W-AGE-14 Cancelar fora do prazo

- Arquivo: paciente.excalidraw. Requisitos: RN-11, RN-13, RF-PAG-06, RF-AGE-13, UC-03.
- Regras: Estorno parcial P% calculado e mostrado antes de confirmar. Segue meio original (RN-13).

### W-PAG-03 Pagamento com cartao

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-02, RF-PAC-07, RF-AGE-12, RF-PAG-16.
- Regras: Credito com cartao salvo ou novo; debito na hora. Reserva de 10 min com contador.

### W-PAG-04 Pagamento recusado

- Arquivo: paciente.excalidraw. Requisitos: UC-01, RF-PAG-05, RF-PAG-02, RF-PAG-16, RF-NOT-04, RF-AGE-12.
- Regras: Recusa: usar outro cartao (ou cadastrar novo), trocar para Pix ou pagar na clinica (link discreto, D-75), sem perder a reserva ate expirar (D-79).

### W-PAG-05 Horario expirado

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-12, RN-02, RN-01.
- Regras: Passou 10 min sem pagar: libera o horario (aguardando_pagamento -> cancelada).

### W-AGE-15 Aguardando confirmacao

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-09, RF-AGE-23, RN-01, RN-12.
- Regras: Unidade que exige confirmacao: aguardando_confirmacao. Sem confirmar no prazo vira cancelada_clinica com estorno integral.

### W-AGE-16 Agendamento online indisponivel

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-21, RN-15.
- Regras: Bloqueio automatico por faltas: autoagendamento fechado, so secretario agenda.

### W-AGE-17 Check-in

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-15.
- Regras: Pode: check-in do paciente na recepcao (chegou).

### D-AGE-10 Consultas: historico e pagamentos (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-13, RF-PAG-05, RF-PAG-09, RF-PAG-15.
- Cobre as telas mobile: W-AGE-10, W-PAG-07.
- Regras: Lista a esquerda, tabela de pagamentos a direita.

### D-PAC-08 Historico clinico e documentos (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-14, RF-PRO-10, RF-PRO-12, RF-NOT-11.
- Cobre as telas mobile: W-PAC-17, W-PRO-10.
- Regras: Resumo a esquerda, documento a direita.

### D-AGE-11 Remarcar e cancelar fora do prazo (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-13, RF-AGE-22, RN-38, RN-11.
- Cobre as telas mobile: W-AGE-11, W-AGE-12, W-AGE-13.
- Regras: Calendario e revisao lado a lado; aviso do caso fora do prazo.

### D-AGE-12 Cancelar fora do prazo (dialogo) (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RN-11, RN-13, RF-PAG-06, UC-03.
- Cobre as telas mobile: W-AGE-14.
- Regras: Dialogo com valor retido e devolvido antes de confirmar.

### D-PAG-03 Pagamento: cartao, recusa e expirado (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-02, RF-AGE-12, RF-PAG-16, UC-01.
- Cobre as telas mobile: W-PAG-03, W-PAG-04, W-PAG-05.
- Regras: Tres estados do pagamento em colunas.

### D-AGE-13 Estados: confirmacao, bloqueio e check-in (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-AGE-09, RF-AGE-23, RF-AGE-21, RN-15, RF-AGE-15.
- Cobre as telas mobile: W-AGE-15, W-AGE-16, W-AGE-17.
- Regras: Estados da consulta do paciente lado a lado.

### W-AGE-18 Agenda: lista

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-11, RN-01.
- Regras: Mobile: dia e lista. Filtro por unidade e clinico. Estado sempre em texto.

### W-AGE-19 Detalhe da consulta (secretario)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-10, RF-AGE-15, RN-01, RF-PRO-07, RN-36, RF-PAC-18.
- Regras: Secretario+ confirma, remarca, cancela, registra chegada. Sem link para prontuario (UC-08).

### W-AGE-20 Remarcar (secretario)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-10, RF-AGE-22, RN-38, RF-AGE-04.
- Regras: Remarcacao pela clinica sempre transfere pagamento sem custo. Evento externo atualizado.

### W-AGE-21 Cancelar (secretario)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-10, RN-10, RN-11, RN-12, RN-13, RF-PAG-06, RF-AGE-04.
- Regras: Origem do cancelamento define estorno: paciente (RN-10/11) ou clinica (integral). Valor visto antes de confirmar.

### W-AGE-22 Registrar falta

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-14, RF-PAG-15, RN-14, RN-15, RF-AGE-21.
- Regras: Falta: retencao R% e estorno do resto automaticos (RN-14); contador por unidade; bloqueio apos N faltas em M meses.

### W-AGE-23 Reverter falta

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-20, RN-14, RN-15, RF-AUD-01.
- Regras: Reverter realizada/falta em ate 7 dias, com motivo e auditoria. Desfaz retencao e contagem.

### W-AGE-24 Conflito com agenda externa

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-06, RF-AGE-03, RF-NOT-04, UC-04.
- Regras: Alerta de conflito ao secretario. Nunca cancela sozinho. Remarcar, manter ou falar com paciente.

### W-AGE-25 Pacientes bloqueados

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-21, RN-15.
- Regras: Contador de faltas por paciente por unidade. Bloqueado so no autoagendamento; secretario ainda agenda.

### W-AGE-26 Desbloquear paciente

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-21, RN-15, RF-AUD-01.
- Regras: Desbloqueio exige motivo e fica auditado.

### W-PAG-08 Caixa

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-05, RF-PAG-03, RF-PAG-04, RF-PAG-06, RF-PAG-16.
- Regras: Status em tempo real (webhook). Pendentes mostram momento de cobranca da unidade.

### W-PAG-09 Registrar pagamento no balcao

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-04, RN-16, RF-AUD-01.
- Regras: Balcao nao passa pelo gateway (RN-16). Metodo, valor, comprovante opcional. Auditado.

### W-PAG-10 Estornar pagamento

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-07, RF-PAG-06, RN-13, RN-16, RF-AUD-01, RF-PAG-09.
- Regras: Estorno manual total ou parcial, motivo obrigatorio, auditado. Balcao: so registro manual (RN-16). Recibo por e-mail.

### W-CAT-01 Servicos

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-01, RF-CAT-02, RF-CAT-03, RF-CAT-08.
- Regras: Lista com tres estados distintos: visivel, oculto (icone olho cortado) e desabilitado (cadeado, badge ambar, motivo). Secretario, clinico e admin gerenciam (matriz secao 3).

### W-CAT-02 Servico: dados

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-01, RF-CAT-07, RF-ODO-11.
- Regras: Nome, descricao para paciente, categoria, duracao tipica.

### W-CAT-07 Servico: materiais e preco

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-07, RF-CAT-01, RF-CAT-06, D-77.
- Regras: Equipamentos e materiais como chips (incluir/remover), duracao tipica na etapa anterior, preco sugerido pelo sistema (media do catalogo padrao) editavel pelo usuario.

### W-CAT-03 Servico: regras

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-01, RF-CAT-05, RF-CAT-02.
- Regras: Unidades, clinicos habilitados, buffer antes/depois (Pode), visibilidade.

### W-CAT-04 Ocultar servico

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-02, RN-33.
- Regras: Ocultar nao cancela consultas; secretario+ ainda agenda (D-26).

### W-CAT-05 Remover servico

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-03, RN-32.
- Regras: Soft delete. Historico e relatorios preservados. Lista das consultas futuras para tratar.

### W-CAT-06 Servicos iniciais da unidade

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-06, RF-ODO-11.
- Regras: Pode: catalogo padrao odonto ao criar unidade, editavel.

### W-CAT-08 Oculto, desabilitado ou removido

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-02, RF-CAT-03, RF-CAT-08, RN-32, RN-33.
- Regras: Comparativo: oculto (recepcao ainda agenda), desabilitado (ninguem agenda, paciente ve Indisponivel no momento, motivo obrigatorio, reversivel) e removido (soft delete, lista de futuras).

### W-CAT-09 Desabilitar: motivo obrigatorio

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-33.
- Regras: Desabilitar temporariamente: justificativa SEMPRE obrigatoria (so a equipe a ve); paciente ve apenas Indisponivel no momento (D-80). Sem texto o botao fica desativado.

### W-CAT-10 Desabilitar: preenchido

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RF-AUD-01.
- Regras: Justificativa preenchida habilita a acao e abre o passo das consultas marcadas (W-CAT-12). Quem, quando e motivo ficam registrados.

### W-CAT-11 Servico desabilitado

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-33.
- Regras: Estado e motivo visiveis para a equipe; paciente ve so Indisponivel no momento; reabilitar a qualquer momento.

### W-AGE-27 Expediente do clinico

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-01, RF-AGE-03.
- Regras: Expediente por clinico por unidade: dias, faixas, pausas. Base da disponibilidade.

### W-AGE-28 Excecoes de expediente

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-01, RF-AGE-06.
- Regras: Excecoes: feriado, folga, horario parcial. Consulta ja marcada vira alerta.

### W-AGE-29 Nova excecao

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-01.
- Regras: Excecao por data: dia inteiro ou faixa.

### W-AGE-30 Calendario externo

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-02, RF-AGE-04, RF-AGE-05, RF-AGE-07, UC-04.
- Regras: Por clinico ou por unidade. Evento externo: 'Consulta', iniciais, codigo opaco. Sem calendario a agenda interna opera sozinha. Sincronia em ate 5 min.

### W-AGE-31 Conectar calendario

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-02, RF-AGE-03, UC-04.
- Regras: OAuth Google/Microsoft por clinico ou unidade. Importa free/busy, assina mudancas.

### W-AGE-32 Calendario: reconectar

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-05, RF-AGE-07, RF-AGE-06.
- Regras: Falha de sincronizacao: agenda interna segue; polling de reserva; conflitos viram alerta.

### W-ODO-12 Orcamentos

- Arquivo: secretario.excalidraw. Requisitos: RF-ODO-08, RN-36, RF-PRO-07.
- Regras: Secretario ve valor e status do orcamento, nunca procedimentos por dente.

### W-ODO-13 Orcamento (secretario)

- Arquivo: secretario.excalidraw. Requisitos: RF-ODO-08, RF-ODO-07, RF-ODO-11, RN-35, RN-36.
- Regras: Secretario agenda sessoes pelo servico vinculado. Orcamento aprovado e imutavel (RN-35).

### W-SEC-01 Mais (secretario)

- Arquivo: secretario.excalidraw. Requisitos: RF-IAM-06, RN-34.
- Regras: Aba Mais do secretario: destinos que nao cabem nas 4 abas. Nenhum destino clinico.

### D-AGE-14 Agenda em lista e detalhe da consulta (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-11, RF-AGE-10, RF-AGE-15, RN-01, RF-PAC-18.
- Cobre as telas mobile: W-AGE-18, W-AGE-19.
- Regras: Lista a esquerda, detalhe com acoes a direita.

### D-AGE-15 Remarcar e cancelar (dialogos) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-10, RF-AGE-22, RN-38, RN-10, RN-11, RN-12, RN-13, RF-PAG-06.
- Cobre as telas mobile: W-AGE-20, W-AGE-21.
- Regras: Dois dialogos sobre a agenda.

### D-AGE-16 Falta e reverter (dialogos) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-14, RF-PAG-15, RN-14, RN-15, RF-AGE-20.
- Cobre as telas mobile: W-AGE-22, W-AGE-23.
- Regras: Falta e reversao em dialogos.

### D-AGE-17 Conflitos e bloqueios por faltas (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-06, RF-AGE-21, RN-15, UC-04.
- Cobre as telas mobile: W-AGE-24, W-AGE-25, W-AGE-26.
- Regras: Conflito a esquerda; tabela de bloqueios com popover de desbloqueio.

### D-PAG-04 Caixa: pagamentos, balcao e estorno (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-04, RF-PAG-07, RF-PAG-05, RF-PAG-03, RN-16, RF-PAG-16.
- Cobre as telas mobile: W-PAG-08, W-PAG-09, W-PAG-10.
- Regras: Tabela de pagamentos; painel de balcao e estorno a direita.

### D-CAT-01 Servicos: lista e edicao (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-01, RF-CAT-02, RF-CAT-05, RF-CAT-07, RF-CAT-08, RF-ODO-11.
- Cobre as telas mobile: W-CAT-01, W-CAT-02, W-CAT-03, W-CAT-07.
- Regras: Mestre-detalhe: lista com estados distintos e formulario com materiais, duracao tipica, preco sugerido e acoes de desabilitar/remover.

### D-CAT-02 Ocultar, remover e servicos iniciais (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-02, RF-CAT-03, RF-CAT-06, RN-32, RN-33.
- Cobre as telas mobile: W-CAT-04, W-CAT-05, W-CAT-06.
- Regras: Tres paineis: ocultar, remover (lista de futuras), catalogo padrao.

### D-CAT-03 Desabilitar, reabilitar e estados (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RF-CAT-02, RF-CAT-03, RN-33.
- Cobre as telas mobile: W-CAT-08, W-CAT-09, W-CAT-10, W-CAT-11.
- Regras: Desabilitar com justificativa obrigatoria, detalhe do desabilitado com reabilitar e comparativo de estados.

### D-AGE-18 Expediente e excecoes (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-01, RF-AGE-06.
- Cobre as telas mobile: W-AGE-27, W-AGE-28, W-AGE-29.
- Regras: Semana padrao e excecoes lado a lado.

### D-AGE-19 Calendario externo (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-AGE-02, RF-AGE-04, RF-AGE-05, RF-AGE-07, UC-04.
- Cobre as telas mobile: W-AGE-30, W-AGE-31, W-AGE-32.
- Regras: Lista com status, erro e conexao OAuth.

### D-ODO-12 Orcamentos (secretario) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-ODO-08, RF-ODO-07, RN-35, RN-36.
- Cobre as telas mobile: W-ODO-12, W-ODO-13.
- Regras: Tabela e detalhe sem conteudo clinico.

### W-PRO-04 Anamnese: versoes

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-02, RF-PRO-01, RF-PRO-06, RF-PRO-08.
- Regras: Atualizar cria nova versao; anteriores legiveis. Leitura auditada.

### W-PRO-05 Evolucoes

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-04, RF-PRO-05, RF-PRO-06, RN-21, RN-23.
- Regras: Lista append-only. Clinico com papel ativo na unidade le (RN-23).

### W-PRO-06 Evolucao e adendos

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-05, RN-21, UC-07, RF-PRO-08.
- Regras: Original intacto; adendos referenciam o original com data, hora e motivo. Auditoria registra.

### W-PRO-07 Adendo

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-05, RN-21, UC-07.
- Regras: Adendo do autor com motivo obrigatorio. Correcao so por adendo (D-12).

### W-PRO-08 Evolucao de outro clinico

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-06, RN-21, D-11.
- Regras: Leitura permitida a clinico com papel ativo; so o autor adenda (botao desativado com motivo).

### W-PRO-09 Receita e atestado

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-10, RF-PRO-12, RF-NOT-11, RF-PRO-08.
- Regras: Pode: PDF com dados do clinico (CRO). Disponivel no app e por e-mail (D-14). Acesso auditado.

### W-PRO-11 Assinar com ICP-Brasil

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-12, RF-PRO-10.
- Regras: Pode: assinatura ICP-Brasil em evolucao, receita e atestado.

### W-PRO-12 Anexos clinicos

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-11, RF-PRO-08, RF-PRO-07.
- Regras: Pode: imagem, raio-X, PDF no prontuario. Abrir e auditado.

### W-PRO-13 Modelos de evolucao

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-15, RF-PRO-04.
- Regras: Pode: modelos de evolucao por clinico; aplicados na tela de evolucao, editaveis antes de registrar.

### W-PRO-14 Escrita bloqueada

- Arquivo: clinico.excalidraw. Requisitos: RF-IAM-14, RN-22, RF-IAM-08.
- Regras: CRO pendente ou inativo: leitura do historico proprio mantida, escrita bloqueada.

### W-ODO-02 Odontograma: lista

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-04, RF-ODO-02.
- Regras: Alternativa acessivel em lista (dente, face, condicao) equivalente ao grafico. Estado em texto.

### W-ODO-03 Odontograma: historico

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-03, RF-PRO-04.
- Regras: Cada alteracao datada e ligada a evolucao. Estado em data passada consultavel.

### W-ODO-04 Odontograma: denticao decidua

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-01, RF-ODO-02.
- Regras: Notacao FDI, denticao decidua 51-85 alternavel com a permanente.

### W-ODO-05 Marcar dente e faces

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-02, RF-ODO-03, RF-ODO-05.
- Regras: Marcacao por dente e face (M, D, O/I, V, L/P): condicao existente e procedimento planejado ou realizado. Legenda fixa.

### W-ODO-06 Plano de tratamento

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-05, RF-ODO-11, RN-35.
- Regras: Procedimentos por dente/face, quantidade, valor, etapas. So o autor altera; outro clinico cria nova versao.

### W-ODO-07 Adicionar ao plano

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-05, RF-ODO-11.
- Regras: Procedimento vem do catalogo da unidade; servico vinculado define a duracao da sessao.

### W-ODO-08 Orcamento (clinico)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-06, RN-35, RF-NOT-04, UC-06.
- Regras: Orcamento gerado do plano; envio notifica o paciente. Aprovado e imutavel (RN-35).

### W-ODO-09 Aprovacao presencial

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-06, RN-35, RF-AUD-01.
- Regras: Paciente sem conta: aprovacao presencial registrada pelo clinico com aceite assinado na tela.

### W-ODO-10 Orcamento para aprovar

- Arquivo: paciente.excalidraw. Requisitos: RF-ODO-06, RF-NOT-04, RN-35, RF-PAC-03, UC-06.
- Regras: Paciente (ou responsavel) aprova total ou parcial. Registra data, hora e versao.

### W-ODO-11 Orcamento aprovado

- Arquivo: paciente.excalidraw. Requisitos: RF-ODO-06, RF-ODO-07, RF-ODO-08, UC-06.
- Regras: Aprovado gera procedimentos pendentes; secretario agenda sessoes.

### W-PAG-06 Pagar orcamento

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-10, RF-PAG-02, RF-PAG-01.
- Regras: Pode: pagamento do orcamento a vista ou parcelado no cartao.

### W-ODO-14 Procedimentos pendentes

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-07, RF-PRO-04.
- Regras: Plano aprovado gera pendentes; realizado na evolucao baixa o pendente.

### W-ODO-15 Catalogo de procedimentos

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-11, RF-ODO-10.
- Regras: Catalogo por unidade: codigo, nome, preco padrao, servico vinculado. Catalogo inicial padrao editavel.

### W-ODO-16 Procedimento: editar

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-11.
- Regras: Servico agendavel vinculado define duracao da sessao.

### D-PRO-02 Anamnese e evolucoes (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-02, RF-PRO-04, RF-PRO-05, RF-PRO-06, RF-PRO-03, RN-21.
- Cobre as telas mobile: W-PRO-04, W-PRO-05, W-PRO-06, W-PRO-08.
- Regras: Versoes de anamnese e evolucoes append-only com adendos.

### D-PRO-03 Adendo (dialogo) (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-05, RN-21, UC-07.
- Cobre as telas mobile: W-PRO-07.
- Regras: Dialogo de adendo: original visivel, motivo obrigatorio.

### D-PRO-04 Receita, atestado e assinatura (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-10, RF-PRO-12, RF-NOT-11.
- Cobre as telas mobile: W-PRO-09, W-PRO-11.
- Regras: Formulario e previa do PDF lado a lado; assinatura ICP.

### D-PRO-05 Anexos e modelos de evolucao (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-PRO-11, RF-PRO-15, RF-PRO-08.
- Cobre as telas mobile: W-PRO-12, W-PRO-13.
- Regras: Anexos e modelos em duas colunas.

### D-PRO-06 Escrita bloqueada (registro inativo) (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-IAM-14, RN-22.
- Cobre as telas mobile: W-PRO-14.
- Regras: Escrita bloqueada, leitura mantida.

### D-ODO-02 Odontograma: lista, historico e deciduo (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-01, RF-ODO-03, RF-ODO-04.
- Cobre as telas mobile: W-ODO-02, W-ODO-03, W-ODO-04.
- Regras: Grafico, lista equivalente e historico juntos. Alterna permanente/decidua.

### D-ODO-03 Marcar dente e legenda (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-02, RF-ODO-05.
- Cobre as telas mobile: W-ODO-05.
- Regras: Grafico e painel de dente/face com legenda fixa.

### D-ODO-04 Plano de tratamento e itens pendentes (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-05, RF-ODO-07, RF-ODO-11, RN-35.
- Cobre as telas mobile: W-ODO-06, W-ODO-07, W-ODO-14.
- Regras: Tabela do plano, pendentes e formulario de inclusao.

### D-ODO-05 Orcamento e aprovacao presencial (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-06, RN-35.
- Cobre as telas mobile: W-ODO-08, W-ODO-09.
- Regras: Orcamento e aprovacao presencial.

### D-ODO-06 Orcamento do paciente: aprovar e pagar (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-ODO-06, RF-PAG-10, UC-06.
- Cobre as telas mobile: W-ODO-10, W-ODO-11, W-PAG-06.
- Regras: Aprovacao parcial e pagamento lado a lado.

### D-ODO-07 Catalogo de procedimentos (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-ODO-11, RF-ODO-10.
- Cobre as telas mobile: W-ODO-15, W-ODO-16.
- Regras: Catalogo por unidade em tabela com edicao.

### W-ADM-01 Mais (admin)

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-02, RF-ORG-03, RF-IAM-07, RF-ORG-06, RF-AUD-03, RN-34.
- Regras: Aba Mais do admin: gestao da organizacao. Nenhum destino clinico (D-11).

### W-ORG-01 Unidades

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-02.
- Regras: Unidades da organizacao: cadastro e edicao pelo admin.

### W-ORG-02 Unidade: dados

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-02, RF-CAT-06, RN-04, UC-10, RF-ORG-09.
- Regras: Nome, endereco com geolocalizacao, telefone e WhatsApp da unidade (D-76), fuso, especialidade. Odonto cria catalogo padrao (Pode).

### W-ORG-03 Politicas: cobranca e estorno

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-03, RF-PAG-03, RN-10, RN-11, RN-12.
- Regras: Momento de cobranca e politica de estorno (X horas, P%). Politicas por unidade.

### W-ORG-04 Politicas: faltas e agenda

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-03, RF-AGE-09, RF-AGE-21, RF-AGE-23, RN-14, RN-15, RN-03, RF-AUD-01.
- Regras: Falta (R%), bloqueio (N faltas em M meses), confirmacao do autoagendamento e prazo, antecedencia min/max. Mudanca de politica auditada.

### W-ORG-05 Conta de recebimento

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-06, RF-PAG-08, RF-PAG-01, UC-10, UC-10.
- Regras: Subconta Asaas por unidade ou organizacao. Split: valor cai na subconta; taxa de plataforma configuravel (0 no MVP).

### W-ORG-06 Pagina publica e QR

- Arquivo: admin.excalidraw. Requisitos: RF-BUS-01, RF-BUS-03, RF-IAM-15, RF-ORG-01.
- Regras: Slug unico, link e QR gerado. Organizacao escolhe aparecer na busca (Pode).

### W-ORG-07 Marca

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-05.
- Regras: Pode: logo e cor de destaque. Verifica contraste. Vale para pagina publica e e-mails.

### W-IAM-19 Equipe

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-06, RF-IAM-07, RF-IAM-14.
- Regras: Equipe da unidade com papel e situacao do registro profissional.

### W-IAM-20 Convidar usuario

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-07, RF-IAM-06.
- Regras: Convite por e-mail para secretario, clinico ou admin; link de aceite valido 7 dias.

### W-IAM-21 Profissional: registro

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-14, RF-IAM-08, RN-22, RF-AUD-01.
- Regras: Admin valida registro (CRO) antes de liberar escrita; inativar bloqueia escrita e mantem leitura do historico proprio.

### W-IAM-22 Papeis por unidade

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-06, RN-34, D-11, RF-AUD-01.
- Regras: Papeis por unidade; admin que tambem e clinico usa o papel clinico para ler. Mudanca de papel auditada.

### W-IAM-23 Inativar registro

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-14, RN-22, RF-AUD-01.
- Regras: Inativar bloqueia escrita e mantem leitura do historico proprio. Motivo obrigatorio.

### W-AUD-01 Auditoria da unidade

- Arquivo: admin.excalidraw. Requisitos: RF-AUD-03, RF-AUD-01, RF-AUD-02, RF-PRO-07, UC-08.
- Regras: Admin consulta auditoria da unidade. Sem conteudo clinico. Tentativas negadas aparecem.

### W-AUD-02 Evento de auditoria

- Arquivo: admin.excalidraw. Requisitos: RF-AUD-02, RF-AUD-05, RF-PRO-08.
- Regras: Ator, papel, tenant, unidade, acao, recurso, data UTC, IP, resultado. Retencao 20 anos (prontuario) / 5 anos (demais), sem tela (backend).

### W-PAG-11 Conciliacao diaria

- Arquivo: admin.excalidraw. Requisitos: RF-PAG-11, RF-PAG-05.
- Regras: Pode: divergencia diaria sistema x gateway vira alerta para admin.

### W-IND-01 Indicadores

- Arquivo: admin.excalidraw. Requisitos: UC-09, RF-IND-01, RF-IND-02, RF-IND-03, RF-IND-04, RF-IND-06, RF-IND-10.
- Regras: Periodos, comparacao com anterior, filtros, metricas, grafico com tabela alternativa. Admin ve unidades vinculadas.

#### Wireframe texto W-IND-01 (360) — add-indicators-ui

```
+------------------------------+
| Indicadores                  |
| [Mes v] [Filtros (2)]        |  <- Filtros abre sheet
| 01/12 a 31/12 · vs nov       |
| +-----------+ +-----------+  |
| |Agendadas  | |Realizadas |  |
| | 128       | | 97        |  |
| | ^ +12% vs | | v -3% vs  |  |
| +-----------+ +-----------+  |
| (ocupacao, faltas, receita*, |
|  ticket*, novos...)          |
| [Grafico | Tabela]           |
| Agendadas  ######## 128      |
|            ######   114      |
| ...                          |
+------------------------------+
* receita/ticket so quando API manda (papel).
Sheet: Periodo livre (de/ate), Clinico, Servico, [Limpar] [Aplicar].
Suprimido: "Dados insuficientes" no card.
```

#### Wireframe texto D-IND-01 (1280)

```
| Indicadores   [Mes v] [Clinico v] [Servico v] [Aplicar]       |
| [card][card][card][card]                                      |
| [card][card][card][card]                                      |
| +---- Grafico atual x anterior ----+ +---- Tabela ----------+ |
| | barras                           | | Metrica|Atual|Ant|Var| |
| +----------------------------------+ +----------------------+ |
```

### W-IND-02 Indicadores: tabela

- Arquivo: admin.excalidraw. Requisitos: RF-IND-06, RF-IND-01, RF-IND-03.
- Regras: Tabela alternativa acessivel ao grafico, com comparacao ao periodo anterior.

### W-IND-03 Filtros e periodo

- Arquivo: admin.excalidraw. Requisitos: RF-IND-01, RF-IND-02, RF-IND-05.
- Regras: Periodo livre e filtros por unidade, clinico e servico. Filtro persiste por usuario. Combinacao que exponha servico por paciente e suprimida (k<5).

### W-IND-04 Exportar indicadores

- Arquivo: admin.excalidraw. Requisitos: RF-IND-07, RF-AUD-01.
- Regras: Pode: exportacao CSV/PDF do dashboard. Exportacao e evento auditado.

### W-IND-05 Indicadores clinicos (anonimizados)

- Arquivo: admin.excalidraw. Requisitos: RF-IND-05, RN-30, RN-36, RF-PRO-07.
- Regras: Indicador clinico so agregado e anonimizado para admin/super admin. Grupo < 5 mostra 'dados insuficientes'.

### W-IND-06 Plano de tratamento: orcado x aprovado

- Arquivo: admin.excalidraw. Requisitos: RF-IND-09, RF-IND-05, RN-30.
- Regras: Pode: orcado x aprovado x realizado, agregado, sem paciente identificado.

### W-IND-07 Indicadores operacionais

- Arquivo: secretario.excalidraw. Requisitos: RF-IND-04, RF-IND-10, RF-IND-03, RF-IND-02.
- Regras: Secretario: unidades vinculadas; agendadas, realizadas, canceladas (paciente x clinica), faltas, ocupacao e novos pacientes da unidade. Sem receita nem ticket medio (RF-IND-10).

### W-SUP-01 Organizacoes

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-01, RF-ORG-04, RF-IND-04.
- Regras: Super admin ve organizacoes (cadastro), nao dado clinico.

### W-SUP-02 Nova organizacao

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-01, RF-IAM-07, UC-10, UC-10.
- Regras: Cria tenant (razao social, CNPJ, slug unico, responsavel) e convida primeiro admin.

### W-SUP-03 Organizacao

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-04, RF-AUD-04, RF-AUD-03.
- Regras: Detalhe da organizacao: suspender, suporte, auditoria. Sem dado clinico.

### W-SUP-04 Suspender organizacao

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-04, RN-39, RF-PAC-11, RF-PAC-12, RF-AUD-01.
- Regras: Suspensa bloqueia login de todos exceto super admin; dados preservados; canal do titular segue ativo.

### W-SUP-05 Organizacao suspensa

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-04.
- Regras: Reativar organizacao suspensa.

### W-SUP-06 Painel da plataforma

- Arquivo: super-admin.excalidraw. Requisitos: RF-IND-08, RF-IND-04, RN-30.
- Regras: Organizacoes ativas, usuarios ativos, volume de consultas e pagamentos, falhas de integracao. Sem dado clinico.

### W-SUP-07 Acesso de suporte

- Arquivo: super-admin.excalidraw. Requisitos: RF-AUD-04, RF-AUD-01, RF-PRO-07.
- Regras: Suporte a dado cadastral exige motivo e e auditado. Nunca dado clinico.

### W-SUP-08 Dados cadastrais (suporte)

- Arquivo: super-admin.excalidraw. Requisitos: RF-AUD-04, RF-PRO-07, RN-36.
- Regras: Somente dado cadastral. Banner do motivo. Sem prontuario.

### W-AUD-03 Auditoria da plataforma

- Arquivo: super-admin.excalidraw. Requisitos: RF-AUD-03, RF-AUD-04, RF-AUD-01, RF-AUD-05.
- Regras: Super admin consulta auditoria da plataforma. Sem conteudo clinico.

### W-PUB-02 Buscar clinicas

- Arquivo: comum.excalidraw. Requisitos: RF-BUS-02, RF-BUS-03, RF-BUS-01.
- Regras: Pode: busca publica por distancia, cidade ou bairro (D-27). So organizacoes que optaram por aparecer.

### W-PUB-03 Busca sem localizacao

- Arquivo: comum.excalidraw. Requisitos: RF-BUS-02, RF-BUS-03.
- Regras: Estado sem permissao de localizacao: busca manual.

### D-ORG-01 Unidades e dados da unidade (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-02, RF-CAT-06, RF-ORG-09.
- Cobre as telas mobile: W-ADM-01, W-ORG-01, W-ORG-02.
- Regras: Lista de unidades e formulario com mapa.

### D-ORG-02 Politicas da unidade (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-03, RF-AGE-09, RF-AGE-23, RN-10, RN-11, RN-14, RN-15, RN-03.
- Cobre as telas mobile: W-ORG-03, W-ORG-04.
- Regras: Todos os campos de RF-ORG-03 em duas colunas.

### D-ORG-03 Recebimento, pagina publica e marca (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-ORG-06, RF-PAG-08, RF-BUS-01, RF-BUS-03, RF-ORG-05.
- Cobre as telas mobile: W-ORG-05, W-ORG-06, W-ORG-07.
- Regras: Tres paineis: subconta, pagina/QR, marca.

### D-IAM-10 Equipe, registro profissional e convite (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-06, RF-IAM-07, RF-IAM-14, RF-IAM-08, RN-22.
- Cobre as telas mobile: W-IAM-19, W-IAM-21.
- Regras: Tabela da equipe e painel de registro profissional.

### D-IAM-11 Convidar, papeis e inativar (dialogos) (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-IAM-07, RF-IAM-06, RF-IAM-14, RN-22, D-11.
- Cobre as telas mobile: W-IAM-20, W-IAM-22, W-IAM-23.
- Regras: Tres dialogos da equipe.

### D-AUD-01 Auditoria: lista e detalhe (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-AUD-03, RF-AUD-02, RF-AUD-01, RF-PRO-07.
- Cobre as telas mobile: W-AUD-01, W-AUD-02.
- Regras: Tabela e detalhe do evento.

### D-PAG-05 Conciliacao diaria (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-PAG-11, RF-PAG-05.
- Cobre as telas mobile: W-PAG-11.
- Regras: Tabela de divergencias.

### D-IND-01 Dashboard: grafico, tabela e filtros (desktop)

- Arquivo: admin.excalidraw. Requisitos: UC-09, RF-IND-01, RF-IND-02, RF-IND-03, RF-IND-06, RF-IND-07, RF-IND-04.
- Cobre as telas mobile: W-IND-01, W-IND-02, W-IND-03, W-IND-04.
- Regras: Dashboard com periodos, comparacao, filtros, cards, grafico e tabela equivalente visiveis juntos, menu de exportacao.

### D-IND-02 Indicadores clinicos anonimos e planos (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-IND-05, RN-30, RN-36, RF-IND-09.
- Cobre as telas mobile: W-IND-05, W-IND-06.
- Regras: Indicador clinico agregado com supressao k<5 e planos orcado x aprovado x realizado.

### D-IND-03 Indicadores operacionais (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-IND-04, RF-IND-10, RF-IND-03.
- Cobre as telas mobile: W-IND-07.
- Regras: Visao do secretario: sem receita e ticket medio.

### D-SUP-01 Organizacoes e nova organizacao (desktop)

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-01, RF-ORG-04, RF-AUD-04.
- Cobre as telas mobile: W-SUP-01, W-SUP-03.
- Regras: Lista de organizacoes com detalhe.

### D-SUP-02 Criar, suspender e reativar (dialogos) (desktop)

- Arquivo: super-admin.excalidraw. Requisitos: RF-ORG-01, RF-ORG-04, RN-39, RF-IAM-07.
- Cobre as telas mobile: W-SUP-02, W-SUP-04, W-SUP-05.
- Regras: Tres dialogos: criar, suspender, reativar.

### D-SUP-03 Painel da plataforma (desktop)

- Arquivo: super-admin.excalidraw. Requisitos: RF-IND-08, RF-IND-04.
- Cobre as telas mobile: W-SUP-06.
- Regras: Painel da plataforma.

### D-SUP-04 Suporte e auditoria da plataforma (desktop)

- Arquivo: super-admin.excalidraw. Requisitos: RF-AUD-04, RF-AUD-03, RF-AUD-01, RF-AUD-05.
- Cobre as telas mobile: W-SUP-07, W-SUP-08, W-AUD-03.
- Regras: Suporte com motivo obrigatorio e auditoria da plataforma.

### D-PUB-02 Buscar clinicas (desktop)

- Arquivo: comum.excalidraw. Requisitos: RF-BUS-02, RF-BUS-03.
- Cobre as telas mobile: W-PUB-02, W-PUB-03.
- Regras: Busca publica com mapa e estado sem localizacao.

### W-PAG-12 Reservado: pagar na clinica

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-16, RF-PAG-04, RF-ORG-09, RN-14, RN-15, RN-01.
- Regras: Confirmacao honesta (D-75): horario reservado, pagamento no dia, politica de falta da unidade vale. Status 'Pagamento na clinica'. Volta ao pagamento digital a qualquer hora.

### W-AGE-33 Consulta: pagamento na clinica

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-16, RF-ORG-09, RF-AGE-13, RN-15.
- Regras: Detalhe com status 'Pagamento na clinica'; cancelar sem estorno (nada pago); contatos da unidade.

### D-PAG-06 Pagar na clinica (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-16, RF-ORG-09, RF-AGE-13, RN-14, RN-15.
- Cobre as telas mobile: W-PAG-12, W-AGE-33.
- Regras: Confirmacao e detalhe lado a lado.

### W-AGE-34 Falta: pagamento na clinica

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-16, RF-AGE-14, RF-AGE-21, RN-14, RN-15.
- Regras: Falta de quem ia pagar na clinica: sem retencao (nada a reter), mas contador e bloqueio por faltas (RN-15) seguem valendo.

### D-AGE-20 Falta com pagamento na clinica (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-PAG-16, RF-AGE-14, RN-14, RN-15.
- Cobre as telas mobile: W-AGE-34.
- Regras: Dialogo de falta sem retencao.

### W-IAM-24 Meu perfil: contato (desligado)

- Arquivo: clinico.excalidraw. Requisitos: RF-IAM-16, RF-ORG-09.
- Regras: Toggle opcional, padrao desligado: paciente so ve o contato da unidade.

### W-IAM-25 Meu perfil: contato (ligado)

- Arquivo: clinico.excalidraw. Requisitos: RF-IAM-16, RF-ORG-09, RF-PAC-18.
- Regras: Ligado: numero visivel ao paciente nas consultas com o clinico (previa do que ele ve). Ligar/WhatsApp: wa.me.

### D-IAM-12 Meu perfil: contato com pacientes (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-IAM-16, RF-ORG-09.
- Cobre as telas mobile: W-IAM-24, W-IAM-25.
- Regras: Os dois estados do toggle de numero publico.

### W-PAC-18 CPF ja cadastrado

- Arquivo: secretario.excalidraw. Requisitos: RF-PAC-09, RF-PAC-02, RF-PAC-08.
- Regras: Duplicidade por CPF dentro da organizacao bloqueia o segundo cadastro. Saida: abrir ficha existente.

### W-NOT-04 Confirmar pelo lembrete

- Arquivo: paciente.excalidraw. Requisitos: RF-NOT-07, RF-NOT-04, RN-10, RN-11, RN-31.
- Regras: Pode: confirmar ou cancelar pelo link do lembrete. Cancelar mostra estorno antes de concluir.

### D-PAC-02 Novo paciente e CPF duplicado (dialogo) (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-PAC-02, RF-PAC-09.
- Cobre as telas mobile: W-PAC-02, W-PAC-18.
- Regras: Cadastro rapido em dialogo com bloqueio de CPF duplicado.

### D-NOT-03 Confirmar pelo lembrete (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-NOT-07, RN-10, RN-11.
- Cobre as telas mobile: W-NOT-04.
- Regras: Landing do lembrete.

### D-HOME-01 Inicio do paciente (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAC-13, RF-AGE-13, RF-NOT-08, RF-ORG-09.
- Cobre as telas mobile: W-HOME-01.
- Regras: Inicio do paciente em duas colunas.

### D-PAG-01 Pagamento Pix e confirmacao (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-PAG-02, RF-PAG-05, RF-AGE-12, RF-AGE-19, UC-01, RF-PAG-16.
- Cobre as telas mobile: W-PAG-01, W-AGE-04.
- Regras: Pix com QR e confirmacao em tempo real; confirmacao com .ics.

### D-AGE-08 Consulta cancelada (desktop)

- Arquivo: paciente.excalidraw. Requisitos: UC-03, RN-10, RN-12, RN-13, RF-PAG-06.
- Cobre as telas mobile: W-AGE-08.
- Regras: Confirmacao de cancelamento com valor devolvido.

### W-CLI-03 Mais (clinico)

- Arquivo: clinico.excalidraw. Requisitos: RF-IND-04, RF-IND-10, RF-AGE-01, RF-AGE-02, RF-ODO-11, RF-IAM-16.
- Regras: Aba Mais do clinico: indicadores proprios, catalogo, expediente, calendario. Nenhum destino de admin.

### W-IND-08 Meus indicadores

- Arquivo: clinico.excalidraw. Requisitos: RF-IND-10, RF-IND-04, RF-IND-03, RF-IND-01, RF-IND-02, RF-IND-06, RN-30.
- Regras: Clinico: ocupacao propria (e da unidade), receita, ticket medio e novos pacientes so proprios. Grafico com tabela alternativa. Sem conteudo clinico.

### W-IND-10 Indicadores da unidade (clinico)

- Arquivo: clinico.excalidraw. Requisitos: RF-IND-10, RF-IND-04, RF-IND-03, RF-IND-06.
- Regras: Clinico ve da unidade agendadas, realizadas, canceladas (paciente x clinica), faltas e ocupacao. Receita e ticket medio nao existem na visao da unidade. Tabela alternativa.

### W-IND-09 Indicadores (rolagem)

- Arquivo: admin.excalidraw. Requisitos: RF-IND-03, RF-IND-04, RF-IND-10, RF-IND-05, UC-09.
- Regras: Admin: demais metricas (agendadas, canceladas paciente x clinica, ticket medio, novos pacientes). Continuacao de W-IND-01.

### D-IND-04 Meus indicadores (clinico) (desktop)

- Arquivo: clinico.excalidraw. Requisitos: RF-IND-10, RF-IND-04, RF-IND-03, RF-IND-01, RF-IND-06, RF-IND-02.
- Cobre as telas mobile: W-CLI-03, W-IND-08, W-IND-10.
- Regras: Clinico: alterna meus numeros e unidade; receita e ticket so proprios; grafico e tabela juntos.

### D-IND-05 Indicadores do admin: demais metricas (desktop)

- Arquivo: admin.excalidraw. Requisitos: RF-IND-03, RF-IND-04, RF-IND-10, UC-09.
- Cobre as telas mobile: W-IND-09.
- Regras: Admin: metricas restantes incl. canceladas paciente x clinica, ticket medio e novos pacientes.

### W-CAT-12 Desabilitar: cancelar todos

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-12, RN-13, RN-01, RF-NOT-04, RF-PAG-06, RF-AGE-04.
- Regras: Apos confirmar a desabilitacao: manter, cancelar todos ou cancelar a partir de uma data, com a contagem. Cancelar = cancelada_clinica, estorno integral (RN-12) e aviso ao paciente (D-80).

### W-CAT-13 Desabilitar: cancelar a partir de

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-12, RN-13, RF-NOT-04, RF-NOT-05, RN-31.
- Regras: Cancelar a partir de uma data (date picker): mostra quantas das marcadas sao afetadas. Aviso sem dado clinico (RN-31).

### W-CAT-14 Desabilitacao concluida

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-12, RF-AUD-01.
- Regras: Resumo do resultado: 8 consultas canceladas, pacientes avisados, estorno integral. Toast de confirmacao.

### D-CAT-04 Desabilitar: consultas marcadas (desktop)

- Arquivo: secretario.excalidraw. Requisitos: RF-CAT-08, RN-12, RN-13, RF-NOT-04.
- Cobre as telas mobile: W-CAT-12, W-CAT-13, W-CAT-14.
- Regras: Tres paineis: cancelar todos, a partir de uma data e resumo do resultado.

### W-AGE-35 Escolher servico

- Arquivo: paciente.excalidraw. Requisitos: RF-CAT-08, RF-AGE-08, RN-05, UC-01.
- Regras: Lista de servicos do agendamento: servico desabilitado aparece indisponivel (sem motivo), nao selecionavel. Nunca mostra a justificativa interna (D-80).

### D-AGE-21 Agendar: escolher servico (desktop)

- Arquivo: paciente.excalidraw. Requisitos: RF-CAT-08, RF-AGE-08, RF-ORG-09, UC-01.
- Cobre as telas mobile: W-AGE-35.
- Regras: Lista de servicos com item indisponivel e orientacao ao paciente, sem expor motivo.

## Mudancas da rodada D-74 a D-79

- `W-IAM-03`, `W-IAM-01`, `W-CFG-02` e desktops: login social = Google, Microsoft e Facebook (D-74, RF-IAM-03).
- `W-PAG-01`, `W-PAG-03`, `W-PAG-04` e desktops: link discreto `Prefiro pagar na clinica` abaixo das opcoes digitais, sempre presente (D-75, RF-PAG-16). `W-PAG-12`: confirmacao honesta. `W-AGE-33`: status `Pagamento na clinica`. `W-AGE-34`: falta sem retencao, contador segue (RN-15). `W-PAG-08`: pendente no balcao.
- `W-PAG-04`: recusa oferece outro cartao, Pix e pagar na clinica; reserva mantida (D-79).
- `W-ORG-02`: telefone e WhatsApp da unidade (RF-ORG-09). `W-HOME-01`, `W-AGE-06`, `W-AGE-33`, `W-PUB-01`: botoes Ligar e WhatsApp (wa.me) para o paciente. `W-IAM-24`, `W-IAM-25`: clinico divulga o proprio numero, padrao desligado (RF-IAM-16). `W-REC-01`, `W-CLI-01`, `W-PAC-01`, `W-PAC-03`, `W-AGE-19`, `W-CLI-02`: acoes rapidas da equipe (RF-PAC-18). WhatsApp aqui abre link wa.me; nao e o canal de notificacao de D-37.
- `W-CAT-01` a `W-CAT-11`: servicos com estados distintos (visivel, oculto, desabilitado, removido), materiais, duracao tipica, preco sugerido editavel e desabilitar temporariamente com justificativa obrigatoria (D-77, RF-CAT-07, RF-CAT-08). Secretario, clinico e admin gerenciam.
- D-80: servico desabilitado aparece ao paciente como `Indisponivel no momento`, sem motivo (`W-PUB-01`, `W-AGE-35`, `D-PUB-01`, `D-AGE-21`). `W-CAT-12` a `W-CAT-14`, `D-CAT-04`: ao desabilitar, decidir sobre as consultas marcadas (manter, cancelar todos, cancelar a partir de), com contagem, estorno integral (RN-12), aviso aos pacientes e resumo.
- Desenho dividido em 6 arquivos por perfil (D-78).

### Variantes de tema escuro

- `W-HOME-01-DARK`, `W-REC-01-DARK`, `W-CLI-02-DARK`, `W-IND-01-DARK`: mesma estrutura das telas claras, tokens escuros de `design-system.md` (D-66). Nenhuma regra nova.

<!-- gen:fim -->
