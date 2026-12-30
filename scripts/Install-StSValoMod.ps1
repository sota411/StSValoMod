$ErrorActionPreference = 'Stop'

function Write-Info([string]$Message) { Write-Host $Message }
function Write-Warn([string]$Message) { Write-Host "警告: $Message" -ForegroundColor Yellow }
function Fail([string]$Message) {
    Write-Host "エラー: $Message" -ForegroundColor Red
    exit 1
}

$AppId = '2868840'
$BaseLibId = '3737335127'
$BaseLibSteamUrl = "steam://url/CommunityFilePage/$BaseLibId"
$BaseLibWebUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=$BaseLibId"

$ScriptDir = if ($PSScriptRoot) {
    $PSScriptRoot
} elseif ($env:MOD_INSTALLER_PS1) {
    Split-Path -Parent $env:MOD_INSTALLER_PS1
} else {
    (Get-Location).Path
}

$SourceCandidates = @(
    (Join-Path $ScriptDir 'StSValoMod'),
    (Join-Path $ScriptDir 'dist\StSValoMod'),
    (Join-Path $ScriptDir '..\StSValoMod'),
    (Join-Path $ScriptDir '..\dist\StSValoMod'),
    (Join-Path $ScriptDir '..\tmp\dist\StSValoMod')
)
$SourceDir = $null
foreach ($Candidate in $SourceCandidates) {
    if ((Test-Path -LiteralPath (Join-Path $Candidate 'StSValoMod.dll')) -and
        (Test-Path -LiteralPath (Join-Path $Candidate 'StSValoMod.json')) -and
        (Test-Path -LiteralPath (Join-Path $Candidate 'StSValoMod.pck'))) {
        $SourceDir = (Resolve-Path -LiteralPath $Candidate).Path
        break
    }
}
if (-not $SourceDir) {
    Fail '配布用ZIPを展開したフォルダーで実行してください。StSValoMod.dll / StSValoMod.pck / StSValoMod.json が見つかりません。'
}

$SteamRoots = New-Object System.Collections.Generic.List[string]
$LibraryRoots = New-Object System.Collections.Generic.List[string]

function Add-UniquePath {
    param([System.Collections.Generic.List[string]]$List, [string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return }
    $Normalized = $Path.Trim().TrimEnd('\', '/')
    if (-not ($List | Where-Object { $_ -ieq $Normalized })) {
        [void]$List.Add($Normalized)
    }
}

$RegistryPaths = @(
    'HKCU:\Software\Valve\Steam',
    'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam',
    'HKLM:\SOFTWARE\Valve\Steam'
)
foreach ($RegistryPath in $RegistryPaths) {
    if (-not (Test-Path $RegistryPath)) { continue }
    $Props = Get-ItemProperty -Path $RegistryPath -ErrorAction SilentlyContinue
    if ($null -ne $Props) {
        if ($Props.PSObject.Properties['SteamPath']) { Add-UniquePath $SteamRoots $Props.SteamPath }
        if ($Props.PSObject.Properties['InstallPath']) { Add-UniquePath $SteamRoots $Props.InstallPath }
    }
}
if (${env:ProgramFiles(x86)}) { Add-UniquePath $SteamRoots (Join-Path ${env:ProgramFiles(x86)} 'Steam') }
if ($env:ProgramFiles) { Add-UniquePath $SteamRoots (Join-Path $env:ProgramFiles 'Steam') }

foreach ($SteamRoot in @($SteamRoots)) {
    if (-not (Test-Path (Join-Path $SteamRoot 'steamapps'))) { continue }
    Add-UniquePath $LibraryRoots $SteamRoot
    $VdfPath = Join-Path $SteamRoot 'steamapps\libraryfolders.vdf'
    if (-not (Test-Path -LiteralPath $VdfPath)) { continue }
    $VdfText = Get-Content -LiteralPath $VdfPath -Raw -ErrorAction SilentlyContinue
    if (-not $VdfText) { continue }
    foreach ($Match in [regex]::Matches($VdfText, '"path"\s+"([^"]+)"')) {
        $LibraryPath = $Match.Groups[1].Value.Replace('\\', '\')
        if (Test-Path (Join-Path $LibraryPath 'steamapps')) {
            Add-UniquePath $LibraryRoots $LibraryPath
        }
    }
}
if ($LibraryRoots.Count -eq 0) {
    Fail 'Steam のフォルダーが見つかりませんでした。Steam版の Slay the Spire 2 をインストールしてから実行してください。'
}

$GameDir = $null
foreach ($LibraryRoot in $LibraryRoots) {
    $Candidate = Join-Path $LibraryRoot 'steamapps\common\Slay the Spire 2'
    if ((Test-Path -LiteralPath (Join-Path $Candidate 'SlayTheSpire2.exe')) -or
        (Test-Path -LiteralPath (Join-Path $Candidate 'data_sts2_windows_x86_64'))) {
        $GameDir = (Resolve-Path -LiteralPath $Candidate).Path
        break
    }
}
if (-not $GameDir) {
    Write-Info 'Slay the Spire 2 のフォルダーが自動で見つかりませんでした。'
    try {
        Add-Type -AssemblyName System.Windows.Forms
        $Dialog = New-Object System.Windows.Forms.FolderBrowserDialog
        $Dialog.Description = 'Slay the Spire 2 が入っているフォルダーを選択してください'
        if ($Dialog.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK) {
            $GameDir = $Dialog.SelectedPath
        }
    } catch {}
    if (-not $GameDir) {
        $GameDir = Read-Host 'ゲームのフォルダーのパスを入力してください'
    }
}
if (-not $GameDir -or -not (Test-Path -LiteralPath $GameDir)) {
    Fail 'Slay the Spire 2 のフォルダーが見つかりませんでした。'
}
if (-not ((Test-Path -LiteralPath (Join-Path $GameDir 'SlayTheSpire2.exe')) -or
          (Test-Path -LiteralPath (Join-Path $GameDir 'data_sts2_windows_x86_64')))) {
    Fail "Slay the Spire 2 のフォルダーではありません: $GameDir"
}
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path

function Test-GameRunning {
    return [bool](Get-Process -Name 'SlayTheSpire2' -ErrorAction SilentlyContinue)
}
if (Test-GameRunning) {
    Write-Info 'Slay the Spire 2 が起動中です。ゲームを終了してください。'
    Write-Info '終了を検知したら自動でインストールを続行します...'
    while (Test-GameRunning) { Start-Sleep -Seconds 2 }
    Write-Info 'ゲームの終了を確認しました。'
}

function Test-BaseLibInstalled {
    foreach ($LibraryRoot in $LibraryRoots) {
        $BaseLibDll = Join-Path $LibraryRoot "steamapps\workshop\content\$AppId\$BaseLibId\BaseLib\BaseLib.dll"
        if (Test-Path -LiteralPath $BaseLibDll) { return $true }
    }
    return (Test-Path -LiteralPath (Join-Path $GameDir 'mods\BaseLib\BaseLib.dll'))
}

function Start-BrowserUrl([string]$Url) {
    try {
        Start-Process -FilePath $Url -ErrorAction Stop | Out-Null
        return $true
    } catch {
        return $false
    }
}

if (Test-BaseLibInstalled) {
    Write-Info 'BaseLib を確認しました。'
} else {
    Write-Info 'BaseLib が見つかりません。Steam のワークショップページを開きます。'
    Write-Info '開いたページで「サブスクライブ」を押すと、導入完了まで自動で待機します。'
    if (-not (Start-BrowserUrl $BaseLibSteamUrl)) {
        if (-not (Start-BrowserUrl $BaseLibWebUrl)) {
            Write-Info "ブラウザーで次のページを開いて「サブスクライブ」を押してください: $BaseLibWebUrl"
        }
    }
    Write-Host -NoNewline 'BaseLib を待っています'
    while (-not (Test-BaseLibInstalled)) {
        Start-Sleep -Seconds 2
        Write-Host -NoNewline '.'
    }
    Write-Host ''
    Write-Info 'BaseLib の導入を確認しました。'
}

$TargetDir = Join-Path $GameDir 'mods\StSValoMod'
New-Item -ItemType Directory -Path $TargetDir -Force | Out-Null
foreach ($File in @('StSValoMod.dll', 'StSValoMod.json', 'StSValoMod.pck')) {
    Copy-Item -LiteralPath (Join-Path $SourceDir $File) -Destination (Join-Path $TargetDir $File) -Force
    if (-not (Test-Path -LiteralPath (Join-Path $TargetDir $File))) {
        Fail "ファイルのコピーに失敗しました: $File"
    }
}
[IO.File]::WriteAllText((Join-Path $TargetDir '.auto-update'), '')
Write-Info "StSValoMod を $TargetDir にインストールしました。"

$script:ModSettingState = 'none'

function Enable-ModsInSettings {
    $script:ModSettingState = 'none'
    if (-not $env:APPDATA) { return $false }
    $UserDataDir = Join-Path $env:APPDATA 'SlayTheSpire2'
    if (-not (Test-Path -LiteralPath $UserDataDir)) { return $false }
    $SettingsFiles = @(Get-ChildItem -LiteralPath $UserDataDir -Recurse -File -Filter 'settings.save' -ErrorAction SilentlyContinue)
    if ($SettingsFiles.Count -eq 0) { return $false }
    $Valid = $false
    foreach ($SettingsFile in $SettingsFiles) {
        try {
            $Raw = [System.IO.File]::ReadAllText($SettingsFile.FullName, [System.Text.Encoding]::UTF8)
            $Data = $Raw | ConvertFrom-Json
            $Changed = $false
            $Mods = $Data.mod_settings
            if ($null -eq $Mods) {
                $Changed = $true
                $Mods = New-Object psobject
                $Mods | Add-Member -NotePropertyName 'mod_list' -NotePropertyValue @()
                $Mods | Add-Member -NotePropertyName 'mods_enabled' -NotePropertyValue $true
                $Data | Add-Member -NotePropertyName 'mod_settings' -NotePropertyValue $Mods -Force
            } else {
                if ($Mods.mods_enabled -ne $true) { $Changed = $true }
                $Mods | Add-Member -NotePropertyName 'mods_enabled' -NotePropertyValue $true -Force
                if ($null -ne $Mods.PSObject.Properties['mod_list'] -and $null -ne $Mods.mod_list) {
                    $ModList = @($Mods.mod_list)
                    foreach ($Entry in $ModList) {
                        if ($null -ne $Entry -and ($Entry.id -eq 'BaseLib' -or $Entry.id -eq 'StSValoMod')) {
                            if ($Entry.is_enabled -ne $true) { $Changed = $true }
                            $Entry | Add-Member -NotePropertyName 'is_enabled' -NotePropertyValue $true -Force
                        }
                    }
                    $Mods | Add-Member -NotePropertyName 'mod_list' -NotePropertyValue $ModList -Force
                } else {
                    $Changed = $true
                    $Mods | Add-Member -NotePropertyName 'mod_list' -NotePropertyValue @() -Force
                }
            }
            if ($Changed) {
                $BackupPath = $SettingsFile.FullName + '.installer-backup'
                if (-not (Test-Path -LiteralPath $BackupPath)) {
                    Copy-Item -LiteralPath $SettingsFile.FullName -Destination $BackupPath -Force
                }
                $Json = $Data | ConvertTo-Json -Depth 100
                [System.IO.File]::WriteAllText($SettingsFile.FullName, $Json + "`n", (New-Object System.Text.UTF8Encoding($false)))
                $script:ModSettingState = 'changed'
            } elseif ($script:ModSettingState -eq 'none') {
                $script:ModSettingState = 'already'
            }
            $Valid = $true
        } catch {
            Write-Warn "設定ファイルを自動更新できませんでした: $($SettingsFile.FullName) ($($_.Exception.Message))"
        }
    }
    return $Valid
}

if (Enable-ModsInSettings) {
    if ($script:ModSettingState -eq 'changed') {
        Write-Info 'ゲーム内のMod有効化設定も自動でオンにしました（バックアップ: settings.save.installer-backup）。'
    } else {
        Write-Info 'ゲーム内のMod有効化設定はすでにオンです。'
    }
    Write-Info 'Steam から Slay the Spire 2 を起動すると、Modが有効な状態で始まります。'
} else {
    Write-Info 'ゲーム内のMod有効化設定は自動更新していません。'
    Write-Info 'ゲームを起動し、「Mods」画面で BaseLib と StSValoMod を有効にしてから、ゲームを再起動してください。'
}

Write-Info '完了しました。'
