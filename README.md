# FINAL FANTASY X / X-2 HD Remaster — Tradução PT-BR

Instalador e atualizador **unificado, otimizado e direto ao ponto** em Português do Brasil para **Final Fantasy X** e **Final Fantasy X-2 + Last Mission** (Steam).

> **Direto ao ponto:** sem launcher extra antes da Steam, sem precisar de **26 GB** livres e sem modificar os arquivos gigantes `FFX_Data.vbf` (20,7 GB) ou `FFX2_Data.vbf` (17,8 GB).  
> Os **dois jogos** são traduzidos juntos em **segundos** (~17,8 MB) via *External File Loader* (`data\mods\`), preservando 100% dos arquivos originais e conquistas da Steam.

---

## Como Funciona (3 Botões Diretos)

1. Baixe `FFX-FFX2-Launcher-PTBR.exe` na aba **[Releases](https://github.com/RodrigoBergenthal/FFX-FFX2-Launcher-PT-BR/releases/latest)** (autossuficiente para Windows 10/11 64-bit — não precisa instalar `.NET`).
2. Abra o aplicativo — ele localiza sua pasta da Steam automaticamente e mostra apenas **3 ações diretas**:
   - **`INSTALAR`** *(ou `ATUALIZAR`)* — baixa o pacote unificado (~17,8 MB), valida o **SHA-256** e aplica **FFX (933 arquivos) + FFX-2 & Last Mission (1.151 arquivos) + External File Loader** em segundos. Depois é só abrir o jogo normalmente pela Steam!
   - **`REPARAR`** — verifica hashes SHA-256, corrige/reinstala qualquer arquivo faltante ou corrompido e limpa instalações antigas baseadas em backup de 20 GB (se presentes).
   - **`VERIFICAR ATUALIZAÇÃO`** — consulta o [`manifest.json`](manifest.json) no GitHub e atualiza tanto a tradução quanto o próprio aplicativo automaticamente.

---

## Por Que Esta Abordagem É Muito Mais Rápida e Segura?

| Aspecto | Instalador VBF Tradicional | Este Instalador Unificado (v2.0) |
|---|---|---|
| **Espaço extra exigido** | ~26 GB (backup + repack do VBF) | **~18 MB** (zero backup de 20 GB) |
| **Tempo de instalação** | Vários minutos | **Segundos** |
| **Jogos cobertos** | Apenas 1 jogo por vez | **FFX + FFX-2 + Last Mission juntos** |
| **Arquivos `.vbf` da Steam** | Modificados diretamente | **100% intactos** (`data\mods\`) |
| **Atualizações futuras** | Baixar tudo de novo manualmente | **1 clique pelo próprio app (SHA-256)** |

---

## Compilar a partir do Código-Fonte

Requisitos: **Windows 10/11** e **.NET 8 SDK**.

```powershell
dotnet publish src\FfxLauncher\FfxLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o dist
```

---

## Créditos

Todo o mérito das traduções pertence às equipes da comunidade brasileira que tornaram estes clássicos acessíveis em Português:

- **Instalador Unificado & Sistema de Atualização (MIT):** [RodrigoBergenthal](https://github.com/RodrigoBergenthal)
- **Tradução Final Fantasy X HD Remaster (PT-BR):** **Brazilian Warriors** (versão PS2) e **Tribo Gamer / Central de Traduções** (*Rhadamants, Heero Yui, Sergio-F, Brtraducoes, TyAgO-ExTrEmE*)
- **Tradução Final Fantasy X-2 + Last Mission (PT-BR):** **ManoXande**, **MarcioVinicius** e **RodrigoBergenthal** ([FFX-2-Traducao-PT-BR](https://github.com/RodrigoBergenthal/FFX-2-Traducao-PT-BR))
- **External File Loader (`ff10-file-loader.dll`):** **ffgriever** (offsets Steam 2026 atualizados por **ManoXande**)

*(Projeto 100% gratuito e sem fins lucrativos. Caso algum autor original deseje ajustes de crédito ou remoção, entre em contato via Issues no repositório.)*
