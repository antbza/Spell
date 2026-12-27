# Spec 001: Protótipo de uma sala

Status: implementado (protótipo v1), aguardando teste em celular · Criada em 2026-12-27
Plano de design completo do jogo: https://claude.ai/artifact/1vZqmoVPSjphcEz71Zks9M

## Resumo
Uma sala jogável que prova a mecânica central: desenhar símbolos completos para lançar feitiços, com nota em
porcentagem e tempo limite, usados num puzzle e em dois combates.

## Histórias de usuário

### H1. Aprender os feitiços (prioridade P1)
Como jogador, quero treinar cada feitiço cobrindo um pontilhado, sem tempo, para aprender os símbolos.
- Dado o treino da Faísca, quando desenho sobre o pontilhado e lanço com 70% ou mais, então aprendo e passo ao próximo.
- Dado um desenho com menos de 70%, então vejo a porcentagem e as partes que faltaram marcadas em vermelho.

### H2. Lançar com tempo (P1)
Como jogador, quero que o relógio comece no primeiro toque e que o feitiço seja reconhecido enquanto desenho.
- Quando o desenho é reconhecido (35% ou mais), o limite passa a ser o do feitiço identificado.
- Quando o tempo acaba, o desenho é avaliado como está.

### H3. Resolver o puzzle das lanternas (P1)
Como jogador, quero baixar a água com Redemoinho e acender as três lanternas na ordem do mural com Faísca.
- Lanterna com água alta: "molhada", sem efeito. Ordem errada: todas apagam. Ordem certa: a porta abre.

### H4. Vencer dois combates (P1)
Como jogador, quero enfrentar o Cascudo (vira com Redemoinho, apanha com Faísca) e o Cuspe-sal (Casco devolve o
cristal), gerenciando fôlego e corações.

### H5. Medir se o jogo está justo (P2)
Como quem testa, quero um modo "Testar os desenhos" (5 de cada feitiço) e um resumo com acerto médio e tempo médio.

## Requisitos
- R1. Feitiços: Faísca (ataca, acende), Casco (escudo), Redemoinho (vira, baixa a água). Cada um é um desenho com várias linhas.
- R2. Nota de 0 a 100: alinha posição e tamanho, mede cobertura do modelo e precisão do traço, considera a direção das linhas e penaliza traço longo demais. Vale a menor medida.
- R3. Acerto mínimo 70%; forte a partir de 90% (efeito 1,5x ou dano 2). **A calibrar.**
- R4. Tempo: Faísca e Casco 4 s, Redemoinho 5 s; no puzzle, o dobro; opção "Tempo: mais longo" (1,5x). **A calibrar.**
- R5. Combate: 5 corações, fôlego 100 (recupera 10/s), custo 15 (Redemoinho 25), escudo 6 s, concha virada 9 s, aviso de ataque 11 s (Cascudo) e 9 s (Cuspe-sal). Enquanto o jogador desenha, o combate corre a 25% da velocidade.
- R6. Cada desenho é registrado no aparelho (data, etapa, pedido, identificado, acerto, segundos, tempo acabou).
- R7. Tela em retrato; a área de desenho ocupa a metade de baixo; botões Limpar e Lançar.

## Critérios de sucesso
- C1. Desenhos fiéis dos três símbolos dão 90% ou mais (teste automático).
- C2. Um feitiço desenhado não passa de 70% quando comparado a outro símbolo (teste automático).
- C3. Em teste real no celular, pelo menos 80% dos desenhos feitos com calma valem, com tempo médio abaixo do limite.
- C4. Uma pessoa nova termina a sala em menos de 10 minutos.

## Fora do escopo
Os 6 feitiços, as 9 fases em 3 regiões e o labirinto do torneio previstos no plano do jogo; arte final; sons gravados.
