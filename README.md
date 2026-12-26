# FFX & FFX-2 HD Remaster — Launcher PT-BR

Launcher unificado em **Português do Brasil** para **FINAL FANTASY X / X-2 HD Remaster (Steam)** com **verificador e atualizador automático integrado**, gerenciador de traduções e diagnóstico de integridade.

> **Por que usar este Launcher?**  
> Você baixa **uma única vez**. Sempre que sair uma correção de tradução, uma nova versão do Launcher ou um patch do *External File Loader* após atualizações da Steam, o próprio Launcher avisa antes de você começar a jogar e atualiza tudo com 1 clique (com validação **SHA-256**).

---

## Recursos

- **Central de Inicialização:** inicie diretamente **Final Fantasy X**, **Final Fantasy X-2**, **Eternal Calm / Will**, o **Launcher Original** ou pela **Steam** (com overlay e conquistas ativos).
- **Verificador e Atualizador Integrado (`manifest.json` + SHA-256):**
  - Checa automaticamente ao abrir se existe nova versão do **Launcher**, do **External File Loader** ou da tradução do **FFX-2 PT-BR**;
  - Auto-atualiza o próprio Launcher e os pacotes de tradução sem precisar baixar tudo de novo manualmente.
- **Tradução FFX-2 PT-BR + Last Mission (1 clique):**
  - Instala, atualiza, pausa (para jogar em inglês) ou desinstala com segurança via `data\mods\` sem modificar o arquivo gigante `FFX2_Data.vbf` (17,8 GB).
- **Integração Oficial com FFX PT-BR (Tribo Gamer / Central de Traduções):**
  - Detecta automaticamente se o FFX e o menu inicial (`metamenu.vbf`) estão traduzidos;
  - Permite selecionar o pacote oficial baixado (`.rar` ou `.exe`) na Central de Traduções para extrair e acionar o instalador oficial com segurança, além de acionar o desinstalador oficial (`Desinstalador.exe`), respeitando integralmente os autores e a distribuição original.
- **Detector de Patch da Steam & Diagnóstico:**
  - Verifica os hashes **SHA-256** de `FFX.exe`, `FFX-2.exe` e `modules\ff10-file-loader.dll`;
  - Avisa imediatamente se a Square Enix atualizar o jogo na Steam e mostra o `hook.log` em tempo real.

---

## Como Usar

1. Baixe `FFX-FFX2-Launcher-PTBR.exe` na aba **[Releases](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)** (não precisa instalar `.NET` — o executável já é autossuficiente para Windows 10/11 64-bit).
2. Abra o Launcher: ele detecta automaticamente sua pasta da Steam (`FINAL FANTASY FFX&FFX-2 HD Remaster`) e verifica atualizações.
3. Na aba **Traduções & Atualizações**:
   - **Final Fantasy X-2:** clique em **Instalar / Atualizar FFX-2 PT-BR** (download direto do GitHub com validação SHA-256).
   - **Final Fantasy X:** clique em **Baixar na Central de Traduções** e depois em **Instalar pacote baixado (`.rar` / `.exe`)**.
4. Volte para a aba **Jogar** e divirta-se!

---

## Como Funciona a Atualização Futura (para Mantenedores)

O Launcher consulta o arquivo [`manifest.json`](manifest.json) diretamente na branch `main`:
- Para lançar uma nova tradução do FFX-2 ou novo `ff10-file-loader.dll`: publique o `.zip` em uma Release e atualize `ffx2Translation` / `loader` / `supportedSteamBuild` no `manifest.json`.
- Para lançar uma nova versão do Launcher: publique o novo `FFX-FFX2-Launcher-PTBR.exe` na Release e atualize `launcher.version`, `downloadUrl` e `sha256` no `manifest.json`.

---

## Compilar a partir do Código-Fonte

Requisitos: **Windows 10/11** e **.NET 8 SDK**.

```powershell
dotnet publish src\FfxLauncher\FfxLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o dist
```

---

## Créditos

- **Launcher Unificado PT-BR:** [RodrigoBergenthal](https://github.com/RodrigoBergenthal) (Licença MIT)
- **Tradução FFX-2 HD Remaster PT-BR:** **ManoXande**, **MarcioVinicius** e **RodrigoBergenthal** ([FFX-2-Traducao-PT-BR](https://github.com/RodrigoBergenthal/FFX-2-Traducao-PT-BR))
- **External File Loader:** **ffgriever** (offsets Steam 2026 atualizados por **ManoXande**)
- **Tradução FFX HD Remaster PT-BR:** **Tribo Gamer / Central de Traduções** (*Rhadamants, Heero Yui, Sergio-F, Brtraducoes, TyAgO-ExTrEmE*) — [Página Oficial](https://www.centraldetraducoes.net.br/2017/04/traducao-do-final-fantasy-x-hd-remaster-pc.html)
