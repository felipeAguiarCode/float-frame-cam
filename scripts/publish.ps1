[CmdletBinding()]
param(
    [string]$InnoCompiler,
    [switch]$CollectCoverage,
    [switch]$ReleaseAssets
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).ProviderPath
$dist = [IO.Path]::GetFullPath((Join-Path $root 'dist'))
$solution = Join-Path $root 'FloatFrameCam.slnx'
$project = Join-Path $root 'src/FloatFrameCam.App/FloatFrameCam.App.csproj'
$zipName = 'FloatFrameCam-win-x64.zip'
$setupName = 'FloatFrameCam-Setup.exe'
$markerName = '.floatframecam-publish'
$marker = Join-Path $dist $markerName

function Invoke-Checked {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Program retornou código $LASTEXITCODE."
    }
}

function Assert-PlainTree {
    param([System.IO.FileSystemInfo]$Item)
    if ($Item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        throw "A publicação recusa links e junctions dentro de dist. Caminho: $($Item.FullName)"
    }
    if ($Item.PSIsContainer) {
        Get-ChildItem -LiteralPath $Item.FullName -Force | ForEach-Object { Assert-PlainTree $_ }
    }
}

function Find-InnoCompiler {
    if ($InnoCompiler) {
        $resolved = Get-Item -LiteralPath $InnoCompiler
        if ($resolved.PSIsContainer -or $resolved.Name -ine 'ISCC.exe') {
            throw 'Informe o caminho do executável ISCC.exe.'
        }
        return $resolved.FullName
    }
    $command = Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    foreach ($base in @(${env:ProgramFiles(x86)}, $env:ProgramFiles, (Join-Path $env:LOCALAPPDATA 'Programs'))) {
        if (!$base) { continue }
        foreach ($version in @('7', '6')) {
            $candidate = Join-Path $base "Inno Setup $version/ISCC.exe"
            if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
        }
    }
}

if ($env:OS -ne 'Windows_NT') { throw 'Execute a publicação no Windows.' }
$dotnet = (Get-Command dotnet -CommandType Application).Source
$iscc = Find-InnoCompiler
if ([IO.Path]::GetDirectoryName($dist) -ine $root -or [IO.Path]::GetFileName($dist) -ine 'dist') {
    throw 'O diretório de distribuição precisa ser dist na raiz do repositório.'
}

Push-Location -LiteralPath $root
try {
    if (Test-Path -LiteralPath $dist) {
        $existing = Get-Item -LiteralPath $dist -Force
        Assert-PlainTree $existing
        if (!$existing.PSIsContainer) { throw 'dist existe e não é um diretório.' }
        if ((Get-ChildItem -LiteralPath $dist -Force | Select-Object -First 1) -and
            !(Test-Path -LiteralPath $marker -PathType Leaf)) {
            throw 'dist contém arquivos sem o marcador do script. Mova os arquivos para outro local antes de publicar.'
        }
    }

    Invoke-Checked $dotnet @('--version')
    $version = Invoke-Checked $dotnet @('msbuild', $project, '-nologo', '-p:Configuration=Release', '-getProperty:Version')
    Invoke-Checked $dotnet @('restore', $solution, '--locked-mode')
    Invoke-Checked $dotnet @('build', $solution, '-c', 'Release', '--no-restore')
    $tests = @('test', $solution, '-c', 'Release', '--no-build')
    if ($CollectCoverage) { $tests += @('--collect', 'XPlat Code Coverage') }
    Invoke-Checked $dotnet $tests
    if (Test-Path -LiteralPath $dist) {
        Assert-PlainTree (Get-Item -LiteralPath $dist -Force)
        Get-ChildItem -LiteralPath $dist -Force | Where-Object Name -ne $markerName | ForEach-Object {
            if (![IO.Path]::GetFullPath($_.FullName).StartsWith($dist + [IO.Path]::DirectorySeparatorChar,
                [StringComparison]::OrdinalIgnoreCase)) { throw 'Caminho fora de dist.' }
            Remove-Item -LiteralPath $_.FullName -Recurse -Force
        }
    } else {
        [void][IO.Directory]::CreateDirectory($dist)
    }
    [IO.File]::WriteAllText($marker, 'Float Frame Cam generated output')

    Invoke-Checked $dotnet @('publish', $project, '-c', 'Release', '-r', 'win-x64',
        '--self-contained', 'true', '-p:PublishTrimmed=false', '-p:PublishSingleFile=false',
        '-p:RestoreLockedMode=true', '-o', $dist)

    foreach ($name in @('FloatFrameCam.exe', 'FloatFrameCam.dll', 'FloatFrameCam.deps.json',
        'FloatFrameCam.runtimeconfig.json', 'FloatFrameCam.Core.dll', 'coreclr.dll',
        'PresentationFramework.dll', 'Microsoft.Windows.SDK.NET.dll', 'WinRT.Runtime.dll')) {
        if (!(Test-Path -LiteralPath (Join-Path $dist $name) -PathType Leaf)) {
            throw "Arquivo obrigatório ausente na publicação: $name"
        }
    }
    $readmeIcon = 'src/FloatFrameCam.App/Resources/app-icon.png'
    $readme = [IO.File]::ReadAllText((Join-Path $root 'README.md'))
    $readme = $readme.Replace(('src="' + $readmeIcon + '"'), 'src="app-icon.png"')
    Copy-Item -LiteralPath (Join-Path $root $readmeIcon) -Destination (Join-Path $dist 'app-icon.png')
    [IO.File]::WriteAllText((Join-Path $dist 'README.md'), $readme)

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $portable = @(Get-ChildItem -LiteralPath $dist -Recurse -File -Force |
        Where-Object Name -notin @($markerName, $zipName, $setupName))
    $zip = Join-Path $dist $zipName
    $archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in $portable) {
            $relative = $file.FullName.Substring($dist.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $relative)
        }
    } finally { $archive.Dispose() }

    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        if (!$archive.GetEntry('FloatFrameCam.exe') -or $archive.Entries.Count -ne $portable.Count) {
            throw 'O ZIP portátil não corresponde à publicação.'
        }
    } finally { $archive.Dispose() }

    Write-Host "PASS  $(Join-Path $dist 'FloatFrameCam.exe')"
    Write-Host "PASS  $zip ($($portable.Count) arquivos)"
    if ($iscc) {
        $staging = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ("FloatFrameCam-" + [Guid]::NewGuid())))
        try {
            [IO.Compression.ZipFile]::ExtractToDirectory($zip, $staging.FullName)
            Invoke-Checked $iscc @('/Q', "/DPortableDir=$($staging.FullName)", "/DAppVersion=$version", "/O$dist",
                (Join-Path $root 'installer/FloatFrameCam.iss'))
            $setup = Join-Path $dist $setupName
            if (!(Test-Path -LiteralPath $setup -PathType Leaf)) {
                throw 'O compilador não gerou FloatFrameCam-Setup.exe.'
            }
            Write-Host "PASS  $setup"
        } finally {
            # O staging foi criado pelo script e preenchido apenas pelo ZIP recém-gerado.
            Assert-PlainTree (Get-Item -LiteralPath $staging.FullName)
            $temporaryRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
            if ([IO.Path]::GetDirectoryName($staging.FullName) -ine $temporaryRoot -or
                $staging.Name -notlike 'FloatFrameCam-*') { throw 'Staging fora do diretório temporário esperado.' }
            Remove-Item -LiteralPath $staging.FullName -Recurse -Force
        }
    } else {
        Write-Host 'BLOCKED  FloatFrameCam-Setup.exe (ISCC.exe indisponível).'
    }
    if ($ReleaseAssets) {
        $baseName = "FloatFrameCam-$version-windows-x64"
        $releaseZip = Join-Path $dist "$baseName.zip"
        Copy-Item -LiteralPath $zip -Destination $releaseZip
        Write-Host "PASS  $releaseZip"
        if ($iscc) {
            $releaseInstaller = Join-Path $dist "$baseName.exe"
            Copy-Item -LiteralPath $setup -Destination $releaseInstaller
            Write-Host "PASS  $releaseInstaller"
        }
    }
} finally {
    Pop-Location
}
