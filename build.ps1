$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$m = "D:\SteamLibrary\steamapps\common\Super Farming Boy\SFB_Data\Managed"
$root = $PSScriptRoot

& $csc /nologo /noconfig /target:library /platform:x64 /optimize+ /nostdlib+ `
  /r:"$m\mscorlib.dll" `
  /r:"$m\netstandard.dll" `
  /r:"$m\System.dll" `
  /r:"$m\System.Core.dll" `
  /r:"$m\Assembly-CSharp.dll" `
  /r:"$m\UnityEngine.CoreModule.dll" `
  /r:"$m\UnityEngine.JSONSerializeModule.dll" `
  /r:"$m\UnityEngine.IMGUIModule.dll" `
  /r:"$m\UnityEngine.TextRenderingModule.dll" `
  /r:"$m\UnityEngine.UI.dll" `
  /out:"$root\dist\SfbTrainerBridge.dll" "$root\src\bridge\SfbTrainerBridge.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar a ponte (código $LASTEXITCODE)." }

$icoArg = @()
$icoPath = "$root\ui\assets\app.ico"
if (Test-Path $icoPath) { $icoArg = @("/win32icon:$icoPath") }

& $csc /nologo /target:winexe /platform:x64 /optimize+ @icoArg `
  /r:System.dll `
  /r:System.Core.dll `
  /r:System.Drawing.dll `
  /r:System.Windows.Forms.dll `
  /r:System.Web.Extensions.dll `
  /out:"$root\dist\SfbTrainerHost.exe" "$root\src\host\SfbTrainerHost.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o trainer (código $LASTEXITCODE). Feche o trainer antes de compilar." }

Write-Host "Build concluido com sucesso em $root\dist"
