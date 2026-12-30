@echo off
setlocal
set "APP=%LOCALAPPDATA%\Programs\Smart Clipboard\SmartClipboard.exe"
if not exist "%APP%" (
  echo Install Smart Clipboard using SmartClipboard-1.0.1.msi first.
  pause
  exit /b 1
)
start "" /wait "%APP%" --check
exit /b %errorlevel%
