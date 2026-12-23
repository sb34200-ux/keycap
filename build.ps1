# 윈도우에 들어 있는 컴파일러만으로 만든다:  powershell -File build.ps1 [-Test]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path; $tmp = Join-Path $here 'tmp'; New-Item -ItemType Directory -Force $tmp | Out-Null
$name = if ($Test) { 'GomiDockTest' } else { 'GomiDock' }
$g = Join-Path $tmp "$name.g.resources"
$w = New-Object System.Resources.ResourceWriter $g
Get-ChildItem (Join-Path $here 'res') -File | ForEach-Object { $m = New-Object System.IO.MemoryStream (, [System.IO.File]::ReadAllBytes($_.FullName)); $w.AddResource('res/' + $_.Name.ToLowerInvariant(), $m) }
$w.Generate(); $w.Close()
@'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <assemblyIdentity version="0.2.0.0" name="GomiDock"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2"><security><requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3"><requestedExecutionLevel level="asInvoker" uiAccess="false"/></requestedPrivileges></security></trustInfo>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"><application><supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/></application></compatibility>
  <application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings><dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/PM</dpiAware><dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2, PerMonitor</dpiAwareness></windowsSettings></application>
</assembly>
'@ | Out-File (Join-Path $tmp 'app.manifest') -Encoding utf8
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'; $out = Join-Path $tmp "$name.exe"
$src = 'App.cs', 'Dock.cs', 'Editor.cs', 'KeyView.cs', 'Shell.cs', 'Sound.cs', 'Store.cs' | ForEach-Object { Join-Path $here $_ }; $def = @()
if ($Test) { $src += Join-Path $here 'Test.cs'; $def = '/define:TEST' }
$refs = 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsBase.dll', 'WPF\UIAutomationTypes.dll', 'WPF\UIAutomationProvider.dll', 'System.Xaml.dll', 'System.dll', 'System.Core.dll', 'Microsoft.CSharp.dll', 'System.Web.Extensions.dll' | ForEach-Object { '/r:' + (Join-Path $fw $_) }
& "$fw\csc.exe" /nologo /codepage:65001 /utf8output /target:winexe /platform:anycpu /optimize+ /warn:3 /nowarn:0649,0169 $def "/out:$out" "/win32icon:$(Join-Path $here 'res\app.ico')" "/win32manifest:$(Join-Path $tmp 'app.manifest')" "/resource:$g,$name.g.resources" $refs $src
if ($LASTEXITCODE -ne 0) { exit 1 }
'{0}  {1:N1}MB' -f $out, ((Get-Item $out).Length / 1MB)
