<#
.SYNOPSIS
    Refreshes web/data/*.json from DefiLlama's public API.

.DESCRIPTION
    Re-run this whenever you want the static web/ dashboard to show current numbers, then
    redeploy/copy the web/ folder wherever it's hosted. Not wired to any scheduler by default.
#>

$ErrorActionPreference = 'Stop'
$dataDir = Join-Path $PSScriptRoot 'data'

$chains = Invoke-RestMethod -Uri 'https://api.llama.fi/chains' -TimeoutSec 30
$protocols = Invoke-RestMethod -Uri 'https://api.llama.fi/protocols' -TimeoutSec 30

$validChains = $chains | Where-Object { $_.name -and $_.tvl }
$chainsAll = $validChains | Sort-Object -Property tvl -Descending | ForEach-Object {
    [PSCustomObject]@{ name = $_.name; symbol = $_.tokenSymbol; tvl = [math]::Round($_.tvl, 0) }
}

$validProtocols = $protocols | Where-Object { $_.name -and $_.slug -and $_.tvl }
$protocolsAll = $validProtocols | Sort-Object -Property tvl -Descending | ForEach-Object {
    [PSCustomObject]@{
        name       = $_.name
        slug       = $_.slug
        category   = $_.category
        tvl        = [math]::Round($_.tvl, 0)
        change1d   = if ($null -ne $_.change_1d) { [math]::Round($_.change_1d, 2) } else { $null }
        change7d   = if ($null -ne $_.change_7d) { [math]::Round($_.change_7d, 2) } else { $null }
        chains     = @($_.chains)
    }
}

$totalTvl = [math]::Round(($validChains | Measure-Object -Property tvl -Sum).Sum, 0)

$meta = [PSCustomObject]@{
    fetchedAt         = (Get-Date).ToUniversalTime().ToString('o')
    totalTvl          = $totalTvl
    chainsTracked     = $validChains.Count
    protocolsTracked  = $validProtocols.Count
    protocolsTotalTvl = [math]::Round(($validProtocols | Measure-Object -Property tvl -Sum).Sum, 0)
    topChain          = $chainsAll[0].name
    topProtocol       = $protocolsAll[0].name
}

$chainsAll | ConvertTo-Json -Depth 5 | Out-File -Encoding utf8 (Join-Path $dataDir 'chains.json')
$protocolsAll | ConvertTo-Json -Depth 5 | Out-File -Encoding utf8 (Join-Path $dataDir 'protocols.json')
$meta | ConvertTo-Json | Out-File -Encoding utf8 (Join-Path $dataDir 'meta.json')

Write-Host "Refreshed: $($meta.chainsTracked) chains, $($meta.protocolsTracked) protocols, total TVL $($meta.totalTvl)"
