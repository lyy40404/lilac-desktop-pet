param(
    [string]$Sheet = (Join-Path $env:USERPROFILE '.codex\pets\gpt-pet\spritesheet.webp'),
    [string]$Out = (Join-Path $PSScriptRoot 'generated')
)
$ErrorActionPreference = 'Stop'
$Sheet = (Resolve-Path -LiteralPath $Sheet).Path
if (Test-Path -LiteralPath $Out) { throw 'Use a new output folder.' }
$Out = (New-Item -Type Directory -Path $Out).FullName
$build = (New-Item -Type Directory -Path (Join-Path $Out 'build')).FullName
$model = (New-Item -Type Directory -Path (Join-Path $Out 'Live2D')).FullName
$raw = Join-Path $build 'sheet.bgra'
$tool = Join-Path $build 'TextureRig.exe'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll') | ForEach-Object {"/reference:$fx\WPF\$_"}
& "$fx\csc.exe" /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 "/reference:$fx\System.Xaml.dll" $refs "/out:$tool" "$PSScriptRoot\TextureRig.cs"
if ($LASTEXITCODE) { throw 'TextureRig compilation failed' }
& ffmpeg -v error -i $Sheet -frames:v 1 -pix_fmt bgra -f rawvideo $raw
if ($LASTEXITCODE -or (Get-Item $raw).Length -ne (1536*2288*4)) { throw 'Expected the original 1536x2288 atlas' }
& $tool $raw $model
if ($LASTEXITCODE) { throw 'TextureRig failed' }
& python -B "$PSScriptRoot\SpriteBind.py" $model
if ($LASTEXITCODE) { throw 'Model compilation failed' }
Write-Output $model
