# Kakuna's Recomp: guia técnico

Versão do documento: **2.3.1** (17 de dezembro de 2026).

Este guia explica por dentro o **launcher** e a **Kakuna Mix**:
- o que cada arquivo faz e onde ele fica;
- o que o launcher passa ao recompilador e como a memória de vídeo é gerida;
- onde ficam o cache e os saves, e como ler os logs;
- como compilar e publicar uma versão.

Para jogar, o [README](../README.md) basta. Este documento é para quem vai mexer, diagnosticar ou continuar o projeto.

> O projeto não contém, e nunca vai conter, arquivos, código ou recursos do jogo. Cada pessoa usa a
> sua própria cópia. O launcher **não escreve nada na pasta do jogo**.

---

## Sumário

1. [Visão geral](#1-visão-geral)
2. [A instalação: pastas e arquivos](#2-a-instalação-pastas-e-arquivos)
3. [Saves, cache e logs](#3-saves-cache-e-logs)
4. [O launcher](#4-o-launcher)
5. [A Kakuna Mix (o recompilador)](#5-a-kakuna-mix-o-recompilador)
6. [Memória de vídeo: como a Mix gere a placa](#6-memória-de-vídeo-como-a-mix-gere-a-placa)
7. [Cache de pipelines, shaders e o manifesto](#7-cache-de-pipelines-shaders-e-o-manifesto)
8. [Upscaler, FSR e as opções gráficas do jogo](#8-upscaler-fsr-e-as-opções-gráficas-do-jogo)
9. [Logs: como ler](#9-logs-como-ler)
10. [Desempenho: medições e lições](#10-desempenho-medições-e-lições)
11. [Compilar e publicar](#11-compilar-e-publicar)
12. [Referência de variáveis de ambiente](#12-referência-de-variáveis-de-ambiente)
13. [Histórico de versões](#13-histórico-de-versões)

---

## 1. Visão geral

O jogo é um executável de Xbox Series: uma imagem **PE32+ x86-64** feita para o processador Zen 2 do console. Como o
código de máquina já é x86-64, **ele não é traduzido**: roda nativo no processador do PC. O recompilador cuida do que
muda entre o console e o PC.

| Camada | O que faz | Onde está no código |
|---|---|---|
| Carregador | Mapeia o executável do título na memória do processo, resolve as importações e aplica os ganchos | `crates/larp-loader`, `crates/larp-pe` |
| HLE (sistema) | Implementa a API de sistema do Xbox: arquivos, memória, threads, entrada, áudio, saves, configurações | `crates/larp-hle` |
| GPU | Recebe os comandos D3D12.X do título e os executa em D3D12 do PC | `crates/larp-gpu` |
| Shaders | Converte os shaders do console (DXIL com extensões Xbox e código GFX10) em DXIL do PC | `crates/larp-shader` |
| Específico do título | Formatos, identidades de build, ganchos no código do jogo e tabela de opções gráficas | `crates/larp-game` |
| Linha de comando | `larp.exe`: `run`, `config`, `tdr`, `recommend`, `zip-logs`... | `apps/larp` |

O **launcher** (`KakunaLauncher.exe`) é só a interface. Ele monta as variáveis de ambiente e a linha de comando,
chama o recompilador escolhido e redireciona a saída para um log.

```
KakunaLauncher.exe
  └─ cmd.exe /d /c ""bin\larp.exe" run "<exe do jogo>" --execute --console series-s --stream-budget 2500 >> "logs\<data>-jogo.log" 2>&1"
        └─ larp.exe ── carregador ── HLE ── camada GPU ── bin\D3D12\D3D12Core.dll (Agility SDK) ── driver da placa
                                               └─ bin\fsr\amd_fidelityfx_*.dll (FSR)
                                               └─ bin\shader-replace\*.dxil (shaders de substituição)
```

O launcher tem **dois recompiladores**:

- **Kakuna Mix** (`bin\larp.exe`): a nossa fusão, com as opções do launcher.
- **Clancy seco** (`bin\clancy\clancy.exe`): o [Clancy](https://github.com/ka1qux/clancy-larp) v1.8.6 compilado sem
  nenhuma mudança. Ele recebe só as pastas, sem nenhum ajuste nosso.

---

## 2. A instalação: pastas e arquivos

Exemplo com a instalação em `C:\Games\KakunaRecomp` (pode ser qualquer pasta, desde que fora da pasta do jogo):

```
C:\Games\KakunaRecomp\
├─ KakunaLauncher.exe          launcher (C# / WinForms, .NET Framework 4.x)
├─ launcher.ini                configurações do launcher (criado ao salvar)
├─ version.txt                 tag da versão instalada (ex.: v2.3.1); o Atualizar compara com o GitHub
├─ LEIA-ME.txt                 instruções curtas
├─ LICENSE.txt                 GPL-3.0-or-later (a Mix)
├─ LICENSE-clancy.txt          GPL-3.0 (o Clancy)
├─ CREDITS.md                  créditos de cada parte
├─ logs\                       um log por partida (se "Gravar log" estiver ligado)
├─ update\                     temporária, só durante uma atualização
└─ bin\
   ├─ larp.exe                 Kakuna Mix
   ├─ D3D12\
   │  ├─ D3D12Core.dll         runtime D3D12 Agility SDK (versão 1.620.2)
   │  └─ d3d12SDKLayers.dll    camada de depuração do D3D12 (só usada com LARP_D3D12_DEBUG=1)
   ├─ fsr\
   │  ├─ amd_fidelityfx_loader_dx12.dll            carregador do FidelityFX (escolhe a versão)
   │  ├─ amd_fidelityfx_upscaler_dx12.dll          upscalers: FSR 4.1.2, 3.1.6 e 2.3.4
   │  └─ amd_fidelityfx_framegeneration_dx12.dll   geração de quadros FSR 3.1.6
   ├─ shader-replace\          shaders de substituição compilados (~160 arquivos)
   │  ├─ <hash>.<estágio>.dxil       o código compilado (estágio: vertex, pixel, compute, mesh)
   │  ├─ <hash>.<estágio>.views      as views de estrutura que o shader declara
   │  └─ <hash>.<estágio>.interface  a interface de ligação (quando há)
   └─ clancy\
      ├─ clancy.exe            Clancy v1.8.6, sem mudanças
      ├─ D3D12\                o mesmo runtime Agility
      ├─ shader-replace\       os shaders de substituição do Clancy
      └─ SOURCE.txt            commit exato do código-fonte do Clancy usado
```

O `larp.exe` procura o `D3D12\D3D12Core.dll` na própria pasta. Sem ele, cai no runtime D3D12 do Windows
(a linha `D3D12 runtime: asking Windows for SDK version ...` no log). O launcher se recusa a iniciar se ele faltar.

---

## 3. Saves, cache e logs

### 3.1 Pasta dos saves (`data_dir`, variável `LARP_DATA_DIR`)

O padrão é `%LOCALAPPDATA%\KakunaRecomp\data-larp` para a Mix e `...\data-clancy` para o Clancy. Dentro dela, uma
pasta por título, com o **title ID** `7952987A`:

```
<data_dir>\
├─ stalls.log                      registro de travadas longas
└─ 7952987A\
   ├─ settings.ini                 opções do jogo e do recomp (o menu F10 e o perfil Desempenho escrevem aqui)
   ├─ saves\0009000000000001\      os saves do jogo
   ├─ storage\                     armazenamento do título (configurações dele, cloudcache, cloudpers)
   ├─ temp\                        temporários do título
   ├─ crashes.log                  registro de cada falha
   ├─ achievements.txt, playtime.txt, menu_style.ini
   └─ playtime.lock
```

`larp.exe config`, com as variáveis `LARP_GAME_DIR`, `LARP_DATA_DIR` e `LARP_CACHE_DIR` definidas, mostra cada caminho
resolvido (`profile_dir`, `saves_dir`, `storage_dir`, `pipelines`) sem criar nada.

### 3.2 Pasta do cache (`cache_dir`, variável `LARP_CACHE_DIR`)

O padrão é `%LOCALAPPDATA%\KakunaRecomp\cache-larp`. Ela ocupa ~1,5 GB depois de jogar um tempo:

| Pasta ou arquivo | O que guarda | Tamanho típico |
|---|---|---|
| `shaders\` | Os shaders do jogo já traduzidos (~19 mil arquivos) | ~780 MB |
| `pipelines\` | Os blobs dos pipelines do driver e o manifesto quente (~75 mil arquivos) | ~310 MB |
| `safe-pipelines\` | Os mesmos blobs para o modo seguro (`--safe`), separados | ~320 MB |
| `images\` | Imagens convertidas | ~120 MB |
| `dstorage\` | Dados do DirectStorage | poucos MB |
| `safe-mode.marker` | Deixado quando o processo é encerrado à força: a próxima partida desse mesmo executável começa uma vez em modo seguro | 0 |

A primeira partida demora porque tudo isso é criado. Da segunda em diante, os pipelines vêm do cache
([seção 7](#7-cache-de-pipelines-shaders-e-o-manifesto)). **Apagar o cache não perde saves**, só refaz o trabalho.

### 3.3 Logs (`<instalação>\logs`)

- Um arquivo por partida: `aaaaMMdd-HHmmss-jogo.log` (Mix) ou `...-clancy.log` (Clancy).
- É a saída inteira do recompilador (stdout e stderr), mais um cabeçalho do launcher. O formato está na
  [seção 9](#9-logs-como-ler).
- `larp.exe zip-logs` empacota os logs e as configurações num ZIP para enviar. Revise o ZIP antes de mandar, porque
  ele pode ter caminhos com o seu nome de usuário.

---

## 4. O launcher

### 4.1 Código e build

| Item | Caminho |
|---|---|
| Código | `launcher/KakunaLauncher.cs` (um arquivo, C# 5, WinForms) |
| Build | `launcher/build.cmd` (usa o `csc.exe` do .NET Framework que vem com o Windows) |
| Binário | `launcher/KakunaLauncher.exe` (versionado no repositório e no zip) |
| Release | `launcher/Make-Release.ps1` ([seção 11](#11-compilar-e-publicar)) |

A versão fica no atributo `AssemblyVersion` do próprio `.cs` (hoje `2.3.1.0`).

### 4.2 `launcher.ini`

Fica ao lado do `KakunaLauncher.exe`, em UTF-8, uma chave `nome=valor` por linha, e `#` começa um comentário.
É lido ao abrir e regravado ao clicar em **Jogar** e ao fechar a janela.

| Chave | Valores | Padrão | Controle na janela |
|---|---|---|---|
| `game_dir` | pasta | vazio | Pasta do jogo |
| `game_exe` | arquivo `.exe` | vazio (preenchido se a pasta tiver um só `.exe`) | Executável do jogo |
| `recomp` | `mix`, `clancy` | `mix` | Qual usar |
| `data_dir` / `cache_dir` | pasta | `%LOCALAPPDATA%\KakunaRecomp\data-larp` / `cache-larp` | Saves e cache da Mix |
| `data_dir_clancy` / `cache_dir_clancy` | pasta | `...\data-clancy` / `cache-clancy` | Saves e cache do Clancy |
| `console` | `series-s`, `series-x` | `series-s` | Perfil do console |
| `graphics` | `desempenho`, `manual` | `desempenho` | Perfil gráfico |
| `stream` | `cat2500`, `jogo`, `3000`, `auto` | `cat2500` | Memória de streaming |
| `lod_cut` | `0`, `1` | `1` | Corte de LOD |
| `light_triggers` | `0`, `1` | `1` | Gatilhos leves |
| `log` | `0`, `1` | `1` | Gravar log |
| `dred` | `0`, `1` | `0` | Diagnóstico de travamento da placa |
| `fsr31` | `0`, `1` | `1` | FSR 3.1 em vez do FSR 4 |
| `card_times` | `0`, `1` | `0` | Medir no log o tempo da placa por etapa |

### 4.3 O que cada opção vira

Com **Kakuna Mix** (só valem para ela):

| Opção | Variáveis de ambiente / argumentos |
|---|---|
| (sempre) | `LARP_ALIAS_INIT=1`, `LARP_SKIP_UNBUILT_RT=1` (os dois consertos do Clancy, [5.3](#53-as-nossas-chaves)) |
| (sempre) | `LARP_GAME_DIR`, `LARP_DATA_DIR`, `LARP_CACHE_DIR` |
| Perfil do console | `--console series-s` ou `--console series-x` |
| Perfil gráfico **Desempenho** | regrava o `settings.ini` do jogo antes de abrir ([4.6](#46-o-perfil-desempenho)) e `LARP_KEPT_MIPS_MB=128` |
| Memória de streaming | `jogo` → `--stream-budget 4000`; `3000` → `--stream-budget 3000`; `auto` → nada (o automático do recomp); `cat2500` → `--stream-budget 2500` **e** `LARP_STREAM_CATEGORIES_ONLY=1` |
| Corte de LOD | `LARP_LOD_SCALE=0.35`, `LARP_SMALL_CULL=2.5`, `LARP_VEHICLE_LOD_BIAS=0.5` |
| Gatilhos leves | `LARP_TRIGGER_FULL=0.6` |
| Diagnóstico de travamento | `LARP_D3D12_DRED=1` |
| FSR 3.1 em vez do FSR 4 | `LARP_FSR_VERSION=3.1` |
| Medir o tempo da placa | `LARP_CARD_TIMES=1` (só com o log ligado) |

Com **Clancy seco**, o launcher passa só `CLANCY_GAME_DIR`, `CLANCY_DATA_DIR`, `CLANCY_CACHE_DIR`,
`CLANCY_SHADER_REPLACE=<bin\clancy\shader-replace>` e `CLANCY_FSR_PATH=<bin\fsr>`, além de `--console`.

### 4.4 O fluxo do botão Jogar (`Launch()`)

1. **Checagens (`Ready()`).** Se alguma falha, o launcher mostra o motivo e para.
   - O recompilador existe (`bin\larp.exe` ou `bin\clancy\clancy.exe`) e há `D3D12\D3D12Core.dll` ao lado dele.
   - A pasta do jogo e o executável existem.
   - As pastas dos saves e do cache foram definidas **e não ficam dentro da pasta do jogo**.
   - O Visual C++ Redistributable x64 está instalado (procura `vcruntime140_1.dll` em `System32`).
   - Nenhum `larp.exe` ou `clancy.exe` já está rodando.
2. Grava o `launcher.ini` e cria as pastas dos saves e do cache.
3. Com a Mix no perfil Desempenho, aplica o perfil ao `settings.ini` ([4.6](#46-o-perfil-desempenho)).
4. Monta os argumentos: `run "<exe>" --execute --console <perfil>` e, se houver, `--stream-budget <MB>`.
5. **Limpa o ambiente.** Remove do ambiente herdado toda variável que comece com `LARP_`, `VICTORY_` ou `CLANCY_`,
   e também `RUST_LOG`. Depois põe só as do launcher. Assim nada que sobrou de outro script interfere.
6. Se o log estiver ligado, cria `logs\<aaaaMMdd-HHmmss>-jogo.log` com o cabeçalho:
   ```
   # launcher v2.3.1 Kakuna Mix 2026-12-17T12:49:07
   # env LARP_ALIAS_INIT=1
   # env ...                       (uma linha por variável)
   # perfil Desempenho gravado em 1 settings.ini
   # args run "<exe do jogo>" --execute --console series-s --stream-budget 2500
   ```
7. Inicia `cmd.exe /d /c ""<recompilador>" <args> >> "<log>" 2>&1"`, sem janela, com a pasta do recompilador como
   pasta de trabalho. Sem log, a saída vai para `NUL`. Um redirecionamento simples para arquivo não custa nada ao
   jogo.
8. Ao terminar, mostra **"O jogo fechou"** com o código de saída ([9.6](#96-códigos-de-saída-e-travamentos-da-placa)).

### 4.5 A linha de comando gerada (exemplo real)

```
bin\larp.exe run "D:\MeuJogo\<executável>.exe" --execute --console series-s --stream-budget 2500
```

As opções do `larp.exe run` são:
- `--execute`: inicia o título; sem ela, para depois de mapear.
- `--console`: `series-s` ou `series-x`.
- `--stream-budget <MB>`: orçamento de memória de streaming.
- `--card-budget <MB>`: orçamento da placa que a camada assume.
- `--safe` / `--safe-strict`: modo seguro.
- `--strict` e `--unimplemented`: para depuração.

Argumentos para o próprio título vão depois de `--`.

### 4.6 O perfil Desempenho

`ApplyProfile()` procura `<data_dir>\<pasta>\settings.ini`. Se não achar, cria `<data_dir>\7952987A\settings.ini`.

- Regrava **só** as chaves da lista abaixo. O resto do arquivo, os comentários, as quebras de linha e o BOM ficam
  como estavam.
- Chave que não existe é inserida na seção certa.
- Rodar duas vezes dá o mesmo arquivo.

A última coluna é o valor que o próprio título usa, segundo a linha `ours put in` do log (perfil Series S).

| Seção | Chave | Valor | Valor do título |
|---|---|---|---|
| `[picture]` | `texture_detail` | `1 level down` | (opção da camada, [6.3](#63-outras-peças)) |
| `[picture]` | `vignette`, `film_grain`, `lens_flares` | `off` | (efeitos de imagem da camada) |
| `[untested]` | `directional_shadow_quality` | `low` | medium |
| `[untested]` | `shadow_soft_shadows` | `medium` | high |
| `[untested]` | `shadow_particle_shadows` | `off` | on |
| `[untested]` | `decal_quality`, `deepsurface_quality`, `mirror_quality` | `medium` | high |
| `[untested]` | `people_texture_limit`, `people_props_texture_limit` | `high` | ultra |
| `[untested]` | `volumetrics_quality` / `volumetrics_lighting_quality` | `low` | custom / low |
| `[untested]` | `water_quality` / `water_lighting_quality` | `low` | custom / high |
| `[untested]` | `water_simulation_quality` / `water_surface_wave_sim_quality` / `water_tessellation_quality` | `low` | medium / medium / low |
| `[untested]` | `water_reflection_res_x` / `_y` | `256` / `128` | 512 / 256 |
| `[untested]` | `water_reflection_ssr` | `off` | on |
| `[untested]` | `bvh_quality`, `rt_directional_shadows`, `rt_local_shadows` | `low` | low (fixa a escolha) |

No modo **Manual** o launcher não toca no arquivo e vale o que estiver nele, ou seja, o que você escolheu no F10.
O formato do `settings.ini` está explicado em [8.3](#83-o-settingsini-do-jogo).

### 4.7 Atualizar (`RunUpdate()`, `Download()`, `Install()`)

1. Chama `GET https://api.github.com/repos/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest` (TLS 1.2,
   `User-Agent: KakunaLauncher`) e tira do JSON o `tag_name` e a URL do asset `KakunaRecomp.zip`.
   - A variável `KAKUNA_RELEASES_API` troca esse endereço, para testes.
2. Compara a tag com o `version.txt` como versão (`v2.3.1` > `v2.3.0`). Só oferece uma tag **mais nova**, a menos que
   a instalação esteja incompleta.
3. Baixa para `<instalação>\update\KakunaRecomp.zip` e extrai em `update\novo\`. Confere se há `KakunaLauncher.exe` e
   `bin\larp.exe` e grava `version.txt` com a tag.
4. Cria `%TEMP%\kakuna-atualizar-<pid>.cmd` e fecha o launcher. O script:
   - espera o processo do launcher sair;
   - espelha `bin\shader-replace` e `bin\clancy\shader-replace` com `robocopy /MIR`, o que remove shaders antigos;
   - copia o resto com `robocopy /E`, sem apagar nada do usuário;
   - apaga `update\` e reabre o launcher com `--atualizado`.
5. `launcher.ini`, saves, cache e logs não são tocados.

Opções de linha de comando do launcher:

| Opção | Efeito |
|---|---|
| `--jogar` | Abre e já clica em Jogar com o que está salvo (bom para atalho) |
| `--atualizar` | Procura e instala uma versão nova sem perguntar |
| `--atualizado` | Usada pelo script de atualização ao reabrir |

---

## 5. A Kakuna Mix (o recompilador)

### 5.1 De onde vem cada parte

| Camada | Origem | O que traz |
|---|---|---|
| Base | [LarpCity](https://github.com/larpcity/larp), linha AMD `release/1.4.0-amd` | O recompilador inteiro |
| Correções de RDNA 2 e de memória | [larp-amd](https://github.com/iceboerg00/larp-amd) | Ajustes para placas AMD de 8 GB |
| Consertos de travamento | [Clancy](https://github.com/ka1qux/clancy-larp) | `LARP_ALIAS_INIT`, `LARP_SKIP_UNBUILT_RT` |
| Kakuna | este repositório | Corte de LOD, gatilhos leves, streaming só nas categorias, launcher e perfil |

Os créditos completos estão em [CREDITS.md](../CREDITS.md). Licença: GPL-3.0-or-later.

### 5.2 Árvore do código

```
kakuna-recomp\
├─ apps\larp\                 o executável larp.exe (CLI); src\detail.rs = corte de LOD; build.rs = shaders de substituição
├─ crates\
│  ├─ larp-core\              configuração (caminhos), logging, política de não escrever dados do jogo no repositório, chaves (switch)
│  ├─ larp-pe\                leitura de imagens PE32+ e bibliotecas de importação
│  ├─ larp-loader\            mapeia e executa o código do título no processo
│  ├─ larp-hle\               API de sistema do Xbox; settings\ (menu F10, settings.ini), modules\ (entrada, áudio, memória...)
│  ├─ larp-gpu\               D3D12.X → D3D12: pager.rs, cardmem.rs, residency.rs, heaps.rs, poolheap.rs, rt.rs,
│  │                          fsr.rs, cardzones.rs, sessionwatch.rs, hostmem.rs, shader_replace.rs, pipeline\manifest.rs...
│  ├─ larp-shader\            tradução dos shaders do console
│  ├─ larp-game\              do título: settings.rs (tabela das opções gráficas), hooks.rs (ganchos e fases de render)
│  ├─ larp-formats\           formatos da plataforma (texturas com tiling, BCPack...)
│  ├─ larp-pipeline\          conversões offline para o cache do usuário
│  └─ larp-tracy\             integração com o profiler Tracy (só em builds com a feature)
├─ shaders\replace\           os shaders de substituição em HLSL (<hash>.<estágio>.hlsl + .views/.interface)
├─ launcher\                  KakunaLauncher.cs, build.cmd, Make-Release.ps1
├─ tools\kakuna\              os nossos scripts de análise de log (seção 9.5)
├─ docs\                      documentação (este guia, environment-variables.md, troubleshooting...)
└─ target\                    saída do build (release\larp.exe, shader-replace\)
```

### 5.3 As nossas chaves

Todas ficam **desligadas por padrão** no código. É o launcher que liga cada uma.

| Variável | Arquivo | O que faz | Origem |
|---|---|---|---|
| `LARP_ALIAS_INIT=1` | `crates/larp-gpu/src/poolheap.rs` | Inicializa cada textura posta no heap do pool alias (barreira de "undefined" com discard) antes da primeira submissão. No console isso não é preciso; no PC, sem isso, a placa caía nos primeiros quadros do mundo (12 de 62 partidas numa RX 7800 XT limitada a 8 GB; 0 de 25 com a chave) | Clancy |
| `LARP_SKIP_UNBUILT_RT=1` | `crates/larp-gpu/src/rt.rs` | Descarta o dispatch que traçaria uma estrutura de ray tracing que ninguém construiu. No driver AMD esse traço não terminava (0x887A0006 nos primeiros quadros) | Clancy |
| `LARP_LOD_SCALE`, `LARP_SMALL_CULL`, `LARP_VEHICLE_LOD_BIAS` | `apps/larp/src/detail.rs` | Troca, na memória e ao carregar, os valores que o `CSettingsManager::ApplySettings` do título copia para as globais de LOD (`+0x22434a0` na build 1.0.2.1). Cada local é conferido byte a byte antes, e o valor é mantido a partida toda, porque o jogo volta a escrever 1.0 depois. Menos draws por quadro | Kakuna (VIctory-xmem / Hydra) |
| `LARP_TRIGGER_FULL=0.6` | `crates/larp-hle/src/modules/gameinput.rs` | O gatilho a 60% do curso já lê como apertado até o fim (`v / 0.6`, no máximo 1) | Kakuna |
| `LARP_STREAM_CATEGORIES_ONLY=1` | `crates/larp-gpu/src/pager.rs` | O orçamento de streaming baixa **só os orçamentos das categorias**; o total do pool do título continua o dele ([6.2](#62-o-pager-de-streaming)) | Kakuna 2.3 (ideia do fork do jaxe, via vodka-rdna e VIctory Bogdy) |
| `LARP_KEPT_MIPS_MB=128` | `crates/larp-gpu/src/mips.rs` | Limite (MiB) do cache de níveis de mip não usados na placa. O padrão é 1/24 do alvo, ~230 MB em 8 GB | larp |
| `LARP_FSR_VERSION=3.1` | `crates/larp-gpu/src/fsr.rs` | Força a versão do upscaler FidelityFX ("3.1" casa com 3.1.6) | larp |
| `LARP_CARD_TIMES=1` | `crates/larp-gpu/src/cardzones.rs` | Mede com timestamps o tempo da placa por tipo de trabalho e por fase de render ([9.4](#94-tempos-da-placa-larp_card_times)) | larp |

Lista completa das variáveis: [seção 12](#12-referência-de-variáveis-de-ambiente) e
[environment-variables.md](environment-variables.md).

---

## 6. Memória de vídeo: como a Mix gere a placa

### 6.1 Orçamento do Windows

O Windows (DXGI) dá ao processo um **orçamento** de memória da placa. É menos que a placa tem, e diminui quando outros
programas usam a placa. Numa RX 6650 XT de 8 GB:

- com o jogo fechado, o Windows e os programas já ocupavam **~1,8 GB**: dwm 727 MB, Steam (navegador interno) 413,
  software da AMD ~240, Discord 180, outros ~200;
- o orçamento do jogo ficou entre **5,3 e 5,7 GB**. No início do processo ele aparece como 7378 MB e cai quando o
  jogo cresce.

Quando a memória em uso passa do orçamento, o Windows tira alocações da placa para a RAM. A GPU passa a esperar
transferências pelo PCIe, e o tempo da placa por quadro sobe ([seção 10](#10-desempenho-medições-e-lições)).

### 6.2 O pager de streaming

`crates/larp-gpu/src/pager.rs` substitui o alocador de memória de streaming do título (níveis de textura e geometria).

- **O pool do título.** Com perfil Series S, o título pede um total de **3977 MB** e 10 orçamentos por categoria:
  `1029, 96, 100, 80, 100, 16, 8, 16, 1, 0 MB`.
- **`--stream-budget <MB>` (modo normal, `lower_budget`).** Baixa o **total** do pool para o valor pedido e escala
  as categorias acima de 32 MiB pela razão pedido/total; as de 32 MiB ou menos ficam.
- **Automático.** Sem `--stream-budget`, em placas com menos de 10 GB o alvo é o maior entre 1/3 do orçamento da
  placa e o piso de 2400 MB, ~2459 MB em 8 GB.
- **O problema do total baixo.** O total também admite cargas que nenhuma categoria afina: terminar de carregar o
  mapa, o celular, a roda de itens. Com o total em 2459 ou 3000 MB, o pool fica cheio e o recomp recusa essas cargas
  **de 40 a 130 milhões de vezes por minuto**. Aparecem ícones vazios na roda de itens, máscaras que não equipam,
  interiores que não carregam e o personagem preso numa pose.
- **`LARP_STREAM_CATEGORIES_ONLY=1` (Kakuna 2.3).**
  - Escala só as categorias e não escreve o total.
  - Os contadores internos `OWN`, `LOWERED` e `BUDGET_FROM` ficam zerados, então a pausa e os empréstimos tratam o
    pool como do título.
  - Com 2500 MB, as categorias ficam `646.8, 60.3, 62.8, 50.2, 62.8` e as pequenas não mudam.
  - Linha no log:
    ```
    streamed memory: the title's pool budget stays 3977 MB (LARP_STREAM_CATEGORIES_ONLY); its category budgets lowered
    for a target of 2500 MB (--stream-budget) from 1029.0, 96.0, 100.0, 80.0, 100.0, 16.0, 8.0, 16.0, 1.0, 0.0 MB
    to 646.8, 60.3, 62.8, 50.2, 62.8, 16.0, 8.0, 16.0, 1.0, 0.0 MB (4 of 32 MiB or less kept)
    ```

### 6.3 Outras peças

| Peça | Arquivo | O que faz |
|---|---|---|
| Textura um nível abaixo | `cardmem.rs` | `texture_detail = 1 level down`: as texturas de streaming ficam um nível abaixo do que o título escolhe (`card memory: streamed textures 1 levels below the title's choice`) |
| Pressão de streaming | `cardmem.rs` | Com a placa acima do orçamento, afina as texturas distantes em níveis de 0 a 4; as próximas mantêm o detalhe por mais tempo (`streaming pressure: far streamed textures thinned to level N of 4`) |
| Pool alias compartilhado | `poolheap.rs`, `cardmem.rs` | Em placas com menos de 10 GB, os alvos de render que nunca vivem ao mesmo tempo dividem memória. Exemplo: 641 membros, 1609 MB próprios, cabem em **506 MB**. `LARP_ALIAS_SHARE=0/1` força |
| Prioridade de residência | `residency.rs` | Quatro níveis de prioridade WDDM (`SetResidencyPriority`): alvos de render e heaps da placa no alto, staging no baixo. Ligada por padrão (`LARP_RESIDENCY_PRIORITY=0` desliga) |
| Heaps de buffers | `heaps.rs` | Buffers saem do heap mais cheio que tenha espaço, e um heap só volta ao Windows quando esvazia por inteiro (fica um reserva de cada tipo). Por isso aparece "livre nos heaps": 0,5 a 1,7 GB reservados e vazios depois de picos |
| Conta da memória | `hostmem.rs`, `sessionwatch.rs` | Separa a memória por pool, com os nomes em português no log ([9.3](#93-o-session-watch-uma-linha-por-minuto)) |

---

## 7. Cache de pipelines, shaders e o manifesto

- **Tradução.** Cada programa do título é traduzido uma vez e guardado em `<cache>\shaders`.
- **Pipelines.** O driver compila cada pipeline (até ~75 mil), e o blob compilado vai para `<cache>\pipelines`.
  - No início, oito threads (`host pipeline workers: AMD default capped at 8`) recriam os pipelines a partir dos
    blobs (`pipeline blobs: created ... from its blob in ... ms`). Na AMD o limite é 8 porque o compilador do driver
    falha com mais; `LARP_PRELOAD_THREADS` muda o número.
  - Um pipeline sem blob é compilado do zero. Até ele ficar pronto, os draws que o usam são descartados, e a linha
    de quadros mostra `N being made`.
- **O manifesto quente** (`crates/larp-gpu/src/pipeline/manifest.rs`) lista os pipelines de partidas anteriores para
  pré-carregá-los.
  - A identidade dele inclui toda variável `LARP_*` e `VKD3D_*` do ambiente, **exceto as da lista `RUNTIME_ONLY`**.
  - Por isso, **ligar uma variável que não está em `RUNTIME_ONLY` invalida o cache de pipelines**: a próxima partida
    recompila tudo e engasga como se fosse a primeira.
  - Toda chave nova que não muda shaders precisa entrar nessa lista, como `LARP_STREAM_CATEGORIES_ONLY`,
    `LARP_FSR_VERSION`, `LARP_CARD_TIMES` e `LARP_KEPT_MIPS_MB`.
  - `LARP_RESIDENCY_PRIORITY` **não** está na lista.
- **Shaders de substituição.** São versões nossas de programas específicos do título, escolhidas pelo hash.
  - Fonte: `shaders\replace\<hash>.<estágio>.hlsl`, mais `.views` e `.interface`.
  - O `apps/larp/build.rs` compila com o **dxc** (o de `DXC`, senão o do Windows Kits mais novo, senão o do PATH),
    com `-O3`, para `target\shader-replace\*.dxil`.
  - O `larp.exe` procura, nesta ordem: `LARP_SHADER_REPLACE`, depois `shader-replace\` ao lado do exe, depois
    `target\shader-replace`.
  - Um arquivo inválido é recusado com uma linha no log, e a tradução normal fica no lugar dele.
- **Modo seguro** (`--safe` ou `LARP_SAFE_MODE=1`): sem mods e sem geração de quadros, em janela, com pipelines em
  `<cache>\safe-pipelines`, 2000 MB de streaming e 4096 MB de placa.

---

## 8. Upscaler, FSR e as opções gráficas do jogo

### 8.1 Resolução e upscaler

- Com perfil Series S, a saída é **1920x1080**. O upscaler da camada (FSR na AMD) vem ligado por padrão, com
  `upscaler_mode` 0,5, e o título renderiza em **960x544**:
  ```
  FSR: the title's upscaler context made ... max_render=960x544 max_upscale=1920x1080 headers="4.1.1" runs="3.1.6"
  ```
- O título pede **30 fps** (`frame interval: asked by the title interval=33.333ms`). O limite muda pela opção
  `frame_rate` (15, 20, 25, 30, 40, 60) ou `LARP_FRAME_RATE`.

### 8.2 FSR 4 x FSR 3.1

- O carregador FidelityFX (`bin\fsr`) oferece upscaler **4.1.2, 3.1.6 e 2.3.4**, e geração de quadros 3.1.6 (2x).
  Sem escolha, ele pega o **FSR 4.1.2 até numa RX 6650 XT** (RDNA 2), onde a rede neural dele custa muito mais tempo
  da placa.
- Com `LARP_FSR_VERSION=3.1`, a linha `FSR: overriding upscaler version (LARP_FSR_VERSION) selected=3.1.6` aparece, e
  o FSR passa a custar **~0,6 ms por quadro** (medido com `LARP_CARD_TIMES`).
- Numa Radeon RX 9000, o FSR 4 é o nativo. Lá vale desmarcar a caixa.

### 8.3 O `settings.ini` do jogo

O arquivo fica em `<data_dir>\7952987A\settings.ini`. O recomp e o menu F10 leem e escrevem nele.

- **Seções.** `[picture]` tem as opções de imagem e do recomp (resolução, upscaler, FSR, texture_detail...). `[untested]`
  tem as opções gráficas do próprio título, que a camada escreve na memória dele.
- **Valores.** `default` deixa o valor do título. Qualquer outro tem de ser uma das escolhas da tabela em
  `crates/larp-game/src/settings.rs` (por exemplo `low`, `medium`, `high`, `ultra`, `on`, `off`, números).
- **Quando cada opção vale** (o campo `when` da tabela): `Now` vale na hora; `Reset` na próxima recriação do
  renderizador; `Start` só na próxima partida.
- **Como conferir.** No log, uma linha diz quantas opções o arquivo define (`26 of 116 options set: ...`) e outra
  lista o que a camada aplicou e o valor do título (`ours put in: directional_shadow_quality low (the title's medium), ...`).

---

## 9. Logs: como ler

### 9.1 Linhas de início

| Linha (trecho) | O que diz |
|---|---|
| `larp_gpu::host: LarpCity (...): larp build kakuna-v2.3.0` | Build do larp.exe |
| `cache directory resolved cache_dir=...` | Cache em uso |
| `settings: ... N of 116 options set: ...` / `ours put in: ...` | Opções aplicadas |
| `detail: patched site=0x224360a what="world LOD scale" value="0.35 (382 m)"` | O corte de LOD foi aplicado |
| `card memory: streamed textures 1 levels below the title's choice` | Texturas um nível abaixo |
| `alias pool: host memory sharing on (card budget 7378 MB, ...)` | Pool alias compartilhado |
| `residency: WDDM tiered residency priorities (LARP_RESIDENCY_PRIORITY) on=true` | Prioridade de residência |
| `streamed memory: the title's pool budget stays 3977 MB ...` | Pager de streaming ([6.2](#62-o-pager-de-streaming)) |
| `FidelityFX loader ...; upscaler versions 4.1.2, 3.1.6, 2.3.4` / `runs="3.1.6"` | FSR disponível e em uso |
| `host ray tracing: on, the triangles' positions are copied into a pool mb=512` | Ray tracing ligado (tier 1.1) |

### 9.2 A linha de quadros (a cada ~5 s)

```
larp_gpu::host: 25.0 fps, 40.0 ms/frame (2.5 ms preparing: copies 0.1 ms 0.2 MB; 18.0 ms on the GPU; 0.0 ms copying back 0.0 MB),
5890 draws/frame; dropped per frame: 0 without a host pipeline (0 being made), 0 indirect executions; the card about 100% busy
  card memory, the system's count: the card's own in use 5666 MB of a budget of 5669 MB, the PC's shared with the card in use 844 MB of 15162 MB
```

| Campo | Significado |
|---|---|
| `fps`, `ms/frame` | Quadros por segundo e tempo médio por quadro na janela |
| `preparing` | Tempo da thread que submete preparando o trabalho |
| `ms on the GPU` | **Quanto a thread esperou pela placa.** Alto = gargalo na GPU |
| `draws/frame` | Draws por quadro; acima de ~2000 é mundo aberto, abaixo de 500 é menu ou carregamento |
| `without a host pipeline (N being made)` | Draws descartados por pipeline ainda sendo compilado (engasgos da primeira vez) |
| `the card about X% busy` | Ocupação da placa |
| `card memory, the system's count` | Memória da placa em uso x orçamento do Windows. **Em uso acima do orçamento = paginação** |

### 9.3 O session watch (uma linha por minuto)

```
session watch (LARP_SESSION_WATCH=0 for none): minute 20: in the world 30.0 fps with 0.0 ms a frame waiting for the GPU
(the run's best minute: 30.0 fps with 0.0 ms); MB and counts now, with the change since the last line: the card's own
in use 5993 (+2), its budget 5658, the PC's shared with the card in use 895, on the card in no pool 1115, the layer's
pools on the card 4878 (+2), partes de geometria 824, objetos de textura 798, texturas streaming 712, cópias de memória
698, pool alias compart. 506, ray tracing 487, heap gráfico alim. 174, bind scratch/tabelas 132, free in the layer's
heaps on the card 543, free in the streamed textures' heaps 407, ...
```

| Campo | O que é |
|---|---|
| `the card's own in use` / `its budget` | Memória da placa em uso pelo processo / orçamento do Windows |
| `on the card in no pool` | Runtime, driver, swap chain, pipelines e heaps de descritores (~1,1 GB) |
| `partes de geometria` | Buffers de geometria |
| `objetos de textura` | Texturas que não são de streaming |
| `texturas streaming` | Níveis de textura do pager |
| `cópias de memória` | Cópias na placa da memória do título |
| `pool alias compart.` | O pool alias compartilhado (alvos de render) |
| `ray tracing` | Estruturas de aceleração (BVH) e o pool de posições |
| `free in the layer's heaps` | Espaço reservado e vazio nos heaps ([6.3](#63-outras-peças)) |

Quando a espera pela GPU de um minuto passa de várias vezes a do melhor minuto, sai um aviso dizendo o que mudou.

### 9.4 Tempos da placa (`LARP_CARD_TIMES`)

Com a caixa "Medir no log o tempo da placa por etapa" ligada, cada linha de quadros vem acompanhada de:

- **`the card's time by what ran`**: ms por quadro na fila gráfica e na de compute.
  - Lista os tipos de trabalho mais pesados, cada um como `nome ms (trechos por quadro, maior trecho em ms)`.
  - Os itens `between lists` são tempo sem trabalho nosso na fila: submissão ainda não enviada, à espera da fila de
    cópia, e assim por diante.
- **`the card's time by render phase`**: ms por quadro por **fase de render do título**. Os nomes das fases ficam em
  `crates/larp-game/src/hooks.rs`.

| ID | Fase | ID | Fase |
|---|---|---|---|
| 1 | lighting (inclui as sombras de ray tracing) | 36 | sky and environment prepass |
| 11 | scene, water | 46 / 47 | ray-traced local / directional shadows (não aparecem separadas) |
| 15 | scene, post effects | 65 | g-buffer, depth prepass |
| 17 | water surface | 67 | g-buffer, opaque |
| 18 | reflection map | 70 / 69 | g-buffer, lod / batch lod |
| 21 | paraboloid shadows | 74 | g-buffer, decals |
| 23–26 | cascade shadows 0–3 | 76 / 77 | g-buffer, trees / grass |
| 30 | hud | 78 | g-buffer, ray-tracing structures |

### 9.5 Scripts de análise (`tools\kakuna`)

Os dois scripts são para o PowerShell 5.1 do Windows:

```powershell
# Resumo: cabeçalho, FSR, minuto a minuto (fps, espera pela GPU, VRAM x orçamento, livre nos heaps),
# média de fps no mundo e, com LARP_CARD_TIMES, as fases e os trabalhos mais pesados
.\tools\kakuna\resumo-log.ps1 -Log "C:\Games\KakunaRecomp\logs\20261217-124907-jogo.log"

# Fases de render nos momentos no limite de 30 fps x abaixo de 28 fps: mostra o que cresce nas cenas pesadas
.\tools\kakuna\fases-por-cena.ps1 -Log "C:\Games\KakunaRecomp\logs\20261217-124907-jogo.log"
```

### 9.6 Códigos de saída e travamentos da placa

| Código | Hex | O que é | O que fazer |
|---|---|---|---|
| `-2005270523` | `0x887A0005` | DEVICE_REMOVED: a placa travou ou o driver reiniciou | Feche outros programas, ligue o DRED e mande o log |
| (no log) | `0x887A0006` | DEVICE_HUNG: o Windows reiniciou a placa depois de um quadro de mais de 2 s (TDR) | Libere VRAM; veja o TdrDelay abaixo |
| `-2147483645` | `0x80000003` | Checagem do próprio jogo. Em `+0x2279daa` foi vista com um orçamento de streaming baixo demais (2048 MB no total do pool) | Use "2,5 GB só nas categorias" ou "A do jogo" |
| `-805306369` | `0xCFFFFFFF` | O Windows encerrou o processo como travado (AppHang) | Veja o fim do log |

- **TDR.** O Windows reinicia a placa quando um quadro passa de `TdrDelay`, que por padrão é 2 s. Com a VRAM muito
  acima do orçamento, a paginação pode levar um quadro a isso, e o log diz `device removal with a short GPU timeout
  (TdrDelay)`.
  - `larp.exe tdr` mostra o valor atual.
  - `larp.exe tdr --delay 10`, num terminal **como administrador**, aumenta para 10 s. Vale depois de reiniciar o
    Windows. Com isso, um travamento longo congela o jogo alguns segundos em vez de fechá-lo.
- **DRED.** Com `LARP_D3D12_DRED=1`, a remoção da placa vem com o comando em que cada lista parou e o endereço da
  falha.

---

## 10. Desempenho: medições e lições

PC de teste: Ryzen 7 7800X3D, 32 GB, **Radeon RX 6650 XT 8 GB**, Windows 11, perfil Series S, 1080p (960x544 + FSR).

### 10.1 Resultados por versão (mundo aberto, mesmas opções do launcher)

| Partida | Memória de streaming | FSR | fps médio | fps mínimo | Espera pela GPU | VRAM em uso / orçamento |
|---|---|---|---|---|---|---|
| 2.3.0 | 2,5 GB só nas categorias | 4.1.2 | 22,8 | 16,5 | 22,8 ms | 6,4–7,4 / 5,55 GB |
| **2.3.1** | 2,5 GB só nas categorias | **3.1.6** | **28,9** | **23,7** | 7,4 ms | 5,7–6,4 / 5,67 GB |

Antes da 2.3, com 3000 MB no total do pool, a média relatada foi de ~20 fps, e a espera pela GPU de 20 a 34 ms
quando a VRAM passava do orçamento. Na 2.3.1, o jogo passou boa parte do tempo no limite de 30 fps.

### 10.2 Onde vai o tempo da placa (2.3.1, `LARP_CARD_TIMES`)

| Fase | No limite (30 fps) | Cenas pesadas (<28 fps) |
|---|---|---|
| lighting | 10,6 ms | **18,1 ms** |
| scene, water | 3,6 ms | 5,2 ms |
| g-buffer, opaque | 1,2 ms | 2,6 ms |
| scene, post effects | 2,3 ms | 2,4 ms |
| g-buffer, ray-tracing structures | 1,5 ms | 2,0 ms |
| **Soma das fases** | **27,9 ms** | **42,7 ms** |

Metade do que as cenas pesadas somam vem da fase de **iluminação**, onde rodam as sombras de ray tracing. O FSR 3.1
custa 0,6 ms.

### 10.3 Lições

- **O fps acompanha a VRAM acima do orçamento.** Na mesma sessão, 6,4 GB em uso deram 21–26 fps, e um pico para
  7,4 GB (geometria +372 MB, ray tracing +418 MB) deu 20 fps. O que mais ajuda é fechar o que usa a placa: navegador,
  Discord, a interface do Steam, o Instant Replay e o overlay da AMD.
- **Não baixe o total do pool de streaming.** O automático (2459 MB) e o de 3000 MB recusam cargas e quebram itens,
  máscaras e interiores. Use o de categorias.
- **FSR 3.1 numa RDNA 2/3**: foi o maior ganho isolado, de 22,8 para 28,9 fps de média.
- **Tentativas que não deram certo:**
  - **"Iluminação leve"** (iluminação, GI, sombras RT dinâmicas, SSRO, subsurface e sombras suaves no mínimo):
    ficou feia, a fase de iluminação **não** ficou mais barata (16,9 ms), e a placa travou aos 7 minutos com a VRAM
    1,9 GB acima do orçamento. Foi revertida e não deve ser repetida.
  - **Prioridade de residência no larp-amd** (benchmark de 7/12): 26,6 → 16,7 fps. Na Mix ela está ligada por
    padrão, porque o LarpCity mediu que a parte do pool alias salva placas de 8 GB. Testar desligada exige pô-la em
    `RUNTIME_ONLY` antes, para não invalidar o cache.
  - **vodka-rdna e VIctory Bogdy v2.5**: ~16–20 fps no mesmo PC, com 7,6–8,0 GB em uso contra ~5,5 GB de orçamento.
    Deles veio só a ideia do streaming por categorias (originalmente do fork do jaxe).
- **Próximas ideias:**
  - devolver os heaps meio vazios quando a placa passa do orçamento (fragmentação de 0,5 a 1,7 GB);
  - investigar a fase de água (3,6–5,2 ms, com as opções de água já no mínimo);
  - aumentar o TdrDelay como rede de segurança.

---

## 11. Compilar e publicar

### 11.1 Requisitos

| Ferramenta | Versão / origem |
|---|---|
| Rust | `1.98.1`, alvo `x86_64-pc-windows-msvc` (`rust-toolchain.toml`) |
| Visual Studio Build Tools | MSVC e Windows SDK (linker) |
| dxc | O do Windows Kits mais novo (ex.: `10.0.26100`) ou o apontado por `DXC` |
| Launcher | `csc.exe` do .NET Framework 4.x, que vem com o Windows |
| Release | `tar.exe` do Windows e `gh` (GitHub CLI) autenticado |

### 11.2 Comandos

**Testes do pager e do manifesto:**

```bash
cargo test --release -p larp-gpu --lib -- pager:: pipeline::manifest::
```

**larp.exe com a identificação da build.** A build vai para `target\release\larp.exe` e compila os shaders de
substituição em `target\shader-replace`. Não compile com o jogo aberto.

```bash
LARP_COMMIT=<hash de 12> LARP_BUILD=kakuna-vX.Y.Z cargo build --release -p larp
```

**Launcher:**

```bat
launcher\build.cmd
```

**Pacote do release.** Use `-Clancy <checkout do clancy-larp compilado>`, ou `-ClancyFrom` com o stage de um release
anterior, como abaixo:

```powershell
launcher\Make-Release.ps1 -Tag vX.Y.Z `
  -Agility <pasta com D3D12Core.dll> `
  -Fsr <pasta com amd_fidelityfx_*.dll> `
  -ClancyFrom <stage de um release anterior> `
  -Out <pasta de saída>
```

**Publicação:**

```bash
git push origin main
gh release create vX.Y.Z <saída>\KakunaRecomp.zip --target main --title "..." --notes-file notas.md --latest
```

O `Make-Release.ps1` monta `stage-<tag>\`, grava `version.txt`, `LEIA-ME.txt`, `LICENSE.txt`, `LICENSE-clancy.txt`,
`CREDITS.md` e `bin\clancy\SOURCE.txt`, e compacta com o `tar.exe` (o `Compress-Archive` grava barras invertidas nos
caminhos do zip). O zip tem ~103 MB e **nenhum arquivo do jogo**.

A **tag precisa mudar a cada release**: o botão Atualizar compara a tag com o `version.txt`.

---

## 12. Referência de variáveis de ambiente

As que o launcher usa estão em [4.3](#43-o-que-cada-opção-vira). Outras úteis para diagnóstico:

| Variável | Padrão | Efeito |
|---|---|---|
| `LARP_GAME_DIR` / `LARP_DATA_DIR` / `LARP_CACHE_DIR` | — | Pasta do jogo, dos saves e do cache |
| `LARP_SESSION_WATCH` | ligado | `0` desliga a linha por minuto |
| `LARP_CARD_TIMES` | desligado | Tempos da placa por tipo e por fase |
| `LARP_D3D12_DRED` | desligado | Dados de remoção da placa (custa um pouco de fps) |
| `LARP_D3D12_DEBUG` | desligado | Camada de depuração do D3D12 (`d3d12SDKLayers.dll`) |
| `LARP_FSR_VERSION` | (escolha do carregador) | Versão do FSR (`3.1`, `4.1`...) |
| `LARP_UPSCALER` / `LARP_UPSCALER_SCALE` | DLSS onde houver, senão FSR / `performance` (0,5) | Upscaler (`off`, `dlss`, `fsr`, `dittosr`) e escala de render |
| `LARP_RESOLUTION` / `LARP_FRAME_RATE` | os do título (1080p e 30 no Series S) | Resolução de saída e limite de fps |
| `LARP_RESIDENCY_PRIORITY` / `LARP_RESIDENCY_ALIAS_POOL` | ligadas | Prioridades de residência ([6.3](#63-outras-peças)); **invalidam o cache se mudadas** |
| `LARP_ALIAS_SHARE` | automático (<10 GB) | Pool alias compartilhado |
| `LARP_RT_POSITIONS_MB` | 512 | Pool de posições do ray tracing |
| `LARP_SAFE_MODE` / `LARP_SAFE_STRICT` | — | Modo seguro (e sem upscaler nem shaders de substituição) |
| `LARP_SHADER_REPLACE` | (procura) | Pasta dos shaders de substituição; `0` desliga |
| `LARP_PRELOAD_THREADS` | 8 na AMD | Threads que criam pipelines |
| `KAKUNA_RELEASES_API` | GitHub | Endereço que o launcher consulta para atualizar (testes) |

A lista completa, com valores e detalhes, está em [environment-variables.md](environment-variables.md).

---

## 13. Histórico de versões

| Versão | Data | O que mudou |
|---|---|---|
| 2.0.0 | 10/12/2026 | Base trocada para a fusão LarpCity v1.3.1 AMD + larp-amd + LOD; launcher com Atualizar |
| 2.1.0 | 15/12/2026 | Launcher escolhe Kakuna Mix ou Clancy seco (v1.8.6), cada um com saves e cache próprios |
| 2.2.0 | 16/12/2026 | Mix na LarpCity v1.4 AMD; perfil gráfico Desempenho |
| 2.2.1 | 16/12/2026 | Opção Memória de streaming (padrão "A do jogo", 4000 MB); Desempenho com sombras de ray tracing e BVH baixas |
| 2.3.0 | 17/12/2026 | `LARP_STREAM_CATEGORIES_ONLY` e a opção "2,5 GB só nas categorias" |
| 2.3.1 | 17/12/2026 | FSR 3.1 no lugar do FSR 4 e "2,5 GB só nas categorias" como padrão; medição de tempos da placa no log; 28,9 fps de média numa RX 6650 XT |
