# Kakuna's Recomp

Roda a **sua própria cópia** de um jogo de Xbox Series no PC com Windows, nativamente, a partir
dos arquivos que você mesmo fornece. Vem com um **launcher**: você escolhe a pasta do jogo, ajusta
algumas opções e clica em **Jogar**. O botão **Atualizar** baixa sozinho a versão mais recente
deste repositório.

**[Baixar o Kakuna's Recomp (última Release)](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest)**

A partir da versão 2.0 o Kakuna's Recomp é baseado no **[LarpCity](https://github.com/larpcity/larp)**;
desde a 2.2, na linha AMD da **v1.4** (`release/1.4.0-amd`), com correções de RDNA 2 e de memória trazidas do
[larp-amd](https://github.com/iceboerg00/larp-amd) e os ajustes próprios do Kakuna (corte de LOD e
gatilhos leves). É ajustado para placas de vídeo de **8 GB** com o perfil do **Xbox Series S**.
Os créditos de cada parte estão em [CREDITS.md](CREDITS.md).

Desde a versão 2.1 o launcher traz **dois recompiladores**, escolhidos em **Qual usar**:

- **Kakuna Mix**: a fusão acima, com as opções do launcher e consertos do
  [Clancy](https://github.com/ka1qux/clancy-larp): a placa não para quando o mundo carrega, e o jogo não
  trava mais na pausa de streaming quando a placa passa do orçamento de memória.
  Desde a 2.2 o launcher tem o **Perfil gráfico**: **Desempenho** (padrão) grava no `settings.ini` do
  jogo texturas um nível abaixo, sombras do sol baixas, sombras de ray tracing e estruturas de ray tracing
  baixas (desde a 2.2.1) e efeitos de água e volumétricos baixos, para a
  placa de 8 GB não passar do orçamento de memória; **Manual** deixa tudo como você escolher no F10.
  E a **Memória de streaming**: desde a 2.3 o padrão é **2,5 GB só nas categorias**. O recomp baixa só
  os orçamentos das categorias de textura e geometria (o que diz ao jogo o que afinar) e mantém o total
  do jogo, então o jogo usa menos memória de vídeo sem que as cargas dele sejam recusadas
  (`LARP_STREAM_CATEGORIES_ONLY`, ideia do fork do jaxe pelo vodka-rdna e pelo VIctory Bogdy).
  **A do jogo** (~4 GB) deixa o jogo carregar tudo o que pede. Com a **Automática** (2,4 GB numa placa
  de 8 GB) o recomp recusa milhões de cargas por minuto, e faltam ícones da roda de itens, máscaras,
  objetos de interiores e até animações (o personagem pode travar numa pose).
  Desde a 2.3.1 o launcher usa o **FSR 3.1** no lugar do FSR 4: o FSR 4 é feito para as Radeon RX 9000,
  e nas placas mais antigas ele também roda, mas custa muito mais tempo da placa.
- **Clancy seco**: o [Clancy](https://github.com/ka1qux/clancy-larp) (v1.8.6) como ele vem,
  compilado sem nenhuma mudança a partir do código dele, sem os ajustes do Kakuna.

Cada um guarda os seus saves e o seu cache em pastas próprias.

> **Este repositório não contém arquivos, código ou recursos do jogo, e nunca vai conter.**
> Você precisa da sua própria cópia do jogo. O projeto não tem ligação nem aprovação do
> desenvolvedor ou da distribuidora do jogo.

---

## Desempenho

Medido num PC: Windows 11, Ryzen 7 7800X3D, 32 GB de RAM, **Radeon RX 6650 XT 8 GB**, perfil
**Series S**, com as opções padrão do launcher 2.3.1 (perfil Desempenho, corte de LOD, 2,5 GB só nas
categorias, FSR 3.1). O jogo renderiza em 960x544 e o FSR leva a 1080p.

| Versão (mesmo PC, mundo aberto) | fps médio | fps mínimo |
|---|---|---|
| 2.3.0 (FSR 4, outros programas abertos) | 22,8 | 16,5 |
| **2.3.1** (FSR 3.1) | **28,9** | **23,7** |

- O jogo se limita a **30 fps**; na 2.3.1 ele fica nesse limite boa parte do tempo.
- O fps cai quando a memória de vídeo em uso passa do orçamento que o Windows dá ao jogo (~5,5 GB numa
  placa de 8 GB). **Feche antes de jogar** o que usa a placa: navegadores, Discord, a interface do
  Steam, o Instant Replay e o overlay da AMD. Só eles chegam a ocupar perto de 1 GB.

## O que baixar

| O quê | Precisa? | De onde |
|---|---|---|
| **Kakuna's Recomp** (`KakunaRecomp.zip`) | **Sim** | [Releases](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest), em *Assets*. Já traz os dois recompiladores (`bin\larp.exe` e `bin\clancy\clancy.exe`), o runtime D3D12 (Agility SDK) e as DLLs do FSR da AMD |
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

### 1. Baixar

1. Abra a página da **[última Release](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/releases/latest)**.
2. Em **Assets**, clique em **`KakunaRecomp.zip`** (uns 100 MB). Não baixe os "Source code": são só o
   código.
3. Instale o **[Visual C++ Redistributable x64](https://aka.ms/vs/17/release/vc_redist.x64.exe)**
   (se o Windows disser que já está instalado, tudo certo).

### 2. Extrair

1. Clique com o botão direito no `KakunaRecomp.zip` > **Extrair tudo...**
2. Extraia numa pasta própria, por exemplo `C:\Games\KakunaRecomp`.
   - **Não** extraia dentro da pasta do jogo.
   - Evite a área de trabalho, Downloads ou pastas do OneDrive; uma pasta em `C:\Games` é o ideal.
3. A pasta fica assim:

   ```
   KakunaRecomp\
     KakunaLauncher.exe   <- é este que você abre
     bin\                 (os recompiladores; não mexa)
     LEIA-ME.txt, LICENSE.txt, CREDITS.md, version.txt
   ```

4. Se quiser, crie um atalho: botão direito no `KakunaLauncher.exe` > **Mostrar mais opções** >
   **Enviar para** > **Área de trabalho (criar atalho)**.

### 3. Abrir o launcher

Dê dois cliques no `KakunaLauncher.exe`. Como o programa não é assinado, na primeira vez o Windows
pode mostrar **"O Windows protegeu o computador"**: clique em **Mais informações** > **Executar assim
mesmo**. Isso só aparece uma vez.

### 4. Configurar

1. **Qual usar**: escolha o recompilador.
   - **Kakuna Mix**: o recomendado para placas **AMD** (feito e testado numa RX 6650 XT de 8 GB).
   - **Clancy seco**: o Clancy original, sem ajustes nossos. Boa opção para testar em placas
     **NVIDIA** ou **Intel**, ou se o Kakuna Mix der problema no seu PC.
2. **Pasta do jogo**: clique em **Procurar...** e escolha a pasta da sua cópia do jogo (a que tem o `.exe`
   do jogo dentro).
3. **Executável do jogo**: costuma ser preenchido sozinho. Se ficar vazio, clique em **Procurar...** e
   escolha o `.exe` do jogo dentro daquela pasta.
4. **Pastas dos saves e do cache**: pode deixar como estão (ficam em
   `%LOCALAPPDATA%\KakunaRecomp`). Cada recompilador usa as suas.
5. **Perfil do console**: **Series S** para placas de 8 GB; **Series X** só com 12 GB ou mais.
6. Deixe **Gravar log** ligado: se algo der errado, o log é o que mostra o motivo.

### 5. Jogar

1. Clique em **Jogar**. O launcher salva as escolhas e abre o jogo.
2. **A primeira vez demora** (alguns minutos, às vezes com a tela parada ou engasgos): os shaders
   estão sendo traduzidos e guardados no cache. Não feche. Nas próximas vezes abre bem mais rápido.
3. Dentro do jogo:
   - **F10** abre o menu do recompilador (FSR, geração de quadros, teclado e mouse, FOV, qualidade
     de textura e mais).
   - **F9** mostra o painel de desempenho (fps).
   - Controle de Xbox funciona direto; teclado e mouse se ligam no F10.
4. Quando o jogo fechar, o launcher mostra **"O jogo fechou"** com o código de saída.

### Se der problema

- O log de cada partida fica na pasta **`logs`**, ao lado do `KakunaLauncher.exe`. Mande o arquivo
  mais recente para quem estiver ajudando.
- Veja a tabela de [Problemas comuns](#problemas-comuns) abaixo.
- Tente o outro recompilador em **Qual usar**.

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
| Perfil gráfico | **Desempenho** (padrão) grava no `settings.ini` do jogo as opções gráficas mais leves a cada Jogar; **Manual** deixa o que você escolher no F10 |
| Memória de streaming | **2,5 GB só nas categorias** (padrão), **A do jogo** (~4 GB), **3 GB** ou **Automática** (veja acima) |
| Corte de LOD | Objetos distantes com menos detalhe: mais fps (`LARP_LOD_SCALE=0.35`, `LARP_SMALL_CULL=2.5`, `LARP_VEHICLE_LOD_BIAS=0.5`) |
| Gatilhos leves | Os gatilhos contam como apertados até o fim a 60% do curso (`LARP_TRIGGER_FULL=0.6`) |
| Gravar log | Grava a saída do recompilador na pasta `logs`, para enviar em caso de problema |
| Diagnóstico de travamento da placa | Liga o DRED (`LARP_D3D12_DRED=1`): o log diz onde a placa parou se ela travar. Custa um pouco de fps |
| FSR 3.1 em vez do FSR 4 | Ligado por padrão (`LARP_FSR_VERSION=3.1`). Desligue só numa Radeon RX 9000, onde o FSR 4 é o nativo |
| Medir no log o tempo da placa por etapa | Para análise de fps: o log diz quantos ms cada etapa do quadro gasta na placa (`LARP_CARD_TIMES=1`) |

Não use a memória de streaming **Automática** numa placa de 8 GB: ela recusa as cargas do jogo (itens,
máscaras, interiores). Se o jogo parar com `0x80000003` em `+0x2279daa`, falta memória de streaming:
use **A do jogo**. Para economizar memória de vídeo, baixe a qualidade de textura no F10.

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
