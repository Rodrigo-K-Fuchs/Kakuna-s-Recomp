# Builds KakunaRecomp.zip from a release build of this tree:
#   $env:LARP_BUILD='kakuna-vX.Y.Z'; cargo build --release -p larp
#   launcher\build.cmd
#   launcher\Make-Release.ps1 -Tag vX.Y.Z -Agility <folder with D3D12Core.dll> -Fsr <folder with amd_fidelityfx_*.dll> -Clancy <clancy-larp checkout, built> -Out <folder>
# -Build <folder>: take larp.exe and the replacement shaders from that checkout's target folder (the fusion's own
#   worktree, at the same source as this tree) instead of this tree's.
# -ClancyFrom <folder>: in place of -Clancy, take Clancy as an earlier release has it (that release's stage or an
#   install: bin\clancy with clancy.exe, D3D12, shader-replace and SOURCE.txt, and LICENSE-clancy.txt beside bin).
# The zip holds the launcher, bin\larp.exe (Kakuna Mix), bin\D3D12 (Agility SDK runtime), bin\fsr (AMD FidelityFX),
# bin\shader-replace (the compiled replacement shaders), bin\clancy (Clancy as it ships: clancy.exe, its D3D12 and
# shader-replace, built from ka1qux/clancy-larp's source), version.txt and the licenses and notes.
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [string] $Agility,
    [Parameter(Mandatory)] [string] $Fsr,
    [string] $Clancy = '',
    [Parameter(Mandatory)] [string] $Out,
    [string] $Build = '',
    [string] $ClancyFrom = ''
)
$ErrorActionPreference = 'Stop'
if (-not $Clancy -and -not $ClancyFrom) { throw 'Give -Clancy <built clancy-larp checkout> or -ClancyFrom <earlier release stage>' }
$repo = Split-Path $PSScriptRoot
$built = if ($Build) { $Build } else { $repo }
$stage = Join-Path $Out "stage-$Tag"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
$bin = Join-Path $stage 'bin'
$cbin = Join-Path $bin 'clancy'
New-Item -ItemType Directory -Force (Join-Path $bin 'D3D12'), (Join-Path $bin 'fsr'), (Join-Path $bin 'shader-replace'),
    (Join-Path $cbin 'D3D12'), (Join-Path $cbin 'shader-replace') | Out-Null

$need = @(
    (Join-Path $built 'target\release\larp.exe'),
    (Join-Path $PSScriptRoot 'KakunaLauncher.exe'),
    (Join-Path $Agility 'D3D12Core.dll'),
    (Join-Path $Fsr 'amd_fidelityfx_loader_dx12.dll')
)
if ($ClancyFrom) {
    $need += (Join-Path $ClancyFrom 'bin\clancy\clancy.exe'), (Join-Path $ClancyFrom 'bin\clancy\SOURCE.txt'), (Join-Path $ClancyFrom 'LICENSE-clancy.txt')
} else {
    $need += (Join-Path $Clancy 'target\release\clancy.exe'), (Join-Path $Clancy 'LICENSE')
}
foreach ($f in $need) { if (-not (Test-Path $f)) { throw "Missing $f" } }
$replace = Join-Path $built 'target\shader-replace'
if (-not (Get-ChildItem $replace -File -ErrorAction SilentlyContinue)) { throw "No compiled shaders in $replace" }
if ($ClancyFrom) {
    $creplace = Join-Path $ClancyFrom 'bin\clancy\shader-replace'
    $clancySource = Get-Content (Join-Path $ClancyFrom 'bin\clancy\SOURCE.txt') -Raw
    if ($clancySource -notmatch '^Clancy (\S+), built unchanged .* at commit ([0-9a-f]{40})') { throw "Unreadable $ClancyFrom\bin\clancy\SOURCE.txt" }
    $clancyTag = $matches[1]; $clancyCommit = $matches[2]
} else {
    $creplace = Join-Path $Clancy 'target\shader-replace'
    $clancyCommit = (& git -C $Clancy rev-parse HEAD).Trim()
    $clancyTag = (& git -C $Clancy describe --tags --always).Trim()
}
if (-not (Get-ChildItem $creplace -File -ErrorAction SilentlyContinue)) { throw "No compiled shaders in $creplace" }

Copy-Item (Join-Path $PSScriptRoot 'KakunaLauncher.exe') $stage
Copy-Item (Join-Path $built 'target\release\larp.exe') $bin
Copy-Item (Join-Path $Agility '*.dll') (Join-Path $bin 'D3D12')
Copy-Item (Join-Path $Fsr 'amd_fidelityfx_*.dll') (Join-Path $bin 'fsr')
Copy-Item (Join-Path $replace '*') (Join-Path $bin 'shader-replace') -Recurse
Copy-Item $(if ($ClancyFrom) { Join-Path $ClancyFrom 'bin\clancy\clancy.exe' } else { Join-Path $Clancy 'target\release\clancy.exe' }) $cbin
Copy-Item (Join-Path $Agility '*.dll') (Join-Path $cbin 'D3D12')
Copy-Item (Join-Path $creplace '*') (Join-Path $cbin 'shader-replace') -Recurse
Copy-Item $(if ($ClancyFrom) { Join-Path $ClancyFrom 'LICENSE-clancy.txt' } else { Join-Path $Clancy 'LICENSE' }) (Join-Path $stage 'LICENSE-clancy.txt')
"Clancy $clancyTag, built unchanged from https://github.com/ka1qux/clancy-larp at commit $clancyCommit (GPL-3.0).`r`nIts source: https://github.com/ka1qux/clancy-larp/tree/$clancyCommit" |
    Set-Content -Path (Join-Path $cbin 'SOURCE.txt') -Encoding ascii
Copy-Item (Join-Path $repo 'LICENSE') (Join-Path $stage 'LICENSE.txt')
Copy-Item (Join-Path $repo 'CREDITS.md') $stage
Set-Content -Path (Join-Path $stage 'version.txt') -Value $Tag -Encoding ascii
@"
Kakuna's Recomp $Tag

1. Extraia esta pasta num lugar seu (ex.: C:\Games\KakunaRecomp), fora da pasta do jogo.
2. Instale o Visual C++ Redistributable x64 da Microsoft, se ainda nao tiver:
   https://aka.ms/vs/17/release/vc_redist.x64.exe
3. Abra o KakunaLauncher.exe, escolha o recompilador, a pasta da sua copia do jogo e clique em Jogar.
   - Kakuna Mix: a nossa fusao (LarpCity v1.4 AMD + consertos do Clancy + ajustes para placas RDNA 2 de 8 GB + LOD),
     com o perfil grafico Desempenho (mais fps) ou Manual (o que voce escolher no F10).
   - Clancy seco: o Clancy $clancyTag como ele vem, sem ajustes nossos.
   Cada um tem a sua pasta de saves e de cache.
4. Para atualizar, clique em Atualizar no launcher.
5. Antes de jogar, feche o que usa a placa de video (navegador, Discord, a interface do Steam,
   Instant Replay e overlay da AMD): o fps cai quando a memoria de video passa do orcamento do Windows.

Dentro do jogo: F10 abre o menu (FSR, geracao de quadros, teclado e mouse, FOV, texturas),
F9 mostra o desempenho.

Os arquivos do jogo nao vem junto: voce precisa da sua propria copia.
Codigo-fonte e guia: https://github.com/Rodrigo-K-Fuchs/Kakuna-s-Recomp
Licenca: GPL-3.0-or-later (LICENSE.txt; o Clancy: LICENSE-clancy.txt e bin\clancy\SOURCE.txt). Creditos: CREDITS.md.
"@ | Set-Content -Path (Join-Path $stage 'LEIA-ME.txt') -Encoding utf8

$zip = Join-Path $Out 'KakunaRecomp.zip'
if (Test-Path $zip) { Remove-Item -Force $zip }
# tar.exe (in Windows 10 and later) writes a standard zip; Windows PowerShell's Compress-Archive
# writes backslashes in the entries' paths.
$names = Get-ChildItem $stage | ForEach-Object { $_.Name }
& (Join-Path $env:SystemRoot 'System32\tar.exe') -a -c -f $zip -C $stage @names
if ($LASTEXITCODE -ne 0) { throw "tar failed ($LASTEXITCODE)" }
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
"zip: $zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB) sha256 $hash"
