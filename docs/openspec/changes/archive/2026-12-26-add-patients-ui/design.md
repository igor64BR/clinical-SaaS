## Context

Contrato pronto no cliente gerado (`getApiPatients`, `getApiPatientsById`, `postApiPatients`, `putApiPatientsById`, `putApiPatientsByIdDocument`, guardians post/delete/verify). `PatientSummary` da busca traz so id, nome, nome social, nascimento (sem CPF/celular). `PatientResponse` traz `isMinor` e `guardians`. Permissoes chegam em `/me/context`; diretiva `hasPermission` ja existe.

## Decisions

- Servico `PatientsService` (signals) embrulha o cliente gerado; paginas nao chamam cliente direto.
- Rotas: `/patients`, `/patients/new`, `/patients/:id`, `/patients/:id/edit`. Guard por `patients.read` / `patients.write`.
- Menor calculado no front so para mostrar o bloco de responsavel cedo; verdade e o 400 do back.
- 1280 px: lista a esquerda, ficha a direita (D-64). 360 px: lista, toque abre ficha em tela cheia.
- Busca dispara com 300 ms de pausa e 3+ caracteres (ou 11 digitos de CPF/celular). Termo fica na URL (`?q=`) para voltar sem perder.
- CPF e celular aparecem mascarados por inteiro na ficha (dado ja e da equipe); nada de CPF em toast nem em titulo de pagina.

## Perguntas de Gate 1 (?)

1. Lista: linha mostra nome (social em destaque se houver), idade e nascimento. Proposta: sim; CPF/celular nao aparecem na lista (contrato nao traz e reduz exposicao).
2. Responsavel nao cadastrado: proposta = botao "Cadastrar responsavel" abre o mesmo formulario em sobreposicao e volta com ele escolhido.
3. Troca de CPF: proposta = botao "Corrigir CPF" na ficha, so para secretario/admin, pede CPF novo uma vez + confirmacao.
4. Responsavel pendente: proposta = selo amarelo "Documento pendente" so na ficha; secretario confere com um toque + confirmacao.
5. Ligar/WhatsApp: Gate 2 trocou botoes grandes por icones inline ao lado do celular: telefone (`tel:`), WhatsApp (wa.me sem mensagem pronta), lapis (editar, so `patients.write`). Alvo 44 px, aria-label pt-BR. Unico botao da ficha: Corrigir CPF.
6. Tela inicial por papel (Gate 2): secretario -> Pacientes; clinico -> Agenda; admin -> Painel; precedencia clinico > admin > secretario; destino nao construido cai em Inicio.
7. Lista vazia ao abrir: proposta = mostrar ultimos cadastrados (busca vazia) em vez de tela em branco.

## Decisoes de implementacao

- Rotas sob o shell: `/app/pacientes`, `/app/pacientes/novo`, `/app/pacientes/:id`, `/app/pacientes/:id/editar` (destino `pacientes` ja existia no menu; agora `built`, visivel com `patients.read`). `novo` e `editar` exigem `patients.write`.
- Gate 2 (ajuste 1): `GET /api/patients` com `q` opcional (change modify-patients-search-paging, PR #28). Sem termo = mais recentes. Lista de sessao removida.
- Paginacao por cursor: `{ items, nextCursor }`, 10 por pagina (`pageSize=10`). Rolagem infinita com prefetch: sentinela IntersectionObserver no 5o item da ultima pagina (nao no fim); flag em voo evita pedido duplicado + botao "Carregar mais" (teclado/leitor de tela). Sem total, sem numero de pagina.
- Busca dispara com 3+ caracteres; menos que isso mostra os mais recentes.
- Troca de CPF: modal pede CPF novo uma vez, depois `ConfirmDialogService` confirma. Erro 409 nao repete o numero.
- Gate 2 (ajuste 2): item da lista = card flutuante (variante A): avatar com iniciais, nome, selo Menor na mesma linha do nome (quebra junto, sem recuo), meta idade + nascimento, seta. Substitui `app-data-table` so nesta lista.
