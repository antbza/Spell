# Spec 005: Aventura no labirinto e combate no corredor

Estado: em implementação (primeiro jogável) · Depende de: 001 (núcleo e Avaliador), 004 (visual do Spell)

## Contexto

O Spell passa a ser uma aventura num labirinto sob o porto, vista em **2.5D isométrico**, com o celular em pé (9:16).
O jogador desenha na **tela inteira**, por cima da cena. Duas partes se alternam:

- **Salas com puzzles**: o feitiço age no objeto mais próximo de onde foi desenhado.
- **Combates no corredor**: monstros do **folclore brasileiro** avançam pelos corredores até a jogadora. Cada um mostra
  as magias que pede numa placa sempre visível. Desenhar a magia acerta todos os monstros que pedem aquela magia agora.

A mecânica do combate se inspira em jogos de desenhar símbolos para derrotar ameaças em ondas. Nome, personagens,
arte, sons, magias, fases e textos são do Spell. Nada de balões, bolhas, castelo ou elementos de outro jogo.

Pedidos da dona do projeto que esta spec atende:
o combate acontece no labirinto; os inimigos não caem como balões; os símbolos ficam sempre visíveis; símbolos simples
para inimigos comuns e complexos só para fortes e chefes; toda magia é um traço contínuo; monstros do folclore brasileiro;
pelo menos 25 tipos de inimigos; entrada cadenciada e dificuldade progressiva; pelo menos 15 magias em níveis de
complexidade; magias conquistadas em puzzles e batalhas que as ensinam; visão 2.5D isométrica.

## Histórias de usuário

- H1. Como jogadora, desenho em qualquer lugar da tela, num traço só, e o feitiço sai quando levanto o dedo.
- H2. Como jogadora, vejo os monstros avançando pelo corredor do labirinto com a placa das magias que pedem, e derroto todos que pedem a magia que desenhei.
- H3. Como jogadora, enfrento primeiro um monstro novo sozinho, entendo o jeito dele e só depois ele vem misturado com outros.
- H4. Como jogadora, começo com magias de um traço reto e vou conquistando magias mais complexas, com curvas e vértices, ao resolver puzzles e vencer batalhas.
- H5. Como jogadora, ando de sala em sala e entendo o que fazer pelas pistas do cenário, sem texto de instrução.
- H6. Como jogadora, escolho o alvo do feitiço desenhando sobre ele.
- H7. Como pessoa que mantém o jogo, tenho testes que jogam as fases e acusam erro de regra, de tela ou de equilíbrio.

## Requisitos

### R1. Desenho na tela inteira, em traço contínuo

- Todo símbolo, de qualquer nível, é **um traço contínuo**. Levantar o dedo lança o feitiço.
- O traço começa em qualquer ponto fora dos botões do HUD. O rastro brilha em ciano (`Magia`).
- Abaixo de 70% o traço se desfaz em coral; acima, a magia reconhecida e a porcentagem aparecem com a cor da faixa (spec 004).
- O centro do desenho (a média dos pontos) é a posição do feitiço, usada nos puzzles para escolher o alvo.

### R2. Magias em quatro níveis (16 magias)

O nível é a força da magia e a complexidade do desenho. A complexidade é medida no próprio modelo:
quartos de volta do traço (soma das mudanças de direção) mais o comprimento, em lados do quadro do símbolo.
Um teste confere que cada nível fica numa faixa própria e que as faixas sobem.

| Nível | Magia | Desenho | Força no combate | Tempo máx. | Conquistada em |
|---|---|---|---|---|---|
| 1 | Corte | traço horizontal | ×1 | 1,5 s | início (treino) |
| 1 | Lança | traço vertical | ×1 | 1,5 s | início (treino) |
| 1 | Asa | V | ×1 | 1,5 s | início (treino) |
| 1 | Arco | meia-lua | ×1 | 1,5 s | início (treino) |
| 3 | Faísca | raio em quatro dobras | ×3, acende | 3,9 s | Sala 1: a lanterna-guia do mural mostra o traço |
| 2 | Raio | zigue-zague | ×2 | 2,7 s | combate 1: vencer a Cuca, que risca o zigue-zague com a colher |
| 3 | Raiz | tronco com raízes em leque | ×3, prende todos 1 s | 3,9 s | Sala 2: as raízes na borda do vão |
| 2 | Onda | S em pé | ×2 | 2,7 s | Sala 3: rastro de água no chão |
| 2 | Gancho | N | ×2 | 2,7 s | combate 2: vencer a Caipora |
| 2 | Laço | laço simples | ×2 | 2,7 s | Sala 4: a corda do poço |
| 3 | Clarão | clarão de quatro pontas | ×3, revela | 3,9 s | Sala 5: corredor escuro |
| 3 | Casco | domo duplo | ×3, protege uma lanterna | 3,9 s | combate 4: vencer o Mapinguari (chefe da região 2) |
| 3 | Eco | três arcos ligados | ×3, atordoa todos 1 s | 3,9 s | Sala 6: o sino rachado |
| 4 | Estrela | estrela de cinco pontas | ×4, tira a próxima magia de todos | 5,1 s | combate 5: vencer a Alamoa |
| 4 | Redemoinho | espiral | ×4, empurra todos para trás | 5,1 s | Sala 7: a roda d'água |
| 4 | Nó | três laços em volta do centro | ×4, desfaz a sequência de um chefe | 5,1 s | Sala 8: o nó na porta da Boiúna |

A força multiplica os pontos do acerto. O nível de cada magia segue a complexidade medida do desenho; a ordem de
conquista sobe aos poucos, com o nível 3 da Faísca logo na Sala 1 porque o mural a ensina traço a traço.
- Cada magia é **conquistada** num desafio que a ensina: num puzzle, o cenário mostra o traço (marcas na parede,
  rastro de luz, pegadas) e desenhá-lo no lugar certo resolve a sala e concede a magia; numa batalha, o monstro usa
  aquela forma e vencê-lo ensina a magia. Logo depois vem um treino curto da magia nova.
- Nenhum monstro pede uma magia que a jogadora ainda não conquistou (teste automático G9).
- Um **diário de magias** no menu mostra as conquistadas, com o desenho e o efeito.

### R3. Combate no corredor

- O combate acontece num corredor do labirinto. Os monstros entram pelo fundo (alto da tela) e **andam** até a
  jogadora, embaixo, protegida por 3 lanternas (3 vidas). Nada cai, flutua ou sobe.
- Cada monstro mostra numa placa, acima dele, a fila de magias que pede, **sempre visível** e virada para a câmera.
- Ao soltar o dedo, o Avaliador compara o desenho só com as magias pedidas agora. A melhor com ≥ 70% acerta
  **todos** os monstros cuja próxima magia é aquela; a magia sai da placa. Sem magias na placa, o monstro é derrotado.
- ≥ 90% (forte) dá 50% a mais de pontos. Um desenho que acerta vários monstros soma combo.
- Enquanto o dedo desenha, o mundo anda a 0,6 da velocidade. Não há fôlego no combate.
- Monstro que alcança a jogadora apaga uma lanterna e some. Sem lanternas, derrota.
- Pontos: 100 por magia acertada vezes o nível; combo multiplica (×1 + 0,25 por acerto extra no mesmo desenho, até ×3).

### R4. Cadência e dificuldade progressiva

- Os monstros **nunca vêm todos juntos**: cada onda tem um intervalo mínimo entre entradas
  (de 2,6 s no começo até 1,2 s no fim) e um máximo de monstros na tela (de 2 no começo até 6).
- Todo tipo novo é **apresentado sozinho**: entra com a tela vazia, com o nome e uma linha de lenda, e só depois vem
  misturado com os já conhecidos.
- Pausa de 2 s entre ondas, e uma onda mais leve depois de cada pico (respiro).
- O peso de cada onda (soma de nível das magias × velocidade) cresce ao longo da fase, com respiros.
- Novos tipos de monstro aparecem a cada uma ou duas salas, distribuídos pelas 3 regiões.

### R5. Bestiário do folclore brasileiro (27 tipos)

Arte própria do Spell, com respeito à origem de cada lenda (todas de domínio público). Comuns pedem magias de nível
1 e 2; fortes, de nível 1 a 3; chefes, de nível 2 a 4. Evitamos figuras ligadas a temas sensíveis.

| # | Monstro | Classe | Região | Lenda (uma linha) | Jeito no combate | Magias |
|---|---|---|---|---|---|---|
| 1 | Saci | comum | 1 | Menino de uma perna e gorro vermelho que vira redemoinho. | pula de um lado do corredor para o outro e some 1 s num redemoinho | Corte |
| 2 | Curupira | comum | 1 | Protetor da mata, de pés virados para trás. | anda de costas e finge recuar antes de avançar | Lança |
| 3 | Mula sem cabeça | comum | 1 | Mula que corre soltando fogo pelo pescoço. | corre reto e rápida | Asa |
| 4 | Pisadeira | comum | 1 | Velha que senta no peito de quem dorme. | perto da jogadora, deixa o traço mais tremido | Arco + Corte |
| 5 | Boto | comum | 2 | Boto que vira moço nas festas à beira do rio. | mergulha nas salas inundadas e reaparece mais perto | Arco |
| 6 | Pé de garrafa | comum | 2 | Ser da mata que deixa pegadas de fundo de garrafa. | aparece onde surgem pegadas no chão | Corte + Lança |
| 7 | Romãozinho | comum | 2 | Menino travesso que atira pedras. | para e atira uma pedra com símbolo próprio, que apaga uma lanterna se chegar | Asa |
| 8 | Mão de cabelo | comum | 2 | Mão que sai do escuro e puxa quem não dorme. | sai da parede perto da jogadora, lenta | Laço |
| 9 | Bicho-papão | comum | 2 | Vulto que some no escuro. | o corpo só aparece na luz; a placa fica sempre visível | Gancho |
| 10 | Papa-figo | comum | 3 | Velho do saco que ronda as cidades. | derrotado, o saco solta 2 monstrinhos de Corte | Raio |
| 11 | Bradador | comum | 3 | Alma que grita nas matas à noite. | o grito faz as placas tremerem 1 s | Onda + Corte |
| 12 | Cabeça de cuia | comum | 3 | Pescador cabeçudo do rio Parnaíba. | sai da água e dá uma investida curta | Arco + Gancho |
| 13 | Iara | forte | 1 | Mãe-d'água que encanta com o canto. | o canto espelha os símbolos dos vizinhos | 2 de nível 2 |
| 14 | Boitatá | forte | 1 | Cobra de fogo que protege os campos. | corpo comprido, uma magia por pedaço, em fila de 4 | 4 de nível 1 a 2 |
| 15 | Caipora | forte | 2 | Protetora dos bichos, montada num porco-do-mato. | chama 2 bichos menores | nível 2 + 3 |
| 16 | Lobisomem | forte | 2 | Homem que vira lobo na lua cheia. | fica mais rápido sob a luz das lanternas | nível 2 + 2 |
| 17 | Corpo-seco | forte | 2 | Morto que a terra rejeitou. | só cai com magia de nível 3 | nível 3 |
| 18 | Matinta Perera | forte | 2 | Velha do assobio que vira pássaro. | o assobio troca o símbolo dela uma vez | nível 2 |
| 19 | Capelobo | forte | 3 | Corpo de homem e focinho de anta. | devolve uma magia a um vizinho a cada 4 s | nível 2 + 3 |
| 20 | Labatut | forte | 3 | Gigante de um olho só do sertão. | lento, com 3 símbolos | nível 1 + 2 + 3 |
| 21 | Ipupiara | forte | 3 | Homem-peixe do litoral nas crônicas antigas. | avança em zigue-zague | nível 2 + 2 |
| 22 | Alamoa | forte | 3 | Moça de luz das ilhas. | clarão que ofusca a tela 0,8 s (as placas continuam visíveis) | nível 3 |
| 23 | Cobra Norato | forte | 3 | Rapaz encantado em cobra no Pará. | alterna a magia pedida a cada 3 s | nível 2 ou 3 |
| 24 | Mãe do ouro | forte | 3 | Bola de fogo que guarda tesouros. | voa por cima dos muros, fora dos corredores | nível 3 |
| 25 | Cuca | chefe | 1 | Bruxa-jacaré do caldeirão. | chama Sacis e pede uma sequência de 4 magias; se demorar, uma magia volta | sequência com a Faísca |
| 26 | Mapinguari | chefe | 2 | Gigante peludo com a boca na barriga. | o rugido embaralha a ordem da sequência | 5 de nível 3 a 4 |
| 27 | Boiúna | chefe | 3 | Cobra grande do mar e dos rios. | mergulha e emerge em pontos diferentes; a luta mais longa | 6 de nível 3 a 4 |
O primeiro jogável traz 6 tipos: Saci, Curupira, Mula sem cabeça e Pisadeira (comuns), Boitatá (forte) e Cuca (chefe).
Os outros ficam em dados (`Bestiario`) para as próximas entregas.

### R6. Aventura no labirinto e puzzles

- 9 salas em 3 regiões (3 por região), ligadas por corredores. A porta só abre com o puzzle resolvido.
- Um combate no corredor entre salas e um chefe no fim de cada região.
- Sem texto de instrução: as pistas ficam no cenário (marcas no mural, rachaduras, o desenho da magia gravado na parede).
- O feitiço age no objeto mais próximo do centro do desenho entre os que aquele feitiço afeta, até 2,6 unidades
  (a água é uma faixa: conta só a altura).

| Feitiço | Alvo | Efeito |
|---|---|---|
| Faísca | lanterna | acende |
| Redemoinho | água | baixa a água / gira a roda |
| Raiz | vão | cresce uma ponte |
| Clarão | corredor escuro | revela o caminho |
| Eco | sino | abre a porta ligada a ele |
| Casco | pedras caindo | protege durante a queda |

- A travessia do primeiro jogável: Sala 1 (lanternas, conquista a Faísca) → combate no corredor (8 ondas, termina na
  Cuca) → Sala 2 (vão, conquista a Raiz). No combate ela usa as quatro magias do treino (Corte, Lança, Asa, Arco) e a Faísca
  conquistada na Sala 1; vencer a Cuca ensina o Raio. As outras conquistas entram com as salas 3 a 9.
- A Sala 1 agora só tem as três lanternas, acesas na ordem do mural; a água sai dela e volta na Sala 7, com o Redemoinho.

### R7. Visão 2.5D isométrica

- Câmera isométrica com o celular em pé. Unity: câmera ortográfica inclinada sobre blocos simples gerados por código
  (ou, no primeiro jogável, a mesma projeção isométrica desenhada em 2D). Web: projeção isométrica no Canvas 2D com a mesma grade.
- Labirinto em grade isométrica (salas e corredores), com ordenação de profundidade (quem está mais à frente é desenhado
  por cima) e sombra simples no chão.
- Personagens 2.5D: a jogadora e os monstros como figuras com volume (2 a 3 tons, contorno, sombra) e animação básica
  (parado, andar, acertar, derrotar).
- O desenho continua na tela inteira, por cima da cena. Nos puzzles, o centro do desenho é levado da tela para a grade
  e escolhe o objeto ou o bloco mais próximo.
- As placas de magia ficam sempre viradas para a câmera e dentro da tela.
- Projeção (núcleo `Isometria`): bloco (i, j) vai para a tela em x = (i − j) · L/2, y = −(i + j) · L/4 + y0;
  a volta (tela → grade) é a inversa exata. Profundidade = i + j.

### R8. Regras no núcleo

As regras ficam em C# puro (`unity/Assets/Scripts/Core`), testáveis sem Unity e sem navegador: `Simbolos`
(16 magias, nível, complexidade), `Bestiario` (27 tipos), `Corredor` (cadência e combate), `Sala`,
`Travessia`, `Isometria` (tela ↔ grade). Unity e web só desenham e leem o dedo; a web chama o mesmo núcleo pelo WebAssembly.

### R9. Testes ponta a ponta (web)

Playwright com Chromium num celular emulado (Pixel 7, toque):
- desenha cada magia a partir do modelo e espera ≥ 90%; um rabisco falha;
- um robô joga Sala 1, o combate e a Sala 2 e vence; outro roteiro não desenha e perde;
- estabilidade: a tela não muda sozinha nem recarrega (já existe, spec 003);
- sem erros no console.

### R10. Testes no Unity

EditMode com as regras do núcleo e PlayMode simples (título → Sala 1). No CI rodam só com a licença do Unity
(`UNITY_EMAIL` e `UNITY_PASSWORD`); sem ela, o job é pulado com aviso e não trava a web.

### R11. Validação visual

Capturas de referência por tela (`toHaveScreenshot`, tolerância pequena), geradas no runner Ubuntu por um workflow
manual (`--update-snapshots`) e guardadas no repositório. O CI falha se uma tela mudar sem atualizar a referência.

## Validação de game design

Critérios conferidos por teste automático:

- G1. Cada onda dura entre 6 e 60 s para o robô de referência; a velocidade dos monstros fica entre 0,4 e 2,0 unidades/s.
- G2. Um robô que leva 0,8 s por magia de nível 1, 1,2 s no nível 2, 2 s no nível 3 e 3 s no nível 4 vence as 8 ondas.
- G3. Magias distintas: cada uma desenhada perfeita dá < 70% contra todas as outras.
- G4. Legibilidade: placa de magia com lado ≥ 56 px num celular de 732 px de altura; contraste do símbolo ≥ 4,5:1.
- G5. Placas sempre dentro da tela e fora do HUD.
- G6. Dificuldade crescente: o peso da última onda é pelo menos o dobro do da primeira, e nenhuma onda passa de 1,6 vez a mais pesada antes dela (os respiros podem ficar abaixo).
- G7. Sem desenhar, a jogadora perde antes da onda 3.
- G8. Cadência: nunca mais monstros na tela que o máximo da onda; intervalo mínimo entre entradas respeitado; todo tipo aparece primeiro sozinho.
- G9. Nenhum monstro pede magia ainda não conquistada naquele ponto da travessia.
- G10. Complexidade das magias: faixas por nível que não se sobrepõem e sobem de nível a nível.
- G11. Isometria: tela → grade → tela volta ao mesmo ponto; a ordem de desenho segue a profundidade.

## Critérios de sucesso

- C1. Sala 1, combate no corredor (8 ondas, 6 tipos, com a Cuca no fim) e Sala 2 jogáveis no Unity e na web, desenhando na tela inteira, em visão isométrica.
- C2. Testes do núcleo (regras, alvos, G1 a G11) passando.
- C3. E2E da web passando no CI antes do deploy; vitória e derrota cobertas.
- C4. Referências visuais no repositório e conferidas no CI.
- C5. 16 magias em traço contínuo, 27 tipos de monstro em dados, cadência e conquista de magias em dados.
- C6. Nada copiado de outro jogo: nomes, arte e estrutura próprios do Spell.
