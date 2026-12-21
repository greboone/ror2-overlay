# Risk of Rain 2 Companion Overlay

> **Nota de transparência:** Este projeto foi desenvolvido com auxílio de **Inteligência Artificial (IA)**.

Companion nativo e leve para Windows (`.exe` WPF) com interface inspirada no **Blitz.gg**, projetado para rodar por cima do **Risk of Rain 2** mostrando builds, tiers dinâmicos em tempo real, status reais do personagem e sugestões diretamente sobre os itens do jogo.

Cobre **todas as expansões** (**21 sobreviventes** e **200 itens, equipamentos, maldições e páginas**):
- **Jogo Base** (11 sobreviventes + Heretic)
- **Survivors of the Void** (Railgunner, Void Fiend + itens Void)
- **Seekers of the Storm** (Seeker, False Son, CHEF + itens SotS)
- **Alloyed Collective** (Operator, Drifter + itens, equipamentos e drones)
- **Hallowed Concepts** (Acolyte, Enforcer + Hallowed Items, 14 Maldições/Hexes e 7 Páginas do N'Tormat)

---

## Download (Releases)

Se você não quiser compilar o projeto, basta baixar a versão pronta na aba [**Releases**](https://github.com/greboone/ror2-overlay/releases):

1. Baixe `RoR2Companion-vX.X.X-win64.zip` na última release e extraia em uma pasta qualquer.
2. **Para jogar 100% sem mods (Vanilla OCR):** basta abrir o `RoR2Companion.exe`!
3. **Para detecção instantânea e precisa (recomendado — Mini-Mod BepInEx somente leitura):** feche o jogo e rode:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\bepinex-bridge\build-and-install-mod.ps1
   ```
   *(O script instala automaticamente o BepInEx na pasta do Risk of Rain 2 caso ainda não esteja instalado e compila/instala o `RoR2CompanionBridge.dll`.)*

---

## Principais Recursos

- **Interface estilo Blitz.gg:** recomendações por raridade, builds por estilo de jogo, ordem de progressão, habilidades com Proc Coefficient, inventário ao vivo (`SEUS ITENS NA RUN`) e grade de 21 sobreviventes clicáveis para consulta de builds.
- **Tier Shields diretamente nos itens da tela de escolha (*Artifact of Command*, *Void Potential*, *Shipping Request*):**
  - Exibe selos `S+`, `S`, `A`, `B`, `C`, `X` sobre cada ícone da grade central + destaque em **Ciano Neon (`★ #1`)** para a melhor escolha no momento.
  - Suporta **Itens Comuns/Incomuns/Lendários/Void/Boss/Lunar/Hallowed**, **Equipamentos ativos**, **14 Maldições (Hexes)** (quanto pior a maldição, menor o ranking) e **7 Páginas azuis do N'Tormat**.
  - Respeita breakpoints reais da sua run (ex.: 100% Crit, 1º stack de *Sale Star*, múltiplos de 5x de *Regenerating Scrap* pro Bazaar, combos *I.C.B.M. + AtG/Plasma Shrimp*, *Ignition Tank + Gasoline*, etc.).
  - Oculta automaticamente ao pausar o jogo (`Esc`).
- **Popup lateral ao vivo:** mostra o Top 6 explicado na seleção e analisa itens no chão, Multishops e 3D Printers sob sua mira.
- **Ícones oficiais exportados do próprio jogo:** ao abrir o Risk of Rain 2 com o mini-mod, os ícones de itens, equipamentos, sobreviventes e habilidades são exportados automaticamente para `%LocalAppData%\RoR2Companion\assets`.
- **Otimizado para zero impacto no FPS:** busca `O(1)` no HUD/InstanceTracker, cache de metadados, pool pré-alocado de badges e janela DWM ajustada somente ao retângulo da grade.

---

## Detecção em Tempo Real (Híbrida)

1. **BepInEx Live Bridge (`● BEPINEX LIVE`) — Recomendado:**
   - 100% somente leitura (não altera gameplay nem bloqueia conquistas).
   - Sincroniza em tempo real sobrevivente (lobby e partida), nível, estágio, tempo, drones, stats reais do `CharacterBody`, inventário completo, itens próximos e telas de seleção.
2. **Scanner Visual Vanilla (`● OCR VANILLA LIVE`) — 100% Sem Mods:**
   - Ativado automaticamente quando o BepInEx não está conectado, usando o OCR nativo do Windows 10/11 (sem instalar nada extra).

---

## 3 Modos de Exibição

- **Modo 1 — Mini-HUD Sempre Visível (Click-Through):** HUD compacto no canto da tela (`CRIT`, `BLEED`, `ATK`, `MOV`, `DR` e alertas críticos). Cliques passam direto para o jogo.
- **Modo 2 — Sob Demanda (Oculto):** Zero elementos sobre o jogo durante combate (máximo desempenho no Windows DWM); aperte `Alt + R` para abrir/fechar. Os badges das telas de seleção continuam aparecendo normalmente!
- **Modo 3 — Janela para 2º Monitor:** Janela fixa interativa posicionada no monitor escolhido.

## Atalhos Globais

| Atalho | Ação |
| --- | --- |
| `Alt + R` | Abrir / ocultar o Painel Completo |
| `Alt + S` | Disparar Scan OCR imediato (modo Vanilla) |
| `Alt + M` | Alternar modo (`Mini-HUD` → `Sob Demanda` → `2º Monitor`) |
| `Alt + L` | Destravar / travar o Mini-HUD para mover na tela |
| `Clique Esq` / `Dir` | Em qualquer item no painel: `+1` ou `-1` manual |

> **Dica sobre Fullscreen:** caso o jogo em Tela Cheia Exclusiva cubra o overlay no seu driver/monitor, altere o modo de vídeo do jogo para **Janela sem Bordas (Borderless)**.

---

## Compilar a partir do Código-Fonte

**Não é necessário instalar nenhum SDK externo!** O projeto usa apenas o compilador `.NET Framework 4.x` (`csc.exe`) e PowerShell já inclusos no Windows 10/11.

- **Build completa + testes + instalação automática do mini-mod BepInEx:**
  ```bat
  .\build-all.bat
  ```
- **Somente compilar e testar o `RoR2Companion.exe`:**
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\build.ps1
  .\RoR2Companion.exe --self-test
  ```

---

## Documentação para Agentes de IA

Consulte [AGENTS.md](AGENTS.md) para diretrizes de arquitetura, restrições de compilação (C# 5.0 / PowerShell 5.1 ASCII / reflexão zero-dependência) e fluxo de testes.
