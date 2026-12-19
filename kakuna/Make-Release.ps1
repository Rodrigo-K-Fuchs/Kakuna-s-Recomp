# Builds KakunaRecomp.zip for a Release of Kakuna's Recomp 3.7 and later:
#   kakuna\launcher\build.cmd
#   kakuna\Make-Release.ps1 -Tag vX.Y.Z -Mix <folder> -Larp <folder> -Kerosene <folder> -Out <new folder>
# -Mix: Kakuna Mix 3.7 as built from this tree (cargo build --release -p clancy, with CLANCY_RELEASE_VERSION and
#   CLANCY_COMMIT set): a folder with clancy.exe, D3D12\ (the Agility SDK runtime), shader-replace\ (the compiled
#   replacement shaders, target\shader-replace), LICENSE and NOTICE. An install's bin\mix serves.
# -Larp: Kakuna Mix 2.3.1 (tag v2.3.1 of this repository) as its release has it: a bin folder with larp.exe, D3D12\,
#   fsr\ (AMD FidelityFX, shared with 3.7) and shader-replace\.
# -Kerosene: a folder with Kerosene.asi, its Kerosene\ data folder and ViceHook.dll, the plugin host it runs in
#   (github.com/ACDevkit/Kerosene, MIT, built from its source with ViceHook and MinHook). It ships turned off
#   (bin\mods\ViceHook.dll.off and Kerosene.asi.off); the launcher's Mod menu box turns it on.
# The zip holds the launcher, bin\larp.exe and bin\mix\clancy.exe with what each needs, bin\mods, version.txt and
# the licenses and notes. Nothing of the game.
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [string] $Mix,
    [Parameter(Mandatory)] [string] $Larp,
    [Parameter(Mandatory)] [string] $Kerosene,
    [Parameter(Mandatory)] [string] $Out
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$launcher = Join-Path $PSScriptRoot 'launcher\KakunaLauncher.exe'
$need = @(
    $launcher,
    (Join-Path $Mix 'clancy.exe'), (Join-Path $Mix 'D3D12\D3D12Core.dll'), (Join-Path $Mix 'LICENSE'), (Join-Path $Mix 'NOTICE'),
    (Join-Path $Larp 'larp.exe'), (Join-Path $Larp 'D3D12\D3D12Core.dll'), (Join-Path $Larp 'fsr\amd_fidelityfx_loader_dx12.dll'),
    (Join-Path $Kerosene 'Kerosene.asi'), (Join-Path $Kerosene 'ViceHook.dll'), (Join-Path $Kerosene 'Kerosene\settings.ini'), (Join-Path $Kerosene 'Kerosene\licenses\Kerosene-LICENSE.txt')
)
foreach ($f in $need) { if (-not (Test-Path $f)) { throw "Missing $f" } }
foreach ($d in (Join-Path $Mix 'shader-replace'), (Join-Path $Larp 'shader-replace')) {
    if (-not (Get-ChildItem $d -File -ErrorAction SilentlyContinue)) { throw "No compiled shaders in $d" }
}
$version = (& (Join-Path $Mix 'clancy.exe') --version 2>$null | Select-Object -Last 1)
if (-not $version) { $version = 'clancy (version unknown)' }
$commit = (& git -C $repo rev-parse HEAD).Trim()

if (Test-Path $Out) { throw "Use a new output folder: $Out exists" }
$stage = Join-Path $Out "stage-$Tag"
$bin = Join-Path $stage 'bin'
$mbin = Join-Path $bin 'mix'
$mods = Join-Path $bin 'mods'
New-Item -ItemType Directory -Force $bin, $mbin, $mods | Out-Null

Copy-Item $launcher $stage
# NVIDIA cards: raises the driver's shader heap for clancy.exe (Clancy's own script, pointed at bin\mix).
Copy-Item (Join-Path $PSScriptRoot 'nvidia-shader-heap.cmd') $stage
# Kakuna Mix 2.3.1: bin\larp.exe and what it reads beside it.
Copy-Item (Join-Path $Larp 'larp.exe') $bin
foreach ($d in 'D3D12', 'fsr', 'shader-replace') { Copy-Item (Join-Path $Larp $d) (Join-Path $bin $d) -Recurse }
"Kakuna Mix 2.3.1 (bin\larp.exe, bin\shader-replace): its source is tag v2.3.1 of https://github.com/$('Rodrigo-K-Fuchs/Kakuna-s-Recomp')/tree/v2.3.1 (GPL-3.0-or-later).`r`nbin\D3D12: Microsoft's D3D12 Agility SDK runtime. bin\fsr: AMD FidelityFX (MIT), used by both builds." |
    Set-Content -Path (Join-Path $bin 'SOURCE.txt') -Encoding ascii
# Kakuna Mix 3.7: bin\mix\clancy.exe, its own D3D12 runtime beside it, its replacement shaders, Clancy's notices.
Copy-Item (Join-Path $Mix 'clancy.exe'), (Join-Path $Mix 'LICENSE'), (Join-Path $Mix 'NOTICE') $mbin
foreach ($d in 'D3D12', 'shader-replace') { Copy-Item (Join-Path $Mix $d) (Join-Path $mbin $d) -Recurse }
"Kakuna Mix 3.7: $version`r`nClancy 1.10.0 (https://github.com/ka1qux/clancy-larp, 3caa9354638fe3e30b107dfd763d697edcc90e64) with Kakuna's changes, GPL-3.0-or-later.`r`nIts source: https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp/tree/$Tag (commit $commit); the changes against Clancy are kakuna\kakuna-37.patch there.`r`nSee LICENSE and NOTICE." |
    Set-Content -Path (Join-Path $mbin 'SOURCE.txt') -Encoding ascii
# The mod menu, off until the launcher's box turns it on. Its runtime state (state.ini) is the player's, never shipped.
Copy-Item (Join-Path $Kerosene 'Kerosene.asi') (Join-Path $mods 'Kerosene.asi.off')
Copy-Item (Join-Path $Kerosene 'ViceHook.dll') (Join-Path $mods 'ViceHook.dll.off')
Copy-Item (Join-Path $Kerosene 'Kerosene') (Join-Path $mods 'Kerosene') -Recurse
Remove-Item (Join-Path $mods 'Kerosene\state.ini') -ErrorAction SilentlyContinue
# Its keys as it picks them under larp (F4 menu, F3, F1, F11, F12): its keys for an unknown host (F7, F8, F9, F5)
# are Clancy's own (first person, vehicle camera, performance overlay, on-foot keys).
$ini = Join-Path $mods 'Kerosene\settings.ini'
$keys = @{ menu_key = 'F4'; clean_key = 'F3'; ghost_key = 'F1'; noclip_key = 'F11'; first_person_key = 'F12' }
# What the menu remembered for whoever built the package (remember.*, new_seen) is left out.
$lines = Get-Content $ini -Encoding UTF8 | Where-Object { $_ -notmatch '^(remember\.|new_seen=)' } | ForEach-Object {
    $line = $_
    foreach ($k in $keys.Keys) { if ($line -match "^$k=") { $line = "$k=$($keys[$k])" } }
    $line
}
[IO.File]::WriteAllLines($ini, [string[]]$lines, (New-Object Text.UTF8Encoding($false)))
"Kerosene 0.11.1 (https://github.com/ACDevkit/Kerosene), the mod menu, and ViceHook, the plugin host it runs in: MIT, built from their source with MinHook (BSD). Their licenses are in Kerosene\licenses.`r`nThe launcher's Mod menu box renames ViceHook.dll.off and Kerosene.asi.off to ViceHook.dll and Kerosene.asi (on), and back (off)." |
    Set-Content -Path (Join-Path $mods 'SOURCE.txt') -Encoding ascii

Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $stage 'LICENSE.txt')
Copy-Item (Join-Path $repo 'CREDITS.md') $stage
Set-Content -Path (Join-Path $stage 'version.txt') -Value $Tag -Encoding ascii
@"
Kakuna's Recomp $Tag

1. Extraia esta pasta num lugar seu (ex.: C:\Games\KakunaRecomp), fora da pasta do jogo.
2. Instale o Visual C++ Redistributable x64 da Microsoft, se ainda nao tiver:
   https://aka.ms/vs/17/release/vc_redist.x64.exe
3. Abra o KakunaLauncher.exe, escolha a pasta da sua copia do jogo e clique em Jogar.
   - Kakuna Mix 3.7 (recomendado): o Clancy 1.10.0 com os ajustes do Kakuna.
   - Kakuna Mix 2.3.1: a versao anterior (base LarpCity), de reserva.
   As duas usam a mesma pasta de saves; cada uma tem o seu cache.
   Placas NVIDIA (GeForce): uma vez, botao direito em nvidia-shader-heap.cmd > Executar como
   administrador. Sem isso o jogo pode fechar depois de um tempo com "Device Lost" (0x887A0005).
4. Mod menu: marque "Mod menu Kerosene" no launcher antes de clicar em Jogar.
   No jogo, F4 abre o menu (no controle: RB + Esquerda).
5. Para atualizar, clique em Atualizar no launcher.
6. Antes de jogar, feche o que usa a placa de video (navegador, Discord, a interface do Steam,
   Instant Replay e overlay da AMD): o fps cai quando a memoria de video passa do orcamento do Windows.

Dentro do jogo: F10 abre o menu do recompilador (FSR, teclado e mouse, graficos), F9 mostra o fps.

Os arquivos do jogo nao vem junto: voce precisa da sua propria copia.
Codigo-fonte e guia: https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp
Licenca: GPL-3.0-or-later (LICENSE.txt, bin\mix\LICENSE e bin\mix\NOTICE). O Kerosene: MIT (bin\mods\Kerosene\licenses).
Creditos: CREDITS.md.
"@ | Set-Content -Path (Join-Path $stage 'LEIA-ME.txt') -Encoding ascii

$zip = Join-Path $Out 'KakunaRecomp.zip'
# tar.exe (in Windows 10 and later) writes a standard zip; Windows PowerShell's Compress-Archive
# writes backslashes in the entries' paths.
$names = Get-ChildItem $stage | ForEach-Object { $_.Name }
& (Join-Path $env:SystemRoot 'System32\tar.exe') -a -c -f $zip -C $stage @names
if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
"zip: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB) sha256 $hash"
