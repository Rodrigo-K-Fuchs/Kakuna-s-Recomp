# Kakuna's Recomp

Roda a **sua própria cópia** de um jogo de Xbox Series no PC com Windows, nativamente, a partir
dos arquivos que você mesmo fornece. Vem com um **launcher**: você escolhe a pasta do jogo, ajusta
algumas opções e clica em **Jogar**. O botão **Atualizar** baixa sozinho a versão mais recente
deste repositório.

**[Baixar o Kakuna's Recomp (última Release)](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest)**

A partir da versão **3.7** o Kakuna's Recomp é baseado no **[Clancy](https://github.com/ka1qux/clancy-larp)**
(v1.10.0), com ajustes do Kakuna para placas de vídeo de **8 GB**. A versão anterior, a **2.3.1** (base
[LarpCity](https://github.com/larpcity/larp)), continua no launcher como reserva. Os créditos de cada parte
estão em [CREDITS.md](CREDITS.md).

> **Este repositório não contém arquivos, código ou recursos do jogo, e nunca vai conter.**
> Você precisa da sua própria cópia do jogo. O projeto não tem ligação nem aprovação do
> desenvolvedor ou da distribuidora do jogo.

---

## O que tem na 3.7

O launcher traz **duas versões**, escolhidas em **Qual usar**:

- **Kakuna Mix 3.7** (recomendada, `bin\mix\clancy.exe`): o Clancy 1.10.0 com quatro ajustes do Kakuna,
  cada um uma opção que o launcher liga ou desliga:
  - **Preservar texturas pequenas ao liberar espaço do cache** (`CLANCY_KAKUNA_MIPS=1`, ligado): quando a
    memória de vídeo aperta, o Clancy libera primeiro as cópias de textura grandes (acima de 256 KiB) em vez
    das pequenas, que voltariam logo.
  - **Evitar consultas repetidas a blocos de memória ociosos** (`CLANCY_KAKUNA_SPARSE=1`, ligado): cada bloco
    tem um prazo para a próxima consulta em vez de ser consultado de novo a cada quadro.
  - **Gatilhos leves** (`CLANCY_KAKUNA_TRIGGERS=1`, desligado): os gatilhos contam como apertados até o fim
    a 60% do curso.
  - O log da partida mostra o intervalo total de cada quadro, para comparar partidas.
  - E duas opções do próprio Clancy para placas de até 8 GB, ligadas: buffers em blocos menores
    (`CLANCY_SMALL_HEAPS=1`) e texturas em blocos de até 16 MiB (`CLANCY_TEXHEAP_MB=16`).
- **Kakuna Mix 2.3.1** (`bin\larp.exe`): a versão anterior, igual à Release 2.3.1. Use se a 3.7 não rodar bem
  no seu PC.

As duas usam **a mesma pasta de saves** (o progresso e as configurações do F10 valem nas duas); cada uma
tem o seu cache de shaders.

E o **mod menu [Kerosene](https://github.com/ACDevkit/Kerosene)**, desligado por padrão: veja
[Mod menu](#mod-menu) abaixo.

## Desempenho

Medido num PC: Windows 11, Ryzen 7 7800X3D, 32 GB de RAM, **Radeon RX 6650 XT 8 GB**, perfil **Series S**,
perfil gráfico Desempenho. O jogo renderiza em 960x544 e o FSR leva a 1080p. O jogo se limita a **30 fps**.

| Versão (mesmo PC, mundo aberto, partidas diferentes) | fps médio | fps mínimo |
|---|---|---|
| 2.3.1 | 28,9 | 23,7 |
| **3.7** | **28,3** | 17,6 |

Na média as duas ficam perto do limite de 30 fps; quem testou achou a 3.7 bem mais fluida para jogar.

- O fps cai quando a memória de vídeo em uso passa do orçamento que o Windows dá ao jogo (~5,5 GB numa
  placa de 8 GB). **Feche antes de jogar** o que usa a placa: navegadores, Discord, a interface do
  Steam, o Instant Replay e o overlay da AMD.
- Depois de mais ou menos **1 hora** de jogo o fps pode cair (de 28 para 19-20) em todas as versões.
  Fechar e abrir o jogo de novo resolve.

## O que baixar

| O quê | Precisa? | De onde |
|---|---|---|
| **Kakuna's Recomp** (`KakunaRecomp.zip`) | **Sim** | [Releases](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest), em *Assets*. Já traz as duas versões, o runtime D3D12 (Agility SDK), as DLLs do FSR da AMD e o mod menu |
| **Microsoft Visual C++ Redistributable x64** | **Sim**, se ainda não tiver | https://aka.ms/vs/17/release/vc_redist.x64.exe |
| Driver de vídeo atualizado | Recomendado | Site da AMD, NVIDIA ou Intel |
| Os arquivos do jogo | **Sim** (a sua cópia) | Não se baixa: é a sua própria cópia |

Não precisa instalar Rust, Python nem .NET: o launcher usa o que já vem no Windows.
Para jogar não precisa de internet; só para atualizar.

## Requisitos do PC

| | Mínimo | Testado |
|---|---|---|
| Sistema | Windows 10 ou 11, 64 bits | Windows 11 Pro |
| Processador | x64 com AVX2 | Ryzen 7 7800X3D |
| Placa de vídeo | DirectX 12 com Shader Model 6.6 e mesh shaders, **8 GB** de VRAM | Radeon RX 6650 XT 8 GB |
| Memória RAM | **16 GB** (32 GB recomendado) | 32 GB |
| Arquivo de paginação | 16 GB ou mais, ou "gerenciado pelo sistema" | |
| Disco | O tamanho do jogo + uns 10 GB para o cache, de preferência num SSD | NVMe |

## Passo a passo

### Já tem a 2.x instalada

Abra o launcher e clique em **Atualizar**. Ele baixa a 3.7, copia por cima e abre de novo, já com a
**Kakuna Mix 3.7** escolhida. Os saves continuam na mesma pasta. A primeira partida na 3.7 demora mais:
o cache de shaders dela é novo.

### Instalação nova

1. Abra a página da **[última Release](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest)**
   e, em **Assets**, baixe o **`KakunaRecomp.zip`**. Não baixe os "Source code": são só o código.
2. Instale o **[Visual C++ Redistributable x64](https://aka.ms/vs/17/release/vc_redist.x64.exe)**
   (se o Windows disser que já está instalado, tudo certo).
3. Clique com o botão direito no `KakunaRecomp.zip` > **Extrair tudo...** e extraia numa pasta própria,
   por exemplo `C:\Games\KakunaRecomp`. **Não** extraia dentro da pasta do jogo; evite a área de trabalho,
   Downloads e pastas do OneDrive.

   ```
   KakunaRecomp\
     KakunaLauncher.exe       <- é este que você abre
     nvidia-shader-heap.cmd   (só placas NVIDIA, veja abaixo)
     bin\                     (as duas versões e o mod menu; não mexa)
     LEIA-ME.txt, LICENSE.txt, CREDITS.md, version.txt
   ```

4. **Só placas NVIDIA (GeForce):** clique com o botão direito em **`nvidia-shader-heap.cmd`** >
   **Executar como administrador**, uma vez. Ele aumenta para 2048 MB o espaço de shaders do driver só para o
   `clancy.exe`; sem isso o jogo pode fechar depois de um tempo com "Device Lost" (`0x887A0005`). Placas AMD e
   Intel pulam este passo.
5. Abra o `KakunaLauncher.exe`. Como o programa não é assinado, na primeira vez o Windows pode mostrar
   **"O Windows protegeu o computador"**: clique em **Mais informações** > **Executar assim mesmo**.

### Configurar e jogar

1. **Qual usar**: **Kakuna Mix 3.7** (recomendado).
2. **Pasta do jogo**: clique em **Procurar...** e escolha a pasta da sua cópia do jogo. O **Executável do
   jogo** costuma ser preenchido sozinho.
3. **Pastas dos saves e do cache**: pode deixar como estão (ficam em `%LOCALAPPDATA%\KakunaRecomp`).
4. **Perfil do console**: **Series S** para placas de 8 GB; **Series X** só com 12 GB ou mais.
5. Deixe **Gravar log** ligado: se algo der errado, o log é o que mostra o motivo.
6. Clique em **Jogar**. **A primeira vez demora** (alguns minutos, às vezes com a tela parada ou engasgos):
   os shaders estão sendo traduzidos e guardados no cache. Não feche.
7. Dentro do jogo: **F10** abre o menu do recompilador (FSR, teclado e mouse, gráficos e mais), **F9** mostra
   o fps. Controle de Xbox funciona direto.

## Mod menu

O **[Kerosene](https://github.com/ACDevkit/Kerosene)** (v0.11.1, licença MIT, compilado a partir do código
dele) vem junto, **desligado**. Para usar, marque **Mod menu Kerosene** no launcher antes de clicar em
**Jogar**; desmarque para jogar sem ele. Vale para as duas versões.

- No jogo: **F4** abre o menu; no controle, **RB + Esquerda** (no direcional).
- Outras teclas dele: F3 (modo limpo), F1 (fantasma), F11 (noclip), F12 (primeira pessoa). Ele escolhe
  teclas que não são as do recompilador (F5 a F10).
- O menu fica em português. As configurações dele ficam em `bin\mods\Kerosene\settings.ini`; uma
  atualização do launcher não as troca.
- O launcher liga e desliga o menu trocando o nome de dois arquivos em `bin\mods`
  (`ViceHook.dll` e `Kerosene.asi`, e com `.off` no fim quando desligado). Nada muda nos saves nem no cache.

**Cuidados:** use com saves de que você tem cópia. O Kerosene avisa que a opção *Wear Their Look* pode
estragar um save (issue #149 dele), e houve relatos de travamento da placa numa RX 9070 XT (issue #33). Se o
jogo travar com o menu ligado, desligue-o e veja se volta ao normal. Na Kakuna Mix 2.3.1 o menu foi testado
em jogo; na 3.7 o Clancy carrega os mesmos arquivos da mesma forma.

## Atualizar

Clique em **Atualizar** no launcher. Ele pergunta ao GitHub qual é a última Release, baixa o
`KakunaRecomp.zip`, fecha, copia os arquivos novos por cima e abre de novo. As suas configurações
(`launcher.ini`), os saves, o cache, os logs e as configurações do mod menu ficam como estão. Ao abrir, o
launcher também avisa quando tem uma versão nova.

Para um atalho que atualiza sem perguntar: `KakunaLauncher.exe --atualizar`. Para abrir o jogo
direto com as configurações salvas: `KakunaLauncher.exe --jogar`.

## Opções do launcher

| Opção | O que faz |
|---|---|
| Qual usar | **Kakuna Mix 3.7** (`bin\mix\clancy.exe`) ou **Kakuna Mix 2.3.1** (`bin\larp.exe`) |
| Pasta dos saves | A mesma nas duas versões |
| Pasta do cache | Uma para cada versão (o launcher lembra as duas) |
| Perfil do console | **Series S** para placas de 8 GB; **Series X** para 12 GB ou mais |
| Perfil gráfico | **Desempenho** (padrão) grava no `settings.ini` do jogo, a cada Jogar, texturas um nível abaixo, sombras do sol baixas, ray tracing baixo e efeitos de água e volumétricos baixos; **Manual** deixa o que você escolher no F10 |
| Mod menu Kerosene | Liga o mod menu nesta partida (veja acima) |
| Gravar log | Grava a saída do recompilador na pasta `logs`, para enviar em caso de problema |
| Diagnóstico de travamento da placa | Liga o DRED (`CLANCY_D3D12_DRED=1` / `LARP_D3D12_DRED=1`): o log diz onde a placa parou se ela travar. Custa um pouco de fps |
| Medir no log o tempo da placa por etapa | Para análise de fps (`CLANCY_CARD_TIMES=1` / `LARP_CARD_TIMES=1`) |

Só na 3.7:

| Opção | Padrão | O que faz |
|---|---|---|
| Reservar a memória de vídeo do jogo com o Windows | Ligado | O Clancy pede ao Windows para manter a memória de vídeo do jogo (placas de até 10 GB). Desligado: `CLANCY_VRAM_RESERVE=0` |
| Blocos menores para buffers | Ligado | `CLANCY_SMALL_HEAPS=1` |
| Texturas em blocos de até 16 MiB | Ligado | `CLANCY_TEXHEAP_MB=16` |
| Preservar texturas pequenas | Ligado | `CLANCY_KAKUNA_MIPS=1` |
| Evitar consultas repetidas a blocos ociosos | Ligado | `CLANCY_KAKUNA_SPARSE=1` |
| Gatilhos leves | Desligado | `CLANCY_KAKUNA_TRIGGERS=1` |
| FSR 3.1 em vez do FSR 4 | Desligado | `CLANCY_FSR_VERSION=3.1` |
| Agrupar barreiras de GPU (experimental) | Desligado | `CLANCY_BARRIER_BATCH=1` |

Só na 2.3.1 (como na Release 2.3.1): **Memória de streaming** (padrão: 2,5 GB só nas categorias),
**Corte de LOD**, **Gatilhos leves** e **FSR 3.1 em vez do FSR 4**, todos ligados.

## Problemas comuns

| Código de saída | O que é | O que fazer |
|---|---|---|
| `-2005270523` (`0x887A0005`) | A placa de vídeo travou ou o driver reiniciou | Feche outros programas, baixe a textura no F10, ligue o diagnóstico (DRED) e mande o log. Em placa NVIDIA, rode o `nvidia-shader-heap.cmd` |
| `-2147483645` (`0x80000003`) | O jogo parou numa checagem própria | Veja o fim do log |

- O log de cada partida fica na pasta **`logs`**, ao lado do `KakunaLauncher.exe`. Mande o mais recente para
  quem estiver ajudando.
- Se a 3.7 não rodar bem, tente a **Kakuna Mix 2.3.1** em **Qual usar**.
- Mais detalhes (do Clancy, em inglês): [docs/troubleshooting-and-crashes.md](docs/troubleshooting-and-crashes.md).

## Compilar a partir do código

Este repositório é o código do Clancy 1.10.0 com as mudanças do Kakuna (a diferença está em
[kakuna/kakuna-37.patch](kakuna/kakuna-37.patch)). Precisa de Rust (o `rust-toolchain.toml` escolhe a versão),
Visual Studio Build Tools com "Desenvolvimento para desktop com C++" e o Windows SDK:

```powershell
$env:CLANCY_COMMIT = '3caa935-kakuna37'; $env:CLANCY_RELEASE_VERSION = '1.10.0-kakuna-alpha.3.7'; cargo build --release -p clancy
```

O `clancy.exe` da Release 3.7.0 é o compilado assim e testado em jogo; por isso ele se apresenta no log como
`1.10.0-kakuna-alpha.3.7`, o nome do teste.

O launcher compila com `kakuna\launcher\build.cmd`, e o pacote sai do `kakuna\Make-Release.ps1`. A Kakuna Mix
2.3.1 é a tag [v2.3.1](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/tree/v2.3.1). A documentação
original do Clancy está em [README-clancy.md](README-clancy.md),
[README-clancy.pt-BR.md](README-clancy.pt-BR.md) e na pasta [docs](docs).

## Licença

GPL-3.0-or-later, como o Clancy e todos os projetos de que ele vem. Veja [LICENSE](LICENSE), [NOTICE](NOTICE)
e [CREDITS.md](CREDITS.md). O Kerosene, o ViceHook e o MinHook têm as licenças deles (MIT e BSD), que vão
junto no pacote em `bin\mods\Kerosene\licenses`.
