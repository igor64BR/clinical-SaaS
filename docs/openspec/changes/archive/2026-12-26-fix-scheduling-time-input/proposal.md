# fix-scheduling-time-input

## Por que

Ajuste 7 do Igor: roleta de hora no desktop e estranha. Roleta e gesto de toque, so faz sentido no celular. Junto: na Nova consulta 360 Marcar consulta/Cancelar ficam atras da tab bar.

## O que muda

- DS ganha `app-time-input`: campo HH:mm digitavel com mascara + lista de horarios livres (combobox). Aceita so horario da lista. Mesma fonte da roleta.
- DS ganha `app-time-field`: escolhe variante por breakpoint D-64. < 992 px = `app-time-wheel`; >= 992 px = `app-time-input`.
- Slot picker (modo roleta) usa `app-time-field`.
- Nova consulta: acoes em `app-action-bar` fixa acima da tab bar, com safe-area.
- Vitrine /design, `docs/ux/design-system.md` e wireframe D-AGE (desktop) atualizados.

## Impacto

- Front apenas. Sem API, sem dado.
