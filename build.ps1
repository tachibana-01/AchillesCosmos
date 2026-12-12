param([string]$OutputDirectory = 'RELEASE')
$ErrorActionPreference = 'Stop'
$temp = $null
Push-Location -LiteralPath $PSScriptRoot
try {
    $project = Join-Path $PSScriptRoot 'src\AchillesCosmos.csproj'
    [xml]$projectXml = Get-Content -LiteralPath $project -Raw -Encoding UTF8
    $version = $projectXml.Project.PropertyGroup.Version
    $destination = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
    $baseName = "AchillesCosmos-$version-win-x64"
    $zip = Join-Path $destination "$baseName.zip"
    # A new staging directory prevents packaging local .cosmos files or stale runtimes.
    $temp = Join-Path ([IO.Path]::GetTempPath()) ("AchillesCosmos-" + [guid]::NewGuid().ToString('N'))
    $stage = Join-Path $temp 'AchillesCosmos'
    [void][IO.Directory]::CreateDirectory($stage)
    dotnet publish $project --nologo -c Release -r win-x64 --self-contained true -o $stage -warnaserror `
        -p:PublishTrimmed=false -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) { throw 'Self-contained publication failed.' }
    foreach ($required in 'AchillesCosmos.exe','coreclr.dll','PresentationFramework.dll','System.Windows.Forms.dll') {
        if (!(Test-Path -LiteralPath (Join-Path $stage $required))) { throw "Missing $required" }
    }
    Copy-Item -LiteralPath .\LICENSE,.\README.md -Destination $stage
    $licenses = (New-Item -Path (Join-Path $stage 'licenses') -ItemType Directory -Force).FullName
    Copy-Item -LiteralPath .\licenses\dotnet-license.txt,.\licenses\wpf-notices.txt,.\licenses\winforms-notices.txt -Destination $licenses
    $gallery = (New-Item -Path (Join-Path $stage 'docs\gallery') -ItemType Directory -Force).FullName
    foreach ($image in 'studio.png','Nova.png','Meadow.png','NightRail.png') {
        Copy-Item -LiteralPath (Join-Path '.\docs\gallery' $image) -Destination $gallery
    }
    $notices = Join-Path $stage 'THIRD-PARTY-NOTICES.txt'
    if (!(Test-Path -LiteralPath $notices)) {
        $deps = Get-Content -LiteralPath (Join-Path $stage 'AchillesCosmos.deps.json') -Raw -Encoding UTF8 | ConvertFrom-Json
        $pack = $deps.libraries.PSObject.Properties.Name | Where-Object { $_ -match 'Microsoft.NETCore.App.Runtime.win-x64/' } | Select-Object -First 1
        if (!$pack) { throw 'Cannot locate runtime version.' }
        $packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget\packages' }
        $path = Join-Path $packages ('microsoft.netcore.app.runtime.win-x64\' + $pack.Split('/')[-1] + '\THIRD-PARTY-NOTICES.TXT')
        Copy-Item -LiteralPath $path -Destination $notices
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $temporaryZip = Join-Path $temp "$baseName.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($stage,$temporaryZip,[IO.Compression.CompressionLevel]::Optimal,$true)
    Copy-Item -LiteralPath $temporaryZip -Destination $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $baseName.zip" | Set-Content -LiteralPath "$zip.sha256" -Encoding Ascii
    Write-Output $zip
    Write-Output $hash
}
finally {
    if ($temp -and (Test-Path -LiteralPath $temp)) {
        $resolved = (Resolve-Path -LiteralPath $temp).Path
        $parent = (Resolve-Path -LiteralPath ([IO.Path]::GetTempPath())).Path.TrimEnd('\')
        if ([IO.Path]::GetDirectoryName($resolved) -eq $parent -and [IO.Path]::GetFileName($resolved) -match '^AchillesCosmos-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
    Pop-Location
}
