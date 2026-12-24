# clinical-application

Sistema de gestão para clínicas, vendido como SaaS. Cada cliente é uma organização (uma clínica sozinha ou uma rede com várias unidades) e os dados de uma organização nunca aparecem para outra.

O MVP começa pela odontologia. O núcleo (cadastro, agenda, pagamentos, notificações e indicadores) não sabe nada de dentes. A parte odontológica, com odontograma e plano de tratamento, entra como módulo de especialidade. A ideia é que otorrino, pneumologia ou hospital virem outros módulos sem mexer no núcleo.

## Em que pé está

O bootstrap está pronto: um back-end .NET com os 12 módulos ainda vazios, um front-end Angular + Ionic com uma página só e um Docker Compose que sobe tudo com hot-reload. Ainda não há regra de negócio.

A próxima etapa é a pesquisa de UX com as telas do front-end. Depois vem o back-end completo.

## Quem usa

São cinco papéis, e cada um faz o que o papel abaixo dele faz, mais alguma coisa:

| Papel       | O que faz                                                                                                                                                                                        |
| ----------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Paciente    | Se cadastra pelo link ou QR code da clínica, agenda e paga a consulta (Pix ou cartão), cancela ou remarca, guarda os convênios e escolhe por onde quer receber avisos.                           |
| Secretário  | Atende pelo telefone e pelo balcão, mexe na agenda da unidade inteira, conecta o Google Agenda ou o Outlook dos clínicos, cuida do catálogo de serviços e acompanha os números da semana ao ano. |
| Clínico     | Atende. Preenche anamnese, evolução e odontograma, e monta o plano de tratamento com orçamento para o paciente aprovar.                                                                          |
| Admin       | Gerencia uma ou mais unidades da organização: equipe, regras de cobrança, estorno e falta, e indicadores completos.                                                                              |
| Super admin | Opera a plataforma. Cria organizações e vê os números de todas.                                                                                                                                  |

O prontuário fura essa hierarquia. Quem lê é o clínico da unidade onde o paciente foi atendido, e só o autor corrige o próprio registro, sempre por adendo. Secretário não vê prontuário. Admin e super admin enxergam apenas números agregados, sem nada que identifique o paciente. Isso vem do sigilo profissional e da LGPD, e vale mesmo para o dono da clínica.

## Como funciona por dentro

| Camada      | Escolha                                                                                                                                                                                             |
| ----------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Front-end   | Angular com Ionic. O mesmo código vira site e app Android/iOS pelo Capacitor. Toda tela começa em 360 px e cresce até o desktop.                                                                    |
| Back-end    | .NET 10, monolito modular. Agenda, pagamentos, prontuário, odontologia e os demais módulos têm fronteira própria e conversam por contrato ou evento.                                                |
| Banco       | PostgreSQL, com Row Level Security separando as organizações. Redis para cache.                                                                                                                     |
| Integrações | Asaas para pagamentos, Google e Microsoft para calendários, e-mail, WhatsApp e push para avisos. Cada integração fica atrás de um adaptador, e trocar de fornecedor não toca nas regras de negócio. |
| Hospedagem  | Azure Container Apps e Azure Database for PostgreSQL, com dados no Brasil.                                                                                                                          |

Na agenda, quem manda é o calendário externo. Se o dentista marcou um compromisso pessoal no Google Agenda às 15h, esse horário some do agendamento. Quando alguém marca pelo sistema, o evento também é criado lá, mas só com as iniciais do paciente e um código. O nome do procedimento fica no sistema.

## Onde ler mais

| Arquivo                                                                            | Conteúdo                                                                                              |
| ---------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------- |
| [`docs/requisitos/requisitos-mvp.md`](docs/requisitos/requisitos-mvp.md)           | Requisitos funcionais e não funcionais em Deve, Pode e Poderia, com regras de negócio e casos de uso. |
| [`docs/decisoes/registro-decisoes-mvp.md`](docs/decisoes/registro-decisoes-mvp.md) | Decisões de produto e arquitetura. As marcadas como `proposta` ainda esperam validação.               |
| [`AGENTS.md`](AGENTS.md)                                                           | Regras para quem programa aqui, gente ou agente de IA.                                                |
| [`docs/openspec/`](docs/openspec/)                                                 | Specs vivas e mudanças em andamento.                                                                  |
| [`.agents/skills/`](.agents/skills/)                                               | Skills usadas pelos agentes.                                                                          |

As specs são escritas em estilo telegráfico, com a skill `caveman`. O texto fica curto e nenhum fato se perde no caminho.

## Como se trabalha aqui

Toda mudança começa por uma spec no OpenSpec que cita os requisitos que cobre. Antes de escrever código, a proposta passa por uma rodada de perguntas com o dono do produto (o `grill-me`). Antes de fechar, a entrega passa por outra, agora com testes rodando e capturas de tela de verdade.

Cada mudança vira uma branch e uma PR curta para `main`. Os commits seguem o Conventional Commits, e o merge só acontece com a CI verde: lint, testes, build e validação das specs.

No código, a regra é TDD, SOLID e clean code. Nas telas, valem duas skills do próprio projeto, `mobile-first-ui` e `ux-design-implementation`. A segunda reúne as heurísticas de Nielsen, os vieses cognitivos que importam aqui e o jeito de escrever os textos da interface.

## Preparar a máquina

Você precisa de Node 26 (versão no `.nvmrc`), .NET 10 SDK (`back-end/global.json`) e Docker com Compose.

```bash
npm ci                                       # raiz: OpenSpec, Prettier e hooks do git
(cd front-end && npm ci)
(cd back-end && dotnet restore Clinical.slnx)
docker compose up -d --wait                  # front em :4200, API em :5080
```

As dependências ficam instaladas na sua máquina também, não só dentro dos containers. Assim a IDE encontra todos os pacotes. O código entra nos containers por bind mount, e salvar um arquivo recompila sozinho. O Mailpit (e-mail, :8025) já sobe junto. Para subir também o Azurite (arquivos, :10000), use `docker compose --profile full up -d --wait`.

Outros comandos úteis:

```bash
npm run spec -- list     # mudanças abertas
npm run spec:validate    # valida specs e mudanças
npm run format           # Prettier no repositório
```

Os comandos de teste e lint de cada lado estão no [`AGENTS.md`](AGENTS.md).

O `git push` tem um hook. Antes de enviar, ele roda o Prettier nos arquivos dos seus commits. Se corrigir alguma coisa, cria um commit `style: aplica prettier` e interrompe o push. Rode `git push` de novo e vai tudo junto; o git não aceita commit novo num push que já começou.

## Licença

Projeto privado. O AutoMapper roda com a licença Community, que é gratuita para desenvolvimento. Antes de ir para produção, é preciso comprar a licença comercial.
