# Rodada de testes e melhorias (26/12/2026)

**Pedido do usuário:** agentes de baixo custo jogam o jogo e apontam falhas, coisas inacabadas, HUD, jogabilidade, animações, inimigos e ideias; um agente Opus 5.6 entende e divide; agentes Sonnet 5.6 implementam.

**Como foi feito:** testadores Haiku jogaram uma build de teste com controle remoto e save isolado (`PlaytestRemote.cs`, só com `-dwPlaytest`; não entra no jogo normal). O Opus conferiu os relatos no código e no jogo e juntou 51 itens em quatro pacotes com arquivos separados.

## O que mudou

### Mina e treino
- As mensagens somem sozinhas e não tapam mais o chão nem os inimigos. "ATAQUE!", CARGA e BLINDADO têm placa própria, e a vida da broca tem fundo escuro.
- Uma única linha é a **MELHOR COMPRA** (primeiro o que nunca foi comprado, depois o mais barato). Se estiver fora da tela, uma faixa no rodapé da lista rola até ela.
- **Treino** pode começar durante a luta, com dois toques. O topo mostra TREINO, e CAMPANHA volta à fase atual. Trocar de modo não dá nem tira ouro, XP, cristais ou progresso.
- O cenário desliza conforme as ondas e muda de cor por capítulo. A passagem de fase usa um véu curto.
- Voltar de um menu não reinicia a entrada dos inimigos. Um ponto dourado avisa broca mais forte (Oficina) e baú com chave (Loja).

### Combate
- Cada capítulo tem elenco próprio (`EnemyVisualCatalog.cs`). Oito criaturas que já tinham desenho e nunca apareciam entraram no jogo. É só visual: os tipos e números da simulação não mudaram.
- Os inimigos preparam, investem e voltam. Golpe tem flash e explosão. Os números distinguem comum, crítico, especial e dano recebido. As moedas voam até a carteira.
- O guardião tem entrada, tamanho e tom por capítulo e morre com explosões por 1,2 s.
- **Erros corrigidos:** a broca parecia atirar ao levar dano (quadro com projétil desenhado) e todo impacto mostrava um cristal verde.

### Brocas e Oficina
- Toda broca mostra FORÇA e a comparação com a que vai jogar. A página abre na mais forte e marca EM USO, PRÓXIMA e MAIS FORTE.
- A broca agendada é gravada assim que a luta termina.
- Mensagens da Oficina valem para a aba aberta. Comprar mostra a diferença de força.

### Vitória, derrota e loja
- Chefe vencido: morte, faixa, cartão **NOVA BROCA** (EQUIPAR AGORA ou DEPOIS), álbum e próxima fase. Antes o álbum abria no mesmo instante e escondia tudo. Sem toque, segue sozinho; nunca equipa sem o jogador.
- A fase 100 tem tela de fim, uma única vez por perfil.
- Derrota: um toque suspende a contagem de 10 s. Se há broca mais forte, o texto diz qual e destaca TROCAR BROCA.
- Baú com suspense, cor por raridade e resultado centralizado. Sem baú ou chave, o botão explica o que falta.
- CRISTAIS e PACOTES dizem EM BREVE, sem botão falso. Equipamentos mostra valores reais.

Preços, dano, vida, recompensas, chances, JSON de `content/` e formato do save não mudaram. Preferência nova: `dw.finaleSeen.<perfil>`.

## Verificação
- 114 checks de domínio; compilação com stubs e com as DLLs reais do 6000.6.6f1, sem erros.
- **Jogado na build de teste (Windows), por comandos:** fases 1, 7 a 11, 28, 38 a 40, 45, 95, 96 e 100. Passaram: sequência do chefe com e sem troca de tela no meio, EQUIPAR AGORA, broca agendada, treino e campanha alternados sem alterar saldo, baú fechado no meio, derrota com contagem suspensa, tela de fim e 60 s em velocidade 8 sem erros. Passagem entre fases comuns: cerca de 1,8 s.
- Telas em 540x960; parte delas também em 480x1040 e 768x1024.
- Achado e corrigido nos testes: o goblin aparecia como bloco branco.
- **Não verificado:** Android, toque real, desempenho em aparelho, baú Lendário, fases que não estão na lista e o .exe final em jogo (a build de teste usa o mesmo código, mais o controle remoto). Faltam a avaliação de diversão e a aprovação visual do usuário.

## Decisões pendentes do usuário
1. Sons e música: o jogo está mudo.
2. Desenho próprio para cada broca (hoje são cores da mesma arte). Sugestão: começar pelas fases 10, 50 e 100.
3. Mais cenários: há 3 para 10 capítulos.
4. O que vem depois da fase 100.
5. Treino repetindo sozinho.
6. Ritmo de dificuldade: testar trocando de broca antes de mexer em números.
7. Equipamentos: construir a troca de peças ou retirar a aba.
8. Abas CRISTAIS e PACOTES: manter ou esconder.
9. Botão "CONTINUAR, anúncio em breve" na derrota: manter ou esconder.
10. Arte exclusiva de guardiões e habilidades próprias para as criaturas novas.
11. Desenhos menores: descobertas do álbum, caixa diferente do baú, ícones dos poderes, retratos.
12. Página escondida Tesouro, que repete a Loja: apagar.
