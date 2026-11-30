# Builds the game for Android and installs + launches it on the USB-connected phone.
# Usage:  .\Tools\deploy-android.ps1            (release build)
#         .\Tools\deploy-android.ps1 -Dev       (development build: profiler, logs)
#         .\Tools\deploy-android.ps1 -Clean     (full rebuild, much slower; works with -Dev too)
# Use -Clean after big script or prefab changes, or when the game crashes at start with "file is corrupted".
# Close the Unity Editor first: batch mode cannot open a project that is already open.
param([switch]$Dev, [switch]$Clean)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$version = (Select-String "$project\ProjectSettings\ProjectVersion.txt" -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
$log = "$project\Logs\android_build.log"

$unityArgs = @('-batchmode', '-projectPath', "`"$project`"", '-buildTarget', 'Android',
          '-executeMethod', 'RecruitRush.EditorTools.ProjectSetup.BuildAndroidBatch', '-logFile', "`"$log`"")
if ($Dev) { $unityArgs += '-devbuild' }
if ($Clean) { $unityArgs += '-cleanbuild' }

Write-Host "Building with Unity $version ..."
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru
Select-String $log -Pattern 'error CS|\[SETUP\]|CommandInvokationFailure|Exception:' | ForEach-Object { $_.Line }
if ($p.ExitCode -ne 0) { Write-Host "FAILED (exit $($p.ExitCode)). Full log: $log"; exit $p.ExitCode }
Write-Host "Done: installed and launched on the phone."
