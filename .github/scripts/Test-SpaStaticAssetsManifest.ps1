# SPDX-License-Identifier: AGPL-3.0-or-later
# Copyright (C) 2021-2026 N0D4N

param(
    [Parameter(Mandatory)]
    [string] $PublishDirectory
)

$ErrorActionPreference = 'Stop'

$manifestPath = Join-Path $PublishDirectory 'PaperMalKing.staticwebassets.endpoints.json'
if (-not (Test-Path -LiteralPath $manifestPath)) {
    Write-Host "::error::$manifestPath was not produced by the publish."
    exit 1
}

$endpoints = @((Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json).Endpoints)
$failures = [System.Collections.Generic.List[string]]::new()

$fallback = @($endpoints | Where-Object { $_.Route -eq '{**fallback:nonfile}' })
foreach ($assetFile in 'index.html', 'index.html.br', 'index.html.gz') {
    $endpoint = $fallback | Where-Object { $_.AssetFile -eq $assetFile } | Select-Object -First 1
    if (-not $endpoint) {
        $failures.Add("No {**fallback:nonfile} endpoint serves $assetFile. StaticWebAssetSpaFallbackEnabled no longer emits the SPA fallback.")
        continue
    }

    if ($endpoint.Order -ne [string][int]::MaxValue) {
        $failures.Add("The {**fallback:nonfile} endpoint for $assetFile has order '$($endpoint.Order)', expected '$([int]::MaxValue)'.")
    }

    $cacheControl = @($endpoint.ResponseHeaders | Where-Object { $_.Name -eq 'Cache-Control' } | ForEach-Object { $_.Value })
    if ($cacheControl -notcontains 'no-cache') {
        $failures.Add("The {**fallback:nonfile} endpoint for $assetFile has Cache-Control '$($cacheControl -join ', ')', expected 'no-cache'.")
    }
}

$viteAssets = @($endpoints | Where-Object { $_.Route -like 'assets/*' })
foreach ($encoding in 'br', 'gzip') {
    if (-not ($viteAssets | Where-Object { $_.Selectors | Where-Object { $_.Name -eq 'Content-Encoding' -and $_.Value -eq $encoding } })) {
        $failures.Add("No assets/* endpoint has a precompressed $encoding variant.")
    }
}

$openApiAssets = @($endpoints | Where-Object { $_.Route -eq 'openapi/v1.json' })
if ($openApiAssets.Count -eq 0) {
    $failures.Add("No openapi/v1.json endpoint found in static web assets manifest.")
} else {
    foreach ($encoding in 'br', 'gzip') {
        if (-not ($openApiAssets | Where-Object { $_.Selectors | Where-Object { $_.Name -eq 'Content-Encoding' -and $_.Value -eq $encoding } })) {
            $failures.Add("The openapi/v1.json endpoint has no precompressed $encoding variant.")
        }
    }
}

foreach ($forbiddenDll in 'Microsoft.AspNetCore.OpenApi.dll', 'Microsoft.OpenApi.dll') {
    if (Test-Path -LiteralPath (Join-Path $PublishDirectory $forbiddenDll)) {
        $failures.Add("$forbiddenDll must not be published in Release builds.")
    }
}

if ($failures.Count -gt 0) {
    foreach ($failure in $failures) {
        Write-Host "::error::$failure"
    }

    exit 1
}

Write-Host "Static web assets manifest OK: $($endpoints.Count) endpoints, SPA fallback to index.html with no-cache, precompressed assets/*."
