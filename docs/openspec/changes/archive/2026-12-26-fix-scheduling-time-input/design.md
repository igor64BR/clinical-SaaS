# Design

## Gate 1 (delegado pelo Igor, registrado pelo agente)

- Variante decidida no DS (`app-time-field`), nao na pagina: toda tela de horario herda a regra.
- Breakpoint = servico `Viewport` (992 px, D-64). Sem segundo breakpoint.
- Input: `type=text`, `inputmode=numeric`, mascara HH:mm progressiva. Lista abre no foco, filtra pelo prefixo digitado. Setas, Enter, Esc. role=combobox + listbox.
- Valor so muda quando texto bate com horario livre. Texto completo fora da lista = erro "Horário indisponível" e valor anterior fica.
- Nova consulta: botoes saem do form para `app-action-bar` (ion-footer). Submit via metodo, nao via submit do form.
