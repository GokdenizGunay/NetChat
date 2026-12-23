# İki yayın dosyasını üretir: publish\win-x64\NetChat.exe (taşınabilir) ve NetChat_Installer.exe (kurulum).
# -SetupOnly: daha önce derlenmiş NetChat.exe'yi kullanır, yalnızca kurulum programını derler.
param([switch]$SetupOnly)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'publish\win-x64'
$setupOut = Join-Path $root 'publish\setup'

if (-not $SetupOnly) {
    dotnet publish "$root\src\NetChat\NetChat.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $out
    if ($LASTEXITCODE -ne 0) { throw 'NetChat derlenemedi.' }
}
dotnet publish "$root\src\NetChat.Setup\NetChat.Setup.csproj" -c Release -o $setupOut
if ($LASTEXITCODE -ne 0) { throw 'Kurulum programı derlenemedi.' }

# Düzen Payload.cs ile aynı olmalı: [kurulum programı][NetChat.exe][SHA-256][uzunluk][uzunluk]["NCSETUP1"]
$app = Join-Path $out 'NetChat.exe'
$base = Join-Path $setupOut 'NetChat_Installer.exe'
$target = Join-Path $out 'NetChat_Installer.exe'
$hash = (Get-FileHash $app -Algorithm SHA256).Hash
$hashBytes = [byte[]]@(for ($i = 0; $i -lt 64; $i += 2) { [Convert]::ToByte($hash.Substring($i, 2), 16) })
$stream = [IO.File]::Create($target)
try {
    foreach ($part in $base, $app) {
        $source = [IO.File]::OpenRead($part)
        try { $source.CopyTo($stream) } finally { $source.Dispose() }
    }
    $stream.Write($hashBytes, 0, 32)
    $stream.Write([BitConverter]::GetBytes([long](Get-Item $base).Length), 0, 8)
    $stream.Write([BitConverter]::GetBytes([long](Get-Item $app).Length), 0, 8)
    $stream.Write([Text.Encoding]::ASCII.GetBytes('NCSETUP1'), 0, 8)
}
finally { $stream.Dispose() }

Get-Item $app, $target | Format-Table Name, Length, @{ n = 'Version'; e = { $_.VersionInfo.ProductVersion } }
