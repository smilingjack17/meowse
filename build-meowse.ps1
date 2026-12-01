param(
    [string]$OutputPath = (Join-Path $PSScriptRoot 'work\meowse.exe'),
    [switch]$Test,
    [string]$PreviewPath,
    [string]$FramesPath,
    [switch]$TransparentFrames
)

$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$references = @(
    "/reference:$framework\WPF\WindowsBase.dll"
    "/reference:$framework\WPF\PresentationCore.dll"
    "/reference:$framework\WPF\PresentationFramework.dll"
    '/reference:System.Xaml.dll'
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
)
$sources = (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File).FullName
$options = '/nologo', '/unsafe', '/platform:x64', '/codepage:65001', '/optimize+'
$art = Join-Path $PSScriptRoot 'src\art\kedi.png'
$options += "/resource:$art,Meowse.Kedi"
$icon = Join-Path $PSScriptRoot 'src\meowse.ico'
if (Test-Path -LiteralPath $icon) { $options += "/win32icon:$icon" }
$scratch = Join-Path $PSScriptRoot 'work'
New-Item -ItemType Directory -Path $scratch -Force | Out-Null

if ($Test) {
    $testOutput = Join-Path $scratch 'MeowseTests.exe'
    $testSource = Join-Path $PSScriptRoot 'tests\MeowseTests.cs'
    & $compiler @options @references '/target:exe' '/main:Meowse.MeowseTests' "/out:$testOutput" @sources $testSource
    if ($LASTEXITCODE -ne 0) { throw "Test compilation failed ($LASTEXITCODE)." }
    if ($PreviewPath) { & $testOutput $PreviewPath } else { & $testOutput }
    if ($LASTEXITCODE -ne 0) { throw "Tests failed ($LASTEXITCODE)." }
}

if ($FramesPath) {
    $previewOutput = Join-Path $scratch 'MeowsePreview.exe'
    $previewSource = Join-Path $PSScriptRoot 'tools\MeowsePreview.cs'
    & $compiler @options @references '/target:exe' '/main:Meowse.MeowsePreview' "/out:$previewOutput" @sources $previewSource
    if ($LASTEXITCODE -ne 0) { throw "Preview compilation failed ($LASTEXITCODE)." }
    $previewArguments = @($FramesPath)
    if ($TransparentFrames) { $previewArguments += '--transparent' }
    & $previewOutput @previewArguments
    if ($LASTEXITCODE -ne 0) { throw "Preview export failed ($LASTEXITCODE)." }
}

$application = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
& $compiler @options @references '/target:winexe' '/main:Meowse.Program' "/out:$application" @sources
if ($LASTEXITCODE -ne 0) { throw "Application compilation failed ($LASTEXITCODE)." }
