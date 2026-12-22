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
4. Responsavel pendente: proposta = selo amarelo "Documento pendente" na ficha e na lista; secretario confere com um toque + confirmacao.
5. Ligar/WhatsApp: proposta = dois botoes na ficha (abre discador e wa.me sem mensagem pronta).
6. Lista vazia ao abrir: proposta = mostrar ultimos cadastrados (busca vazia) em vez de tela em branco.
