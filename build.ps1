$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

New-Item -ItemType Directory -Force -Path "dist" | Out-Null

Write-Host "1. Compiling Portable EXE (Pixelex_Portable_Windows.exe)..."
& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
  /win32icon:"assets\app.ico" `
  /win32manifest:"src\app.manifest" `
  /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll `
  /r:"$wpf\UIAutomationClient.dll","$wpf\UIAutomationTypes.dll","$wpf\WindowsBase.dll" `
  /out:"dist\Pixelex_Portable_Windows.exe" `
  src\Win32.cs src\Themes.cs src\CursorOverlay.cs src\SettingsForm.cs src\Program.cs
if ($LASTEXITCODE -ne 0) { throw "Portable compilation failed." }

Write-Host "2. Compiling Installer EXE (Pixelex_Setup_Windows.exe)..."
& $csc /nologo /target:winexe /platform:anycpu /optimize+ `
  /win32icon:"assets\app.ico" `
  /win32manifest:"src\app.manifest" `
  /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll `
  /resource:"dist\Pixelex_Portable_Windows.exe,Pixelex.Payload.exe" `
  /out:"dist\Pixelex_Setup_Windows.exe" `
  src\Installer.cs
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed." }

Get-Item "dist\Pixelex_Portable_Windows.exe","dist\Pixelex_Setup_Windows.exe" | Select-Object Name, Length
