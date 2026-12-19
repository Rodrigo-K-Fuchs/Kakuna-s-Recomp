# Créditos

O Kakuna's Recomp 3.x é baseado no **Clancy** e existe graças ao trabalho de todos abaixo. É distribuído sob a
GNU General Public License, versão 3 ou posterior (veja `LICENSE`), como o Clancy e todos os projetos de que ele
vem. A origem de cada parte do código do Clancy está em [NOTICE](NOTICE).

## Projetos

| Projeto | O que veio dele |
|---|---|
| [ka1qux/clancy-larp](https://github.com/ka1qux/clancy-larp) | **A base da 3.x**: este repositório é o Clancy 1.10.0 (commit `3caa9354638fe3e30b107dfd763d697edcc90e64`) com as mudanças do Kakuna em [kakuna/kakuna-37.patch](kakuna/kakuna-37.patch). Os créditos e a origem do código do Clancy (VIctory, larp, larp-amd, jaxe, Darner e outros) estão em [NOTICE](NOTICE) e [README-clancy.md](README-clancy.md) |
| [larpcity/larp](https://github.com/larpcity/larp) | A base da **Kakuna Mix 2.3.1** (`bin\larp.exe`), na linha AMD da v1.4 (`release/1.4.0-amd`); o código dela é a tag [v2.3.1](https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/tree/v2.3.1) deste repositório, com os créditos dela |
| [iceboerg00/larp-amd](https://github.com/iceboerg00/larp-amd) | Correções de RDNA 2 e de memória trazidas para a 2.3.1 (e parte da base do Clancy) |
| [Marvisak/VIctory](https://github.com/Marvisak/VIctory) | A camada de compatibilidade de que o Clancy, o LarpCity e o larp vêm: carregador, módulos HLE, tradutor de shaders, renderizador |
| [ACDevkit/Kerosene](https://github.com/ACDevkit/Kerosene) | O **mod menu** (v0.11.1, MIT), compilado a partir do código dele, em `bin\mods` |
| ViceHook (Ethan Aldrich) | O carregador de plugins em que o Kerosene roda (`bin\mods\ViceHook.dll`, MIT) |
| [MinHook](https://github.com/TsudaKageyu/minhook) | Ganchos de função usados pelo Kerosene e pelo ViceHook (BSD 2-Clause) |
| Kakuna's Recomp 1.x e 2.x | O launcher, o perfil gráfico Desempenho, o corte de LOD e os gatilhos leves; na 3.7, as opções `CLANCY_KAKUNA_MIPS`, `CLANCY_KAKUNA_SPARSE` e `CLANCY_KAKUNA_TRIGGERS` |
| AMD FidelityFX SDK | As DLLs do FSR em `bin\fsr\` (licença MIT, Advanced Micro Devices) |
| Microsoft D3D12 Agility SDK | O runtime `D3D12Core.dll` e `d3d12SDKLayers.dll` em `bin\D3D12\` e `bin\mix\D3D12\` (redistribuível) |

Apoie o Clancy: [livepix.gg/ka1qux](https://livepix.gg/ka1qux).
