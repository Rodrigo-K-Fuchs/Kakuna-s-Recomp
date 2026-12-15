# Kakuna's Recomp

Roda a **sua própria cópia** de um jogo de Xbox Series no PC com Windows, nativamente, a partir
dos arquivos que você mesmo fornece. Vem com um **launcher**: você escolhe a pasta do jogo, ajusta
algumas opções e clica em **Jogar**. O botão **Atualizar** baixa sozinho a versão mais recente
deste repositório.

**[Baixar o Kakuna's Recomp (última Release)](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest)**

A partir da versão 2.0 o Kakuna's Recomp é baseado no **[LarpCity](https://github.com/larpcity/larp)**
(linha AMD, `release/amd-v1.3.1`), com correções de RDNA 2 e de memória trazidas do
[larp-amd](https://github.com/iceboerg00/larp-amd) e os ajustes próprios do Kakuna (corte de LOD e
gatilhos leves). É ajustado para placas de vídeo de **8 GB** com o perfil do **Xbox Series S**.
Os créditos de cada parte estão em [CREDITS.md](CREDITS.md).

Desde a versão 2.1 o launcher traz **dois recompiladores**, escolhidos em **Qual usar**:

- **Kakuna Mix**: a fusão acima, com as opções do launcher e dois consertos do
  [Clancy](https://github.com/ka1qux/clancy-larp) para a placa não parar quando o mundo carrega.
- **Clancy seco**: o [Clancy](https://github.com/ka1qux/clancy-larp) (v1.8.6) como ele vem,
  compilado sem nenhuma mudança a partir do código dele, sem os ajustes do Kakuna.

Cada um guarda os seus saves e o seu cache em pastas próprias.

> **Este repositório não contém arquivos, código ou recursos do jogo, e nunca vai conter.**
> Você precisa da sua própria cópia do jogo. O projeto não tem ligação nem aprovação do
> desenvolvedor ou da distribuidora do jogo.

---

## Desempenho

Medido num PC: Windows 11, Ryzen 7 7800X3D, 32 GB de RAM, **Radeon RX 6650 XT 8 GB**, perfil
**Series S**, corte de LOD ligado, streaming automático.

- **~30 fps** (o limite do jogo) andando pela cidade, na primeira hora e meia de jogo.
- Em sessões muito longas a memória de vídeo pode passar do orçamento do Windows e o fps cair
  para ~20. A versão 2.0 traz a correção do LarpCity para isso (o bloco de memória dos alvos de
  renderização fica com prioridade alta e o Windows não o tira mais da placa); ainda em teste.
- Feche navegadores e outros programas que usam a placa de vídeo enquanto joga.

## O que baixar

| O quê | Precisa? | De onde |
|---|---|---|
| **Kakuna's Recomp** (`KakunaRecomp.zip`) | **Sim** | [Releases](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest), em *Assets*. Já traz o recompilador (`bin\larp.exe`), o runtime D3D12 (Agility SDK) e as DLLs do FSR da AMD |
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

1. Baixe o `KakunaRecomp.zip` da página de Releases e extraia numa pasta própria
   (ex.: `C:\Games\KakunaRecomp`). Não extraia dentro da pasta do jogo.
2. Instale o Visual C++ Redistributable x64, se ainda não tiver.
3. Abra o `KakunaLauncher.exe` e escolha o recompilador em **Qual usar** (Kakuna Mix ou Clancy seco).
4. Em **Pasta do jogo**, escolha a pasta com a sua cópia do jogo. O executável costuma ser achado
   sozinho; se não, escolha-o em **Executável do jogo**.
5. Clique em **Jogar**. A primeira vez demora mais: os shaders são traduzidos e guardados no cache.

Dentro do jogo, **F10** abre o menu do recompilador (FSR, geração de quadros, teclado e mouse,
FOV, qualidade de textura e mais) e **F9** mostra o painel de desempenho.

## Atualizar

Clique em **Atualizar** no launcher. Ele pergunta ao GitHub qual é a última Release, baixa o
`KakunaRecomp.zip`, fecha, copia os arquivos novos por cima e abre de novo. As suas configurações
(`launcher.ini`), os saves, o cache e os logs ficam como estão. Ao abrir, o launcher também avisa
quando tem uma versão nova.

Para um atalho que atualiza sem perguntar: `KakunaLauncher.exe --atualizar`. Para abrir o jogo
direto com as configurações salvas: `KakunaLauncher.exe --jogar`.

## Opções do launcher

| Opção | O que faz |
|---|---|
| Qual usar | **Kakuna Mix** (`bin\larp.exe`) ou **Clancy seco** (`bin\clancy\clancy.exe`). As opções abaixo do perfil valem só para o Kakuna Mix |
| Pasta dos saves / do cache | Uma de cada para cada recompilador (o launcher lembra as duas) |
| Perfil do console | **Series S** para placas de 8 GB; **Series X** para 12 GB ou mais |
| Corte de LOD | Objetos distantes com menos detalhe: mais fps (`LARP_LOD_SCALE=0.35`, `LARP_SMALL_CULL=2.5`, `LARP_VEHICLE_LOD_BIAS=0.5`) |
| Gatilhos leves | Os gatilhos contam como apertados até o fim a 60% do curso (`LARP_TRIGGER_FULL=0.6`) |
| Gravar log | Grava a saída do recompilador na pasta `logs`, para enviar em caso de problema |
| Diagnóstico de travamento da placa | Liga o DRED (`LARP_D3D12_DRED=1`): o log diz onde a placa parou se ela travar. Custa um pouco de fps |

Não abaixe o orçamento de streaming (`--stream-budget`) abaixo do automático: o jogo fica sem
memória para carregar o mundo e pode parar (`0x80000003` em `+0x2279daa`). Para economizar
memória de vídeo, baixe a qualidade de textura no F10.

## Problemas comuns

| Código de saída | O que é | O que fazer |
|---|---|---|
| `-2005270523` (`0x887A0005`) | A placa de vídeo travou ou o driver reiniciou | Feche outros programas, baixe a textura no F10, ligue o diagnóstico (DRED) e mande o log |
| `-2147483645` (`0x80000003`) | O jogo parou numa checagem própria | Veja o fim do log; em `+0x2279daa` é falta de memória de streaming |

Mais detalhes em [docs/troubleshooting-and-crashes.md](docs/troubleshooting-and-crashes.md)
(do LarpCity, em inglês).

## Compilar a partir do código

Precisa de Rust (o `rust-toolchain.toml` escolhe a versão), Visual Studio Build Tools com
"Desenvolvimento para desktop com C++" e o Windows SDK (o `dxc` dele compila os shaders
substitutos):

```powershell
cargo build --release -p larp
```

O launcher compila com `launcher\build.cmd`. A documentação original do LarpCity está em
[docs/larpcity-README.md](docs/larpcity-README.md) e na pasta [docs](docs).

## Licença

GPL-3.0-or-later, como o LarpCity, o VIctory e todos os forks de que este projeto vem.
Veja [LICENSE](LICENSE) e [CREDITS.md](CREDITS.md).
