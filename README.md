# Lumi

Jogo de plataforma 2D feito na **Unity 6** com **C#**, para a disciplina de Game Development.

### 🎮 [Jogar no navegador](https://lumi-2d-tau.vercel.app) · 📄 [Relatório teórico (PDF)](Relatorio/Relatorio_Lumi.pdf)

![Menu do jogo](Screenshots/Menu.png)

## História

O farol da floresta se apagou e as sombras tomaram conta. **Lumi** é a última centelha de luz e precisa atravessar a floresta, as cavernas e a torre para reacender o farol.

## Como jogar

### Controles

| Tecla | Ação |
|---|---|
| ← → ou A / D | Andar |
| Shift + direção | Correr |
| Espaço | Pular (segurar = pulo mais alto) |
| ↑ ↓ ou W / S | Subir e descer escadas |
| Esc ou P | Pausar |

### Objetivo
- Chegue ao **farol** no fim de cada fase.
- **Pule em cima das sombras** para derrotá-las. Encostar de lado tira uma vida.
- Colete **fagulhas** (50 dão uma vida extra), **cristais** (500 pontos) e **corações** (+1 vida).
- **Bandeiras** são checkpoints: se você cair ou levar dano, volta para a última bandeira tocada.
- Se as vidas acabarem, é fim de jogo.

## Fases

As fases ficam mais difíceis aos poucos. Cada uma ensina uma habilidade nova e cobra as anteriores.

| Fase | Ensina | Desafios |
|---|---|---|
| **1. Floresta Adormecida** | Andar, pular, coletar, pisar em inimigos | Buracos curtos, espinhos, sombras lentas, plataformas baixas |
| **2. Cavernas de Cristal** | Escalar e correr | Parede alta com escada, buraco que só se vence correndo, plataforma móvel sobre um fosso |
| **3. Torre do Farol** | Tudo junto | Fosso de espinhos com plataforma móvel, morcegos voando, escalada da torre, passarela alta com inimigo |

![Jogando a Fase 1](Screenshots/Gameplay_Fase1_pulo.jpg)

![Fase 1](Screenshots/Level1.png)
![Fase 2](Screenshots/Level2.png)
![Fase 3](Screenshots/Level3.png)

### Final do jogo
Ao reacender o último farol, Lumi comemora pulando, a luz se espalha a partir do farol e o céu amanhece.

![Luz saindo do farol](Screenshots/Final_luz_do_farol.png)
![Céu amanhecendo](Screenshots/Final_amanhecer.png)
![Tela de vitória](Screenshots/Tela_vitoria.png)

## Mecânicas implementadas

- **Movimento com aceleração e desaceleração**, para andar e correr de forma suave.
- **Pulo refinado:**
  - *coyote time*: ainda dá para pular logo depois de sair da beirada;
  - *jump buffer*: apertar o pulo um pouco antes de tocar o chão ainda conta;
  - pulo variável: soltar o botão corta a subida;
  - queda mais rápida que a subida.
- **Escalada** em escadas, com animação que para quando o jogador para.
- **Dano** com empurrão, invencibilidade temporária (o personagem pisca) e tremida de câmera.
- **Inimigos:**
  - *Sombra*: patrulha o chão e vira ao encontrar parede ou beirada;
  - *Morcego*: voa em onda entre dois pontos.
- **Plataformas móveis** que carregam o jogador.
- **Checkpoints**, zona de queda e vidas extras.
- **HUD** com corações, pontuação, fagulhas e número da fase. Os números "pulam" quando mudam.
- **Feedback** visual (partículas, poeira ao pular e pousar) e sonoro (pulo, coleta, dano, derrota de inimigo, checkpoint, vida extra, fim de fase).
- **Trilha sonora** diferente para o menu e para cada fase.
- **Menu principal, pausa, fim de jogo e vitória.**

## Estrutura do código

```
Assets/
├── Scripts/
│   ├── Core/       GameManager (vidas, pontos, fases), AudioManager, LevelMusic
│   ├── Player/     PlayerController (movimento, pulo, escalada, dano), Ladder
│   ├── Enemies/    EnemyPatrol, EnemyFlyer
│   ├── Gameplay/   Collectible, Hazard, KillZone, Checkpoint, LevelGoal, MovingPlatform
│   ├── Camera/     CameraFollow, CameraShake
│   └── UI/         HUDController, PauseMenu, MenuActions
├── Editor/
│   └── LumiBuilder.cs   Gera sprites, sons, animações e as cenas a partir de mapas em texto
├── Generated/      Sprites, áudios, animações, tiles e prefabs gerados
└── Scenes/         MainMenu, Level1, Level2, Level3, GameOver, Victory
```

**Destaques técnicos**
- **Game loop:** `Update` lê os comandos, `FixedUpdate` aplica a física e `LateUpdate` move a câmera.
- **Singletons:** `GameManager` e `AudioManager` sobrevivem à troca de cenas.
- **HUD por eventos:** atualiza quando recebe o evento `OnStatsChanged`, sem checar a cada quadro.
- **Fases desenhadas em texto:** cada caractere vira um bloco ou objeto (`#` chão, `H` escada, `E` inimigo, `o` fagulha...). Isso facilita ajustar a dificuldade.

## Como executar

### Jogar no navegador
Acesse **https://lumi-2d-tau.vercel.app**, espere carregar e clique no jogo antes de usar o teclado. O botão no canto inferior direito coloca o jogo em tela cheia.

### Jogar (Windows)
1. Baixe o `.zip` do jogo na aba **Releases** do repositório (ou no arquivo entregue).
2. Extraia e rode **`Lumi.exe`**.

### Abrir o projeto
1. Instale a **Unity 6000.6.8f1** pelo Unity Hub.
2. No Unity Hub: **Add → Add project from disk** e escolha esta pasta.
3. Abra `Assets/Scenes/MainMenu` e aperte **Play**.

Para gerar o executável: **File → Build Profiles → Windows → Build**.

## Créditos

- **Programação, design de fases e arte:** Diego do Monte Araujo (Dieggo775)
- **Sprites, efeitos sonoros e músicas:** gerados por código no próprio projeto (`LumiBuilder.cs`)
- **Fonte:** Liberation Sans (licença SIL Open Font License), incluída no TextMesh Pro
- **Engine:** Unity 6
