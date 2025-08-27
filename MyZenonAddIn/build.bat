@echo off
echo Building MyZenonAddIn for ZENON COPADATA...
echo.

REM Check if Visual Studio Build Tools are available
where msbuild >nul 2>&1
if %errorlevel% neq 0 (
    echo ERROR: MSBuild not found. Please install Visual Studio Build Tools or full Visual Studio.
    echo You can download it from: https://visualstudio.microsoft.com/downloads/
    pause
    exit /b 1
)

REM Build the project
echo Building project...
msbuild MyZenonAddIn.csproj /p:Configuration=Release /p:Platform="Any CPU" /verbosity:minimal

if %errorlevel% equ 0 (
    echo.
    echo Build completed successfully!
    echo Output location: bin\Release\
    echo.
    echo The add-in package (.scadaAddIn) will be created by the ZENON build system.
    echo To install, copy the package to your ZENON add-ins directory.
) else (
    echo.
    echo Build failed! Please check the error messages above.
)

pause