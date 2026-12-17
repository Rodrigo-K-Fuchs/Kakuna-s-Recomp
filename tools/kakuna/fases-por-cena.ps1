param([string]$Log, [int]$Top = 25)
# LARP_CARD_TIMES by render phase, split by the frame rate of the frame line before each report:
# "cheias" (>= 29.5 fps, at the cap) and "pesadas" (< 28 fps, the card holding the frame back).
# Shows which phases grow where the frame rate falls.
$Lines = Get-Content -LiteralPath $Log
$hostRx = 'larp_gpu::host: ([\d.]+) fps, ([\d.]+) ms/frame .*?([\d.]+) ms on the GPU.*?(\d+) draws/frame'
$groups = @{ leve = @{}; pesada = @{} }; $n = @{ leve = 0; pesada = 0 }
$fps = 0; $draws = 0
foreach ($ln in $Lines) {
    if ($ln -match $hostRx) { $fps = [double]$matches[1]; $draws = [int]$matches[4]; continue }
    if ($draws -le 2000) { continue }
    if ($ln -match 'by render phase \(LARP_CARD_TIMES\)[^:]*: (.*)$') {
        $g = if ($fps -ge 29.5) { 'leve' } elseif ($fps -lt 28) { 'pesada' } else { $null }
        if (-not $g) { continue }
        $n[$g]++
        foreach ($e in ($matches[1] -split '; ')) {
            if ($e -match '^(.+?) ([\d.]+) \(') {
                $k = $matches[1]; $v = [double]$matches[2]
                if ($groups[$g].ContainsKey($k)) { $groups[$g][$k] += $v } else { $groups[$g][$k] = $v }
            }
        }
    }
}
"relatorios: no limite de 30 fps {0}, pesados (<28 fps) {1}" -f $n.leve, $n.pesada
$keys = @($groups.leve.Keys) + @($groups.pesada.Keys) | Sort-Object -Unique
$rows = foreach ($k in $keys) {
    $a = if ($n.leve) { $groups.leve[$k] / $n.leve } else { 0 }
    $b = if ($n.pesada) { $groups.pesada[$k] / $n.pesada } else { 0 }
    [pscustomobject]@{ Etapa = $k; Leve = [math]::Round($a, 2); Pesada = [math]::Round($b, 2); Diferenca = [math]::Round($b - $a, 2) }
}
"soma das etapas: leve {0:N1} ms, pesada {1:N1} ms" -f ($rows | Measure-Object Leve -Sum).Sum, ($rows | Measure-Object Pesada -Sum).Sum
$rows | Sort-Object Pesada -Descending | Select-Object -First $Top | Format-Table -AutoSize | Out-String -Width 200
