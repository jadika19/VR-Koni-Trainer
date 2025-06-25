# Erstellt einen Ornder im eigentlichen Projektpfad
mkdir build_release

# Setze kurze, jobspezifische Build-Umgebung
$buildPath = "C:\TEMP_CI\$env:CI_JOB_ID"
$projectPath = "$buildPath\build"
New-Item -ItemType Directory -Force -Path $projectPath

# Kopiere Projekt in kurzen Pfad
Copy-Item -Path . -Destination $projectPath -Recurse

# Wechsle in neues Projektverzeichnis
Set-Location $projectPath\vr-koni-trainer

mkdir build_release\Build

Copy-Item .\build\* -Recurse -Destination .\build_release\Build

# NSIS-Installer erstellen
& "C:\Program Files (x86)\NSIS\makensis.exe" .\installer\installer.nsi

Copy-Item .\installer\VR-Koni-Trainer-Installer.exe -Destination .\build_release
Copy-Item .\build_release\* -Recurse -Destination $env:CI_PROJECT_DIR\build_release\
Set-Location $env:CI_PROJECT_DIR
Remove-Item -Path $buildPath -Recurse -Force