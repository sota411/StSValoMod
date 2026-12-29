& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    $url = 'https://github.com/sota411/StSValoMod/releases/download/v0.1.0/StSValoMod.zip'
    $sha256 = '9a9baea692a2d52fa166e64ee09c82c4d2842db09aa77db106d45e3b6fedfd0f'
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
