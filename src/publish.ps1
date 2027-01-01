# İki uygulamayı Native AOT ile derleyip src/out klasörüne (veya verilen klasöre) koyar.
param([string]$Out = (Join-Path $PSScriptRoot 'out'))
$ErrorActionPreference = 'Stop'
# Native AOT linker'ı vswhere'i PATH'te arıyor; sadece bu oturum için ekle.
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
foreach ($p in 'Reticle.Overlay', 'Reticle.Settings') {
    dotnet publish (Join-Path $PSScriptRoot $p) -c Release -o $Out -p:DebugType=none
    if ($LASTEXITCODE -ne 0) { throw "$p derlenemedi" }
}
# SkiaSharp ve HarfBuzz ~100 MB hata ayıklama dosyası getiriyor; dağıtımda işi yok.
Remove-Item (Join-Path $Out '*.pdb')
Get-ChildItem $Out -File |
    Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 2) } }
