# Setup.exe'yi ve güncelleme paketini src/releases klasöründe hazırlar.
# Yeni sürüm: Directory.Build.props içindeki Version'ı artır, sonra bunu çalıştır. Önceki sürümün
# paketi releases klasöründeyse yanına küçük bir fark paketi de üretilir.
$ErrorActionPreference = 'Stop'
$version = ([xml](Get-Content (Join-Path $PSScriptRoot 'Directory.Build.props') -Raw -Encoding UTF8)).Project.PropertyGroup.Version
$id = (Select-String -Path (Join-Path $PSScriptRoot 'Reticle.Core\AppInfo.cs') -Pattern 'PackageId = "(.+)"').Matches[0].Groups[1].Value

# Her seferinde boş klasör: src/out içindeki kişisel ayar dosyaları pakete karışmasın.
$staging = Join-Path $PSScriptRoot 'obj\pack'
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
& (Join-Path $PSScriptRoot 'publish.ps1') -Out $staging

Push-Location $PSScriptRoot
try {
    dotnet tool restore
    # Kurulum çağrılarını overlay kendisi karşılıyor (Program.cs), kütüphaneyi araması gereksiz.
    dotnet vpk pack --packId $id --packTitle Reticle --packAuthors dkderler --packVersion $version `
        --runtime win-x64 --packDir $staging --mainExe Reticle.exe --icon Reticle.Overlay\Assets\reticle.ico `
        --outputDir releases --noPortable --skipVeloAppCheck
    if ($LASTEXITCODE -ne 0) { throw 'Paket hazırlanamadı' }
}
finally { Pop-Location }
Get-ChildItem (Join-Path $PSScriptRoot 'releases') -File |
    Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 2) } }
