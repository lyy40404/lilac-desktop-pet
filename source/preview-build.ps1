param([string]$Out = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
$Out = (Resolve-Path $Out).Path
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @('System.dll','System.Core.dll','System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Net.Http.dll','System.Xml.dll') | ForEach-Object {"/reference:$fx\$_"}
$refs += @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll') | ForEach-Object {"/reference:$fx\WPF\$_"}
$refs += @('Core','Wpf') | ForEach-Object {"/reference:$Out\Microsoft.Web.WebView2.$_.dll"}
$files = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object {$_.FullName}
& "$fx\csc.exe" /nologo /target:exe /main:TransitionPreview /platform:x64 /optimize+ /codepage:65001 "/win32icon:$PSScriptRoot\Lilac.ico" "/out:$Out\FlowPreview.exe" "/resource:$PSScriptRoot\Panel.xaml,Panel.xaml" "/resource:$PSScriptRoot\Tools.xaml,Tools.xaml" "/resource:$PSScriptRoot\SideRun.png,SideRun.png" "/resource:$PSScriptRoot\Turn.png,Turn.png" $refs $files "$PSScriptRoot\..\Preview.cs"
exit $LASTEXITCODE
