@echo off
setlocal
cd /d "%~dp0"
node "%~dp0source\github.cjs" %1
if not "%~1"=="--check" pause
