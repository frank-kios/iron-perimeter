@echo off
rem Double-click to import, test and build the Android debug APK. Logs: Builds\logs\latest-summary.txt
cd /d "%~dp0\.."
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-android.ps1" %*
