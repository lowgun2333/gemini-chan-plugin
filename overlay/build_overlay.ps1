$ErrorActionPreference = 'Stop'

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpfDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$fxDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$pluginRoot = Split-Path -Parent $scriptDir
$src = Join-Path $scriptDir 'GeminiChanOverlay.cs'
$outExe = Join-Path $pluginRoot 'bin\GeminiChanOverlay.exe'

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $outExe) | Out-Null

& $csc `
  /nologo `
  /target:winexe `
  /optimize+ `
  /utf8output `
  "/out:$outExe" `
  "/reference:$wpfDir\PresentationFramework.dll" `
  "/reference:$wpfDir\PresentationCore.dll" `
  "/reference:$wpfDir\WindowsBase.dll" `
  "/reference:$fxDir\System.Drawing.dll" `
  "/reference:$fxDir\System.Xaml.dll" `
  "/reference:$fxDir\System.Web.Extensions.dll" `
  $src

if ($LASTEXITCODE -ne 0) {
  throw "Compilation failed with exit code $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Output ("Compiled OK: " + $info.FullName + " (" + $info.Length + " bytes)")
