## Context

Etapa 4 so documenta (D-60). Back sem API ate etapa 5. Front: Angular zoneless + Ionic 9 + Transloco. Telas reais futuras consomem estes artefatos.

## Goals / Non-Goals

**Goals:**

- Base unica de UX que toda change de tela cita.
- Navegacao por papel sem expor link clinico a papel nao clinico (UC-08, RF-PRO-07).
- Paleta com contraste AA provado por numero.

**Non-Goals:**

- Fidelidade visual final. Wireframe e caixa e texto.
- Codigo no front.

## Decisions

- **Wireframe em Markdown/Mermaid (D-62).** Bloco ASCII para layout 360 px; Mermaid `flowchart` para fluxo entre telas. Revisa em diff de PR. Alternativa Figma descartada: fora do repo, sem diff.
- **Uma tela = um ID `W-<area>-<nn>`.** Jornada, IA e wireframe referenciam o mesmo ID. Change de tela futura cita o ID.
- **Navegacao (D-64).** Breakpoint `lg` do Ionic (992 px): abaixo tabs, acima split-pane. Mesma lista de destinos por papel nos dois. Max 5 tabs; excedente vai para "Mais".
- **Papel ativo.** Menu calculado pela uniao de papeis na unidade ativa (secao 3 do requisito). Item clinico so com papel clinico ativo. Sem item = sem rota oferecida.
- **Tokens (D-65).** Nomes em en-US (`--app-color-primary`), mapeados para variaveis Ionic (`--ion-color-primary`). Contraste calculado pela formula WCAG 2.x de luminancia relativa; tabela no doc.
- **Tema (D-66).** Classe `ion-palette-dark` no `html`. Preferencia salva por usuario: `system | light | dark`. Padrao `system`.

## Risks / Trade-offs

- [Persona sem entrevista pode errar] -> hipotese marcada `[H]`; validar apos MVP (D-61).
- [Wireframe ASCII limita leitura de densidade visual] -> fidelidade sobe na change de tela, com captura real 360 px.
- [Paleta pode nao agradar] -> aprovacao do Igor no Gate 2; troca so muda tabela de tokens.
