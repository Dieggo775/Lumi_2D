# Guia do projeto Lumi

## Já está pronto neste projeto

O projeto foi montado automaticamente pelo script `Assets/Editor/LumiBuilder.cs`. Abra a pasta `Lumi_2d` no Unity Hub (**Add > Add project from disk**), com a Unity **6000.6.8f1**.

| Pasta | O que tem |
|---|---|
| `Assets/Scenes` | MainMenu, Level1 (Floresta), Level2 (Cavernas), Level3 (Torre), GameOver, Victory |
| `Assets/Scripts` | Código do jogo (detalhes abaixo) |
| `Assets/Generated` | Sprites, sons, músicas, animações, tiles e prefabs **provisórios**, gerados por código |
| `Build/Lumi.exe` | Jogo exportado para Windows. Compacte a pasta `Build` em .zip para entregar. |
| `Screenshots` | Print de cada fase inteira, para o README |

**Para jogar no editor:** abra `Assets/Scenes/MainMenu` e aperte Play.

**Para gerar o executável de novo:** File > Build Profiles > Windows > Build, e escolha a pasta `Build`.

### O que falta você fazer
1. **Trocar a arte provisória.** Os sprites são simples, desenhados por código. Para o portfólio, troque pelos do [Kenney.nl](https://kenney.nl/assets) ou do itch.io (e dê créditos no README).
   - Basta substituir os PNGs em `Assets/Generated/Sprites`, mantendo os mesmos nomes. Se os sprites novos tiverem outro tamanho, ajuste o **Pixels Per Unit**.
2. **Trocar as músicas.** As músicas geradas servem para testar. Uma trilha de verdade (OpenGameArt, Incompetech) melhora muito o vídeo.
3. **Ajustar as fases à mão** no editor da Unity, se quiser. Veja o aviso abaixo.

> ⚠️ O menu **Lumi > Reconstruir tudo** apaga e recria as cenas e a pasta `Assets/Generated`. Use só antes de editar as fases à mão. Para redesenhar as fases pelo texto, edite os mapas no topo do `LumiBuilder.cs` e rode o menu.

---

# Referência dos scripts

Scripts C# para um jogo de plataforma 2D. Funcionam na Unity 2022 LTS e na Unity 6.

---

## 1. Configurações do projeto (faça primeiro)

1. **Entrada (Input):** os scripts usam o Input Manager clássico (`Input.GetAxis`).
   Na Unity 6, vá em **Edit > Project Settings > Player > Other Settings > Active Input Handling** e escolha **Both** (ou **Input Manager (Old)**). A Unity reinicia.
2. **TextMeshPro:** na primeira vez que criar um texto TMP, aceite **Import TMP Essentials**.
3. **Layers:** em **Edit > Project Settings > Tags and Layers**, crie a layer **Ground**.
   Use essa layer no chão, nas paredes e nas plataformas.
4. **Cenas:** crie `MainMenu`, `Level1`, `Level2`, `Level3`, `GameOver` e `Victory`.
   Adicione todas em **File > Build Profiles (ou Build Settings) > Scene List**, com `MainMenu` em primeiro.

---

## 2. O que cada script faz

| Pasta | Script | Função |
|---|---|---|
| Core | `GameManager` | Vidas, pontos, moedas, checkpoint e troca de fases. Sobrevive entre as cenas. |
| Core | `AudioManager` | Música de fundo e efeitos sonoros. |
| Core | `LevelMusic` | Escolhe a música de cada cena. |
| Core | `Rigidbody2DExtensions` | Deixa o código funcionar na Unity 2022 e na Unity 6. Não precisa usar. |
| Player | `PlayerController` | Andar, correr, pular, escalar, dano, invencibilidade e renascer. |
| Player | `Ladder` | Marca uma área como escada ou parede escalável. |
| Gameplay | `Collectible` | Moeda, gema ou coração, com som e efeito. |
| Gameplay | `Hazard` | Espinhos, lava e serras: dão dano ao encostar. |
| Gameplay | `KillZone` | Buraco no fundo da fase: perde uma vida e volta ao checkpoint. |
| Gameplay | `Checkpoint` | Salva o ponto de renascimento. |
| Gameplay | `LevelGoal` | Fim da fase: carrega a próxima. |
| Gameplay | `MovingPlatform` | Plataforma que vai e volta e carrega o jogador. |
| Enemies | `EnemyPatrol` | Inimigo de chão. Vira na parede ou na beirada e pode ser pisado. |
| Enemies | `EnemyFlyer` | Inimigo voador que vai e volta, em linha reta ou em onda. |
| Camera | `CameraFollow` | Câmera suave que olha à frente e respeita os limites da fase. |
| Camera | `CameraShake` | Tremida de câmera ao levar dano. |
| UI | `HUDController` | Mostra vidas, pontos, moedas e fase, com animação ao mudar. |
| UI | `PauseMenu` | Pausa com Esc ou P. |
| UI | `MenuActions` | Botões Jogar, Menu e Sair, e a pontuação final. |

---

## 3. Montando os objetos

### Managers (um prefab, em todas as cenas)
1. Crie um objeto vazio `_Managers` e adicione **GameManager** e **AudioManager**.
2. No GameManager, preencha **Level Scenes** com os nomes das fases em ordem: `Level1`, `Level2`, `Level3`.
3. Arraste o objeto para a pasta Project para virar prefab. Coloque o prefab em **todas** as cenas, inclusive no menu.
   As cópias repetidas se apagam sozinhas, então você pode dar Play em qualquer fase para testar.

### Jogador
- Componentes: **SpriteRenderer**, **Rigidbody2D**, **CapsuleCollider2D**, **Animator** e **PlayerController**.
- **Rigidbody2D:**
  - Gravity Scale `3`
  - Collision Detection `Continuous`
  - Interpolate `Interpolate`
- Crie um filho vazio `GroundCheck`, logo abaixo dos pés, e arraste-o para o campo **Ground Check**.
- **Ground Layer:** marque `Ground`.
- Dica: no Collider do jogador, use um **Physics Material 2D** com Friction `0`, para ele não grudar nas paredes.

### Parâmetros do Animator do jogador

| Parâmetro | Tipo | Uso sugerido |
|---|---|---|
| `Speed` | Float | Idle → Walk quando > 0.1. Walk → Run quando > 6. |
| `VerticalSpeed` | Float | Jump quando > 0. Fall quando < 0. |
| `IsGrounded` | Bool | Sai de Jump/Fall quando volta a true. |
| `IsClimbing` | Bool | Entra e sai do estado Climb. |
| `ClimbSpeed` | Float | No estado Climb, marque **Speed > Multiplier** com este parâmetro. Assim a animação para quando o jogador fica parado na escada. |
| `Hurt` | Trigger | Animação curta de dano. Pode sair de **Any State**. |

Nas transições de movimento, desmarque **Has Exit Time** e use **Transition Duration** `0`. Isso deixa a resposta imediata.

### Cenário
- Use **Tilemap** (2D Object > Tilemap > Rectangular) com **Tilemap Collider 2D** + **Composite Collider 2D**, layer `Ground`.
  Se usar Composite, o Rigidbody2D que aparece deve ficar como **Static**.
- **Escada:** um objeto com BoxCollider2D **Is Trigger** e o script **Ladder**.
- **Espinhos:** sprite com Collider2D e **Hazard**.
- **Buraco:** um BoxCollider2D bem largo, **Is Trigger**, embaixo da fase, com **KillZone**.

### Coletáveis
- Sprite com CircleCollider2D (**Is Trigger**) e **Collectible**.
- Escolha o tipo:
  - **Coin:** Value = quantas moedas vale.
  - **Gem:** Value = pontos.
  - **Heart:** +1 vida.
- Para o feedback visual, crie um Particle System pequeno, transforme em prefab e arraste para **Pickup Effect**.
  No Particle System, marque Stop Action `Destroy` para ele se apagar sozinho.

### Inimigos
- **EnemyPatrol:**
  - Rigidbody2D Dynamic e Collider2D.
  - Ground Layer = `Ground`.
  - Se o sprite original olha para a direita, inverta a linha do `flipX` no script.
- **EnemyFlyer:**
  - Rigidbody2D (o script deixa Kinematic) e Collider2D.
  - Crie dois filhos vazios, `PointA` e `PointB`, e arraste para os campos.

### Câmera
- Na Main Camera, adicione **CameraFollow** e **CameraShake**.
- Ligue **Use Bounds** e ajuste os limites da fase. O retângulo verde aparece na Scene.

### HUD (Canvas)
1. Crie **UI > Canvas**. Em Canvas Scaler, use **Scale With Screen Size** com 1920×1080.
2. Crie textos TMP para vidas, pontos, moedas e fase, e arraste-os para o **HUDController**.
3. Opcional: imagens de coração em **Heart Icons**.
4. **Pausa:** crie um Panel com os botões **Continuar** e **Menu**, e deixe o Panel desativado.
   - Adicione **PauseMenu** no Canvas e arraste o Panel.
   - Botões: `PauseMenu.Resume` e `PauseMenu.QuitToMenu`.

### Menus (MainMenu, GameOver, Victory)
- Um Canvas com botões. Num objeto qualquer, adicione **MenuActions** e ligue os botões às funções:
  - **Jogar / Tentar de novo:** `StartGame`
  - **Menu:** `BackToMenu`
  - **Sair:** `QuitGame`
- No GameOver e no Victory, arraste um texto TMP para **Final Score Text**.

---

## 4. Sugestão de progressão das 3 fases

| Fase | Ensina | Desafios |
|---|---|---|
| **1. Floresta** | Andar, pular, coletar | Buracos pequenos, 2 a 3 EnemyPatrol lentos, poucos espinhos, 1 checkpoint |
| **2. Cavernas** | Escalar e correr | Escadas e paredes escaláveis, pulos longos que exigem correr, plataformas móveis, mais inimigos |
| **3. Torre** | Tudo junto | EnemyFlyer, plataformas móveis sobre espinhos, sequências sem checkpoint, coração escondido |

Cada fase deve usar algo aprendido na fase anterior. O enunciado pede exatamente isso.

---

## 5. Sons e assets gratuitos (lembre de dar créditos no README)

- **Sprites:** [Kenney.nl](https://kenney.nl/assets) (licença CC0), [itch.io – free game assets](https://itch.io/game-assets/free), [OpenGameArt](https://opengameart.org)
- **Efeitos sonoros:** [jsfxr](https://sfxr.me) (gera sons de pulo e moeda na hora), Kenney Audio packs
- **Música:** [OpenGameArt – Music](https://opengameart.org/art-search-advanced?field_art_type_tid%5B%5D=12), [Incompetech](https://incompetech.com) (exige crédito)

Sons que você precisa ligar nos campos:

| Script | Sons |
|---|---|
| PlayerController | Jump, Hurt, Fall |
| Collectible | Pickup |
| EnemyPatrol / EnemyFlyer | Defeat |
| Checkpoint | Activate |
| GameManager | Extra Life, Game Over, Level Complete |
| MenuActions | Click |

---

## 6. Controles (para o README e o vídeo)

| Tecla | Ação |
|---|---|
| A / D ou ← / → | Andar |
| Shift + direção | Correr |
| Espaço | Pular (segurar = pulo mais alto) |
| W / S ou ↑ / ↓ | Subir/descer escadas |
| Esc ou P | Pausar |

## 7. Detalhes técnicos para citar no relatório e no vídeo
- **Coyote time:** ainda dá para pular uma fração de segundo depois de sair da beirada.
- **Jump buffer:** apertar pulo um pouco antes de tocar o chão ainda conta.
- **Pulo variável:** soltar o botão corta a subida, o que dá mais controle.
- **Queda mais rápida que a subida:** o pulo fica mais "firme".
- **Aceleração e desaceleração** em vez de mudar a velocidade de uma vez.
- **Invencibilidade com piscar e empurrão** ao levar dano.
- **Singletons** (GameManager e AudioManager) que persistem entre as cenas.
- O HUD é atualizado por **eventos** (`OnStatsChanged`), sem checar a cada quadro.
- **Game loop da Unity:** `Update` lê a entrada, `FixedUpdate` aplica a física e `LateUpdate` move a câmera.
