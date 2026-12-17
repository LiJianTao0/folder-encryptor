@echo off
chcp 65001 >nul
setlocal
set "CSC=C:\WINDOWS\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [错误] 未找到 .NET Framework 4.0 编译器: %CSC%
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:x86 /win32manifest:"%~dp0app.manifest" /win32icon:"%~dp0app.ico" /out:"%~dp0..\文件夹加密器.exe" "%~dp0Program.cs" "%~dp0FolderCrypto.cs" "%~dp0EncryptForm.cs" "%~dp0DecryptForm.cs" "%~dp0TempDecryptForm.cs" "%~dp0HelpForm.cs" "%~dp0CleanupHelper.cs" "%~dp0Theme.cs" "%~dp0IosControls.cs"
if errorlevel 1 (
  echo [失败] 编译出错
  pause
  exit /b 1
)
echo [成功] 已生成: %~dp0..\文件夹加密器.exe
