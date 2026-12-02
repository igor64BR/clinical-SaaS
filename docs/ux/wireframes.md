# Wireframes (especificacao textual)

Visual oficial: [`docs/wireframes/mvp.excalidraw`](../wireframes/mvp.excalidraw) (D-72). Este arquivo guarda IDs, regras e notas por tela.

Baixa fidelidade (D-62). Caixa de 36 colunas = tela de 360 px. `[ Botao ]` = acao primaria, `( Botao )` = secundaria, `< >` = voltar/avancar, `( )` radio, `[x]` checkbox, `___` campo, `>` item navegavel, `!` alerta.
Texto entre aspas ou dentro da caixa e texto final de UI em pt-BR.
Notas por tela: heuristica de Nielsen (N1..N10), acessibilidade (A11y) e regra de origem.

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
| Camila Souza                  >  |
| CPF ***.456.789-** . (41) 9...21 |
|----------------------------------|
| Camila Rocha                  >  |
| CPF ***.111.222-** . (41) 9...07 |
|----------------------------------|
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
| Qua, 9 dez                   v   |
| Horario                          |
| [08:00] [10:40] [14:30]          |
|                                  |
| [x] Avisar paciente              |
| [         Agendar            ]   |
+----------------------------------+
```

- Lista inclui servico oculto (RF-CAT-02). Horarios ja descontam calendario externo (RF-AGE-03).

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
| Minha agenda . Qua, 9 dez        |
+----------------------------------+
| Agora                            |
| 14:30 Camila Souza            >  |
|       Limpeza . Chegou         |
|       Primeira consulta          |
|----------------------------------|
| 15:10 Joao Silva              >  |
|       Restauracao . Confirmada   |
+----------------------------------+
```

- "Agora" destaca o horario corrente. Marcador "Primeira consulta" (UC-05).

### W-CLI-02 Consulta

```
+----------------------------------+
| <  Camila Souza . 14:30          |
| Limpeza . Primeira consulta      |
+----------------------------------+
| ! Alergia: penicilina            |
|                                  |
| > Prontuario                     |
| > Odontograma                    |
| > Evolucao desta consulta        |
|                                  |
|                                  |
+----------------------------------+
| ( Falta )  [ Marcar realizada ]  |
+----------------------------------+
```

- Alerta clinico no topo (RF-PRO-03). Acoes de status fixas no rodape (RF-AGE-14).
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
