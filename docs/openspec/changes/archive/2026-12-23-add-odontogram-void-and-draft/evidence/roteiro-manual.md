# Roteiro manual do Gate 2 (Playwright contra o compose local, 360 e 1280)

Executado em 23/12/2026 nos dois viewports, com o seed de dev.

| Passo                                                                  | Resultado                                                                                                               |
| ---------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------- |
| Anular lançamento com motivo (confirm destrutivo, motivo < 5 bloqueia) | OK: lançamento riscado com badge "Anulado", motivo e autor/data no histórico                                            |
| Criar pendência, recarregar                                            | OK: banner "Você tem 1 marcação não salva", Restaurar devolve "1 alteração pendente"                                    |
| Trocar de paciente com rascunho aberto                                 | OK: o outro paciente não mostra banner nem pendência                                                                    |
| Descartar                                                              | OK: banner some após reload; GET do rascunho = 404                                                                      |
| Outro tenant (admin2, org 2)                                           | GET rascunho = 403, GET odontograma = 403                                                                               |
| Logout                                                                 | Volta a /entrar; URL direta do odontograma redireciona para /entrar?returnUrl=...                                       |
| Storage do navegador (com pendência e após logout)                     | localStorage, sessionStorage, IndexedDB, Cache Storage e cookies acessíveis por JS vazios: nenhum dado clínico em claro |

Mobile via Capacitor: não se aplica nesta change (sem plugin nativo; o storage segue o mesmo código web).
Prints: `anular-dialog-*` e `anulado-historico-*` em 360/1280, claro e escuro.
