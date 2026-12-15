# Credits

Kakuna's Recomp 2.0 is built on **LarpCity** and stands on the work of everyone below. It is
distributed under the GNU General Public License, version 3 or later (see `LICENSE`), as LarpCity,
VIctory and every fork it draws on are.

## Projects

| Project | What came from it |
|---|---|
| [larpcity/larp](https://github.com/larpcity/larp) | The base: the AMD release line `release/amd-v1.3.1`, with everything it carries (see [docs/larpcity-README.md](docs/larpcity-README.md) for its own credits, contributors and upstream foundations: CNF's original `larp`, VIctory, Darner, XCL) |
| [iceboerg00/larp-amd](https://github.com/iceboerg00/larp-amd) | RDNA 2 fixes: the card's compare list in an `ExecuteCommandLists` call of its own (2d92bfd); heap indices marked non-uniform for one compute program (`LARP_HEAP_NONUNIFORM`, 39da78c, 9e3068f); small stream categories keep their budget and a paused title may pass a lowered one (730235c); descriptor slots made null after a release (88c323f, 5c926aa); the local placement budget reserved atomically (b53f699); `copy_into_block` barriers and layouts for in-game phone photos (8116a80, 3db0348); byte-view guards (f5642cc) |
| [Marvisak/VIctory](https://github.com/Marvisak/VIctory) | The compatibility layer LarpCity and larp come from: loader, HLE modules, shader translator, renderer |
| [ka1qux/clancy-larp](https://github.com/ka1qux/clancy-larp) | **Clancy seco**: `bin\clancy\clancy.exe` is Clancy v1.8.6 built unchanged from its source (commit in `bin\clancy\SOURCE.txt`, license in `LICENSE-clancy.txt`). In Kakuna Mix: the alias pool's textures initialised before first use (`LARP_ALIAS_INIT`, 6944a2d, 848fdc1) and ray tracing dispatches over unbuilt structures skipped (`LARP_SKIP_UNBUILT_RT`, 00aa1ce) |
| Kakuna's Recomp 1.x (VIctyx base) | The LOD and culling hold (`LARP_LOD_SCALE`, `LARP_SMALL_CULL`, `LARP_VEHICLE_LOD_BIAS`, `detail.rs`), the lighter pad triggers (`LARP_TRIGGER_FULL`) and the launcher |
| AMD FidelityFX SDK | The FSR upscaler and frame generation DLLs shipped in `bin\fsr\` (MIT license, Advanced Micro Devices) |
| Microsoft D3D12 Agility SDK | The `D3D12Core.dll` and `d3d12SDKLayers.dll` runtime shipped in `bin\D3D12\` (redistributable, package `Microsoft.Direct3D.D3D12` 1.620.2) |

Kakuna's Recomp 1.x was a fork of [advantyx/VIctyx](https://github.com/advantyx/VIctyx); its
credits are in the 1.0.0 Release.
