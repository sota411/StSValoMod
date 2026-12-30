& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    $release = Invoke-RestMethod -UseBasicParsing 'https://api.github.com/repos/sota411/StSValoMod/releases/latest'
    if ($release.tag_name -eq 'v0.1.0') { throw 'Auto-update release is not available yet. Please try again later.' }
    $asset = @($release.assets | Where-Object { $_.name -ceq 'StSValoMod.zip' })
    if ($release.tag_name -cnotmatch '^v[0-9]+\.[0-9]+\.[0-9]+$' -or $asset.Count -ne 1 -or
        $asset[0].digest -cnotmatch '^sha256:[0-9a-f]{64}$') { throw 'Invalid release tag or SHA256' }
    $url = "https://github.com/sota411/StSValoMod/releases/download/$($release.tag_name)/StSValoMod.zip"
    $sha256 = $asset[0].digest.Substring(7)
    $dir = Join-Path ([IO.Path]::GetTempPath()) "StSValoMod-$([guid]::NewGuid())"
    New-Item -ItemType Directory -Path $dir | Out-Null
    try {
        Write-Host 'Downloading StSValoMod...'
        $zip = Join-Path $dir 'StSValoMod.zip'
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $zip
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $sha256) {
            throw 'StSValoMod.zip SHA256 mismatch.'
        }
        Expand-Archive -LiteralPath $zip -DestinationPath $dir
        powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File (Join-Path $dir 'Install-StSValoMod.ps1')
        if ($LASTEXITCODE -ne 0) { throw 'StSValoMod installation failed.' }
    } finally {
        Remove-Item -LiteralPath $dir -Recurse -Force
    }
}
