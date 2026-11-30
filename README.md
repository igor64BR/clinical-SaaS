# clinical-application

ERP SaaS para clínicas de saúde. O MVP atende odontologia, com núcleo genérico e módulos de especialidade plugáveis.

Estado atual: estrutura de desenvolvimento com IA e requisitos do MVP prontos para validação. Ainda não há código de aplicação.

## Onde está cada coisa

- `AGENTS.md`: regras para agentes de IA e para o time.
- `docs/requisitos/requisitos-mvp.md`: requisitos funcionais e não funcionais (Deve / Pode / Poderia).
- `docs/decisoes/registro-decisoes-mvp.md`: decisões de produto e arquitetura.
- `docs/openspec/`: specs e changes (SDD com OpenSpec).
- `.agents/skills/`: skills do projeto.

## Preparar a máquina

```bash
npm ci                 # OpenSpec, Prettier e hooks git
npm run spec -- list   # changes abertas
```

Os comandos de front-end, back-end e Docker entram na etapa de bootstrap.
