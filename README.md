<div align="center">

# FINAL FANTASY X / X-2 HD Remaster — Tradução PT-BR

**Instalador e Atualizador Unificado (FFX + FFX-2 + Last Mission) em Português do Brasil para Steam**

[![Build .NET 8](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/actions/workflows/build.yml/badge.svg)](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/actions/workflows/build.yml)
[![Versão](https://img.shields.io/badge/Vers%C3%A3o-v2.0.1-22d3ee?style=for-the-badge)](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)
[![Pacote](https://img.shields.io/badge/Pacote%20Unificado-v2.1%20%C2%B7%2017%2C7%20MB-f59e0b?style=for-the-badge)](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)
[![Guia na Steam](https://img.shields.io/badge/Guia%20na%20Steam-Comunidade%20BR-1b2838?style=for-the-badge&logo=steam&logoColor=white)](https://steamcommunity.com/sharedfiles/filedetails/?id=3789483298)
[![Plataforma](https://img.shields.io/badge/Windows%2010%2F11-64--bit-0ea5e9?style=for-the-badge)](#como-usar-passo-a-passo)
[![Steam Deck](https://img.shields.io/badge/Steam%20Deck%20%2F%20Linux-ZIP%20Manual-10b981?style=for-the-badge)](#steam-deck--linux-proton)
[![Licença](https://img.shields.io/badge/Licen%C3%A7a-MIT-64748b?style=for-the-badge)](LICENSE)

<br/>

<img src="docs/screenshots/installer-v2.png" alt="Interface do Instalador Unificado FFX e FFX-2 PT-BR v2.0.1" width="760"/>

</div>

---

## O que é este projeto?

Uma ferramenta **gratuita, aberta e direta ao ponto** que instala e mantém atualizadas as traduções em **Português do Brasil** dos **dois jogos da coletânea** — **Final Fantasy X** e **Final Fantasy X-2 (+ Last Mission)** — em **segundos**, sem burocracia e sem modificar os arquivos originais da Steam.

- **Sem launcher extra antes da Steam:** você abre o aplicativo, clica em **Instalar**, fecha e joga normalmente pela **Steam**.
- **Sem precisar de 26 GB livres:** em vez de fazer cópia e repack do arquivo gigante `FFX_Data.vbf` (20,7 GB), toda a tradução dos **dois jogos** (`2.084` arquivos) é carregada de forma limpa via *External File Loader* (`data\mods\`), ocupando apenas **~17,7 MB** para baixar.
- **Baixe uma única vez:** sempre que sair uma correção de texto ou um patch após atualização da Steam, basta abrir o mesmo aplicativo e clicar em **Verificar Atualização**.

<div align="center">
  <img src="docs/screenshots/ffx-ptbr-ingame.jpg" alt="Final Fantasy X HD Remaster rodando em Português do Brasil via External File Loader" width="760"/>
  <br/>
  <sub><i>Final Fantasy X HD Remaster rodando 100% em PT-BR via <code>data\mods\</code> — sem alterar <code>FFX_Data.vbf</code>.</i></sub>
</div>

---

## Comparativo: Por que esta versão é muito melhor?

| Característica | Instalador VBF Tradicional | Instalador Unificado PT-BR (`v2.0+`) |
|---|---|---|
| **Espaço extra exigido no SSD/HD** | ~26 GB (backup + reempacotamento) | **~18 MB** (zero backup de 20 GB) |
| **Tempo de instalação** | Vários minutos | **Poucos segundos** |
| **Jogos traduzidos** | Apenas 1 jogo por vez | **FFX + FFX-2 + Last Mission juntos** |
| **Arquivos `.vbf` da Steam** | Modificados diretamente | **100% intactos** (`data\mods\`) |
| **Risco de *"Broken game data"*** | Alto após updates da Steam | **Zero** (100% reversível em 1 segundo) |
| **Detecção da pasta do jogo** | Manual / sujeita a erro | **Busca Inteligente Automática** (Steam AppID `359870`) |
| **Atualizações futuras** | Precisa procurar e baixar tudo de novo | **1 clique no próprio app** (com validação **SHA-256**) |

---

## Como Usar (Passo a Passo)

### 1. Baixe o aplicativo
Acesse a página de **[Releases](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)** e baixe o arquivo:
> **`FFX-FFX2-Launcher-PTBR.exe`** *(autossuficiente para Windows 10/11 64-bit — não precisa instalar `.NET`)*

### 2. Abra o instalador (Busca Inteligente Automática)
Ao abrir o aplicativo, ele faz tudo automaticamente:
1. Localiza sua instalação do jogo na Steam usando busca inteligente (Registro `Steam App 359870` → `libraryfolders.vdf` + `appmanifest_359870.acf` → varredura em todos os discos `C:` até `Z:`);
2. Conecta ao GitHub (`● GitHub conectado`) para checar se há atualizações;
3. Verifica a integridade dos executáveis da Steam (`FFX.exe` / `FFX-2.exe`) e dos arquivos instalados.

### 3. Escolha uma das 3 ações diretas

| Botão | O que faz |
|---|---|
| **`INSTALAR`** *(ou **`ATUALIZAR`**)* | Baixa o pacote unificado (`17,7 MB`), valida o **SHA-256** e instala automaticamente **FFX PT-BR (`933` arquivos, com telas iniciais limpas) + FFX-2 & Last Mission PT-BR (`1.151` arquivos) + External File Loader** em `data\mods\`. Se detectar um backup antigo de 20 GB da instalação VBF tradicional, oferece restaurar o VBF original e liberar o espaço no seu SSD! |
| **`REPARAR`** | Rebaixa e revalida todos os **2.084 arquivos** + DLLs do *External File Loader* (`SHA-256`), corrigindo qualquer arquivo corrompido, faltante ou tradução desativada. |
| **`VERIFICAR ATUALIZAÇÃO`** | Consulta instantaneamente o [`manifest.json`](manifest.json) no GitHub. Se houver nova versão do **próprio aplicativo** ou do **pacote de tradução/loader** (por exemplo, após um patch da Square Enix na Steam), oferece a atualização automática em 1 clique. |

### 4. Jogue pela Steam normalmente!
Assim que aparecer **`● FFX + FFX-2 PT-BR v2.1 ativos — 2.084 arquivos verificados (SHA-256 OK)`**, pode fechar o instalador e abrir o jogo normalmente pela sua biblioteca **Steam**.

### Como Desinstalar (100% reversível)
Basta clicar em **`Desinstalar`** no canto inferior direito do aplicativo. Ele remove apenas o *External File Loader* e a pasta `data\mods\`, devolvendo os dois jogos ao inglês original em 1 segundo — sem afetar seus saves.

---

## Steam Deck / Linux (Proton)

Se você joga no **Steam Deck** ou **Linux**:
1. Na aba **[Releases](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)**, baixe o pacote **`FFX-FFX2-Traducao-PTBR-v2.1.zip`** (`17,7 MB`).
2. Extraia o conteúdo diretamente na pasta raiz do jogo (`.../steamapps/common/FINAL FANTASY FFX&FFX-2 HD Remaster/`), ao lado de `FFX.exe` e `FFX-2.exe`.
3. Na Steam, abra **Propriedades do jogo → Geral → Opções de Inicialização** e adicione:
   ```bash
   WINEDLLOVERRIDES="dinput8=n,b" %command%
   ```
4. Pronto! Os dois jogos carregarão a tradução PT-BR automaticamente via Proton.

---

## Perguntas Frequentes (FAQ)

<details>
<summary><b>As conquistas (Achievements) da Steam e meus saves continuam funcionando?</b></summary>
<br/>
Sim! A tradução não interfere em conquistas, nuvem da Steam (Steam Cloud) ou arquivos de save existentes.
</details>

<details>
<summary><b>O Windows SmartScreen mostrou um aviso ao abrir o .exe. É seguro?</b></summary>
<br/>
Sim. Como este é um projeto gratuito e open-source sem certificado pago (EV Code Signing), o Windows SmartScreen pode exibir <i>"O Windows protegeu o computador"</i> nos primeiros downloads. Basta clicar em <b>Mais informações → Executar assim mesmo</b>. Todo o código-fonte está aberto neste repositório, todas as compilações passam no Windows Defender com <b>0 ameaças</b> e todos os downloads são validados por <b>SHA-256</b>.
</details>

<details>
<summary><b>E se a Square Enix atualizar o jogo na Steam e a tradução parar de carregar?</b></summary>
<br/>
O instalador detecta automaticamente quando o hash de <code>FFX.exe</code> ou <code>FFX-2.exe</code> muda em relação à build compatível. Assim que publicarmos o novo <code>ff10-file-loader.dll</code> atualizado, basta abrir o mesmo aplicativo e clicar em <b>Verificar Atualização</b> para corrigir em segundos.
</details>

<details>
<summary><b>Posso usar se eu já tinha instalado a tradução antiga de 26 GB da Tribo Gamer?</b></summary>
<br/>
Sim! Se o instalador detectar a pasta <code>Backup\data\FFX_Data.vbf</code> (20,7 GB) deixada pelo instalador antigo, ele pergunta automaticamente se você quer restaurar o VBF original da Steam e liberar esses 20+ GB antes de aplicar a tradução otimizada via <code>data\mods\</code>.
</details>

<details>
<summary><b>Como funciona a compatibilidade com a build atual da Steam?</b></summary>
<br/>
Testado e verificado na build Steam de <b>10/09/2026</b> (<code>FFX.exe</code> e <code>FFX-2.exe</code>), utilizando o <i>External File Loader v1.1.2</i> com offsets atualizados para os dois executáveis.
</details>

---

## Segurança & Integridade

Todos os arquivos baixados pelo aplicativo passam por verificação rigorosa de **SHA-256** antes de qualquer extração ou substituição, usando o manifesto público [`manifest.json`](manifest.json).

- **Código-fonte 100% aberto** (C# / .NET 8 WPF) — qualquer pessoa pode auditar ou compilar localmente:
  ```powershell
  dotnet publish src\FfxLauncher\FfxLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o dist
  ```

---

## Comunidade & Suporte

- **Guia Oficial na Steam:** [Comunidade Steam — Tradução PT-BR FFX & FFX-2](https://steamcommunity.com/sharedfiles/filedetails/?id=3789483298)
- Se o projeto te ajudou, deixe uma **estrela (★)** aqui no GitHub e um **joinha (👍)** no guia da Steam para ajudar mais jogadores brasileiros!

---

## Créditos

Todo o mérito pelas traduções pertence às equipes da comunidade brasileira que tornaram estes clássicos jogáveis em nosso idioma:

- **Instalador Unificado, Empacotamento & Atualizador (`MIT`):** [RodrigoBergenthal](https://github.com/RodrigoBergenthal)
- **Tradução Final Fantasy X HD Remaster (PT-BR):** **Brazilian Warriors** (versão PS2) e **Tribo Gamer / Central de Traduções** (*Rhadamants, Heero Yui, Sergio-F, Brtraducoes, TyAgO-ExTrEmE*)
- **Tradução Final Fantasy X-2 + Last Mission (PT-BR):** **ManoXande**, **MarcioVinicius** e **RodrigoBergenthal** ([FFX-2-Traducao-PT-BR](https://github.com/RodrigoBergenthal/FFX-2-Traducao-PT-BR))
- **External File Loader (`ff10-file-loader.dll`):** **ffgriever** *(offsets Steam 2026 atualizados por **ManoXande**)*

*(Projeto 100% gratuito, comunitário e sem fins lucrativos. Caso algum autor original deseje ajustes de crédito ou remoção de conteúdo, abra uma Issue neste repositório.)*

