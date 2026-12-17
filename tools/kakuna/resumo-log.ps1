param([string]$Log)
# Summary of a Kakuna Mix log: header, pager line, FSR version, per-minute session watch (world fps, GPU wait,
# VRAM), host frame stats in the world, and with LARP_CARD_TIMES the card's time by render phase and by program.
$Lines = Get-Content -LiteralPath $Log
"===== $(Split-Path $Log -Leaf)  ($($Lines.Count) linhas)"
$Lines | Where-Object { $_ -match '^# (args|launcher|env LARP_STREAM|env LARP_FSR|env LARP_CARD|env LARP_RESIDENCY)' }
$Lines | Select-String 'larp_gpu::pager: streamed memory: the (title|native)' | Select-Object -First 1 | ForEach-Object { $_.Line.Substring(50, [Math]::Min(200, $_.Line.Length - 50)) }
$Lines | Select-String 'runs="[^"]*"|overriding upscaler version' | Select-Object -First 2 | ForEach-Object { "FSR: " + $_.Matches[0].Value + $(if ($_.Line -match 'selected=(\S+)') { " selected=" + $matches[1] }) }

"-- minuto a minuto (no mundo):"
foreach ($ln in $Lines) {
    if ($ln -match 'session watch \(.*minute (\d+): in the world ([\d.]+) fps with ([\d.]+) ms a frame waiting for the GPU') {
        $m = $matches[1]; $fps = $matches[2]; $wait = $matches[3]
        $mem = ''; if ($ln -match "own in use (\d+)[^,]*, its budget (\d+)") { $mem = "VRAM $($matches[1])/$($matches[2])" }
        $free = ''; if ($ln -match "free in the layer's heaps on the card (\d+)") { $free = "livre-heaps $($matches[1])" }
        "{0,4} {1,5} fps  espera GPU {2,5} ms  {3}  {4}" -f "m$m", $fps, $wait, $mem, $free
    }
}

# Host frame lines; a card-times report that follows a frame line with more than 2000 draws counts as the world.
$hostRx = 'larp_gpu::host: ([\d.]+) fps, ([\d.]+) ms/frame \(([\d.]+) ms preparing.*?([\d.]+) ms on the GPU.*?(\d+) draws/frame'
$frames = New-Object System.Collections.Generic.List[object]
$phase = @{}; $prog = @{}; $queues = New-Object System.Collections.Generic.List[object]
$phaseN = 0; $progN = 0; $draws = 0
function Add-Entries($text, $table) {
    foreach ($e in ($text -split '; ')) {
        if ($e -match '^(.+?) ([\d.]+)(?: \([\d.]+, [\d.]+\))?$') {
            $k = $matches[1]; $v = [double]$matches[2]
            if ($table.ContainsKey($k)) { $table[$k] += $v } else { $table[$k] = $v }
        }
    }
}
foreach ($ln in $Lines) {
    if ($ln -match $hostRx) {
        $draws = [int]$matches[5]
        if ($draws -gt 2000) { $frames.Add([pscustomobject]@{ fps = [double]$matches[1]; prep = [double]$matches[3]; gpu = [double]$matches[4]; draws = $draws }) }
    }
    elseif ($draws -gt 2000 -and $ln -match 'by render phase \(LARP_CARD_TIMES\)[^:]*: (.*)$') { Add-Entries $matches[1] $phase; $phaseN++ }
    elseif ($draws -gt 2000 -and $ln -match "by what ran \(LARP_CARD_TIMES\).*?graphics queue ([\d.]+) ms in \d+ kinds, compute queue ([\d.]+) ms.*?the heaviest as ms a frame \([^)]*\): (.*?); the draws of all pipelines") {
        $queues.Add([pscustomobject]@{ g = [double]$matches[1]; c = [double]$matches[2] }); Add-Entries $matches[3] $prog; $progN++
    }
}
if ($frames.Count) {
    "-- quadros no mundo (amostras de 5 s com >2000 draws): {0}  fps medio {1:N1}  min {2:N1}  espera GPU {3:N1} ms  draws {4:N0}" -f $frames.Count, ($frames | Measure-Object fps -Average).Average, ($frames | Measure-Object fps -Minimum).Minimum, ($frames | Measure-Object gpu -Average).Average, ($frames | Measure-Object draws -Average).Average
}
if ($queues.Count) {
    "-- tempo da placa por quadro (no mundo, {0} relatorios): fila grafica {1:N1} ms, fila de compute {2:N1} ms" -f $queues.Count, ($queues | Measure-Object g -Average).Average, ($queues | Measure-Object c -Average).Average
}
if ($phaseN) {
    "-- por etapa de render (ms por quadro, media no mundo):"
    $phase.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 20 | ForEach-Object { "  {0,7:N2}  {1}" -f ($_.Value / $phaseN), $_.Key }
}
if ($progN) {
    "-- o que mais pesa (ms por quadro, media no mundo):"
    $prog.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 20 | ForEach-Object { "  {0,7:N2}  {1}" -f ($_.Value / $progN), ($_.Key.Substring(0, [Math]::Min(110, $_.Key.Length))) }
}
