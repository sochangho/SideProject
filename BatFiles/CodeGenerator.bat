@echo off
setlocal

pushd "%~dp0"
for %%I in ("%~dp0..") do set "PROJECT_ROOT=%%~fI"

start /wait "" "%PROJECT_ROOT%\Tool\CodeGenerator\bin\CodeGenerator.exe" "%PROJECT_ROOT%\Excel"
if errorlevel 1 goto failed

copy /Y "TableModel.cs" "%PROJECT_ROOT%\Tool\Common\Data\TableModel.cs" >nul
if errorlevel 1 goto failed

copy /Y "TableModel.cs" "%PROJECT_ROOT%\GameClient\Assets\Scripts\Common\Data\TableModel.cs" >nul
if errorlevel 1 goto failed

copy /Y "TableModel.cs" "%PROJECT_ROOT%\WebServer\Common\Data\TableModel.cs" >nul
if errorlevel 1 goto failed

echo Code and static data manager copied successfully.
popd
exit /b 0

:failed
echo Code generation or file copy failed.
popd
exit /b 1
