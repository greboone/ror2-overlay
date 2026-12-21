# Risk of Rain 2 Companion Overlay (Tempo Real: BepInEx + Scanner Vanilla)

Companion leve e nativo para Windows (`.exe` WPF sem dependências externas) feito para rodar por cima do *Risk of Rain 2*, cobrindo **todas as expansões**:
- **Jogo Base** (11 sobreviventes + Heretic)
- **Survivors of the Void** (Railgunner, Void Fiend + itens Void)
- **Seekers of the Storm** (Seeker, False Son, CHEF + itens SotS)
- **Alloyed Collective** (Operator, Drifter + novos itens e drones)
- **Hallowed Concepts** (Acolyte, Enforcer + Hallowed Items e 14 Hexes)

## Detecção em Tempo Real (Modo Híbrido Automático)

Por padrão, o `RoR2Companion.exe` roda em modo **Automático**:

1. **Se você estiver usando o Mini-Mod BepInEx (100% preciso e instantâneo):**
   - O app detecta automaticamente (`● BEPINEX LIVE`) e sincroniza a cada 0.75s o sobrevivente, nível, estágio, tempo, drones e **todos os itens/stacks exatos** (inclusive Scraps, Void, Hallowed e Hexes) via ponte local dupla (arquivo atômico + `127.0.0.1:28942`).
   - Para instalar o mini-mod (100% somente leitura) em 1 comando (detecta Steam, r2modman e Gale automaticamente):
     ```powershell
     powershell -ExecutionPolicy Bypass -File .\bepinex-bridge\build-and-install-mod.ps1
     ```
2. **Se você jogar 100% sem mods (Vanilla):**
   - O app ativa automaticamente o **Scanner Visual Vanilla (`● OCR VANILLA LIVE`)** usando o OCR nativo do Windows 10/11 (sem instalar nada extra):
     - **Coleta de itens:** lê o banner na parte inferior-central da tela quando você pega um item (em Inglês ou Português!) e adiciona `+1` automaticamente (com proteção anti-duplicação).
     - **Estágio e Tempo:** lê automaticamente o canto superior direito (`STAGE X` / `MM:SS`).
     - **Nível:** lê automaticamente o canto inferior esquerdo (`LV. X`).
     - **Sobrevivente:** detecta automaticamente na tela de seleção de personagem ou ao apertar **`Alt + S`** segurando `Tab`.
   - Você também pode ajustar/corrigir qualquer item instantaneamente pelo teclado (`Alt + R` → digite 2-3 letras + `Enter`).

## 3 Modos de Exibição (selecionáveis a qualquer momento)

- **Modo 1 — Mini-HUD Sempre Visível (Click-Through):** HUD compacto num canto da tela com seus stats (`CRIT`, `BLEED/CLPS`, `ATK`, `MOV`, `DR`), status ao vivo e alertas críticos da run. Os cliques do mouse passam direto para o jogo.
- **Modo 2 — Sob Demanda (Oculto):** Nada fica na tela durante a gameplay; aperte **`Alt + R`** para abrir por cima do jogo e **`Alt + R`** / **`Esc`** para fechar.
- **Modo 3 — Janela para 2º Monitor:** Janela normal interativa posicionada no monitor escolhido nas configurações.

## Atalhos Globais (funcionam com o jogo em foco)

| Atalho | Ação |
| --- | --- |
| `Alt + R` | Abrir / ocultar o Painel Completo (e focar a busca rápida de itens) |
| `Alt + S` | Disparar **Scan de Tela imediato** no modo Vanilla OCR |
| `Alt + M` | Alternar entre os 3 modos (`Mini-HUD` → `Sob Demanda` → `2º Monitor`) |
| `Alt + L` | Destravar / travar o Mini-HUD para arrastar livremente na tela |
| `Enter` / `Shift+Enter` | Na barra de busca: adicionar (`+1`) ou remover (`-1`) o primeiro item |
| `Clique Esq` / `Clique Dir` | Em qualquer chip de item: `+1` ou `-1` |

## Nota sobre Fullscreen (Tela Cheia)

No Windows 10/11, o *Risk of Rain 2* normalmente usa *Flip Model / Fullscreen Optimizations*, permitindo que o overlay apareça por cima mesmo em Tela Cheia. Caso no seu monitor/driver o jogo entre em *Exclusive Fullscreen* e cubra o overlay, mude o modo de vídeo do jogo para **Janela sem Bordas (Borderless)** — visualmente idêntico à tela cheia e 100% compatível.

## Recompilar e Testar

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\RoR2Companion.exe --self-test
```
