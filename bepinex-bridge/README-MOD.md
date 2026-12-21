# Mini-Mod BepInEx — RoR2 Companion Live Bridge v1.1

Este mini-mod é **100% somente leitura** (não altera dano, drops, HUD, gameplay nem conquistas da Steam) e lê em tempo real direto da memória do *Risk of Rain 2* (a cada `0.35s`), enviando para o `RoR2Companion.exe`:
- **Sobrevivente atual, Nível, Estágio, Tempo da Run e Drones/aliados**
- **Inventário completo** com todos os itens e stacks (Base, SotV, SotS, Alloyed Collective, Hallowed Items e Hexes)
- **Itens no chão, Multishops, 3D Printers e Cauldrons próximos** (marcando o item que está na sua mira e ignorando terminais `?` ocultos)
- **Menus de seleção de itens abertos** (*Void Potential*, *Artifact of Command*, *Shipping Request Form*, etc.) para o overlay ranquear automaticamente cada opção por **Tier (`S+`, `S`, `A`, `B`, `C`, `EVITAR`)** conforme o seu boneco e build atual!

## Instalação rápida (1 comando)

Se você usa **r2modman**, **Gale** ou **BepInEx** direto na pasta do jogo, abra o PowerShell na pasta do projeto e rode:

```powershell
powershell -ExecutionPolicy Bypass -File .\bepinex-bridge\build-and-install-mod.ps1
```

O script localiza o *Risk of Rain 2* e o *BepInEx* automaticamente, compila `RoR2CompanionBridge.dll` com o compilador nativo do Windows e copia para `BepInEx\plugins\RoR2CompanionBridge\`.
