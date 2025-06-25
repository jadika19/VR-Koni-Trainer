!include "MUI2.nsh"

Name "VR-Koni-Trainer"
Outfile "VR-Koni-Trainer-Installer.exe"
InstallDir "$PROGRAMFILES\VR-Koni-Trainer"
RequestExecutionLevel admin

!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "German"

Section "Install"

  SetOutPath "$INSTDIR"
  File /r "..\build_release\Build\*.*"

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortCut "$DESKTOP\VR-Koni-Trainer.lnk" "$INSTDIR\vr-koni-trainer.exe"

SectionEnd

Section "Uninstall"

  Delete "$DESKTOP\VR-Koni-Trainer.lnk"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir /r "$INSTDIR"

SectionEnd