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
  /out:"$root\dist\SfbTrainerHost.exe" "$root\src\host\SfbTrainerHost.cs" "$root\src\host\BladeTrainer.cs" "$root\src\host\ApocalypseTrainer.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o trainer (código $LASTEXITCODE). Feche o trainer antes de compilar." }

$csc32 = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& $csc32 /nologo /target:exe /platform:x86 /optimize+ `
  /out:"$root\dist\RanchSteamAchievements.exe" "$root\src\host\RanchSteamAchievements.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar as conquistas do Battle Ranch (código $LASTEXITCODE)." }

Copy-Item "$root\ui\assets\steam_api.dll" "$root\dist\steam_api.dll" -Force
Copy-Item "$root\ui\assets\steam_appid.txt" "$root\dist\steam_appid.txt" -Force
foreach ($mode in @("ranch", "fnr")) {
  $dir = "$root\dist\achievements\$mode"
  New-Item -ItemType Directory -Force $dir | Out-Null
  Copy-Item "$root\ui\assets\steam_api.dll" "$dir\steam_api.dll" -Force
  $src = if ($mode -eq "fnr") { "$root\ui\assets\appid_674520.txt" } else { "$root\ui\assets\appid_340070.txt" }
  Copy-Item $src "$dir\steam_appid.txt" -Force
}

Write-Host "Build concluido com sucesso em $root\dist"

$bladeDir = "$root\dist\blade"
& $csc /nologo /target:library /out:"$bladeDir\BladeRuntime.dll" "$root\src\blade\BladeRuntime.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os controles do Blade Assault." }
& $csc /nologo /target:exe /r:"$bladeDir\Mono.Cecil.dll" /r:System.Core.dll /out:"$bladeDir\BladePatcher.exe" "$root\src\blade\BladePatcher.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o instalador do Blade Assault." }

$apocManaged = "D:\SteamLibrary\steamapps\common\Apocalypse\Apocalypse_Data\Managed"
$apocDir = "$root\dist\apocalypse"
& $csc32 /nologo /noconfig /nostdlib+ /target:library /r:"$apocManaged\mscorlib.dll" /r:"$apocManaged\System.dll" /r:"$apocManaged\UnityEngine.dll" /r:"$apocManaged\Assembly-CSharp.dll" /out:"$apocDir\ApocalypseRuntime.dll" "$root\src\apocalypse\ApocalypseRuntime.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar os controles do Apocalypse." }
& $csc32 /nologo /target:exe /r:"$apocDir\Mono.Cecil.dll" /r:System.Core.dll /out:"$apocDir\ApocalypsePatcher.exe" "$root\src\apocalypse\ApocalypsePatcher.cs"
if ($LASTEXITCODE -ne 0) { throw "Falha ao compilar o instalador do Apocalypse." }
