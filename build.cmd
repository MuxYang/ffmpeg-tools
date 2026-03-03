@echo off
REM Multi-platform build script for FFmpeg Tools (Batch version)
REM This script builds and packages the application for multiple platforms

setlocal enabledelayedexpansion

REM Default arguments
set "RUNTIME=all"
set "CONFIGURATION=Release"
set "OUTPUT_DIR=publish"
set "COMPRESS=0"

REM Parse arguments
:parse_args
if "%~1"=="" goto args_done
if "%~1"=="--runtime" (
    set "RUNTIME=%~2"
    shift
    shift
    goto parse_args
)
if "%~1"=="--config" (
    set "CONFIGURATION=%~2"
    shift
    shift
    goto parse_args
)
if "%~1"=="--output" (
    set "OUTPUT_DIR=%~2"
    shift
    shift
    goto parse_args
)
if "%~1"=="--compress" (
    set "COMPRESS=1"
    shift
    goto parse_args
)
if "%~1"=="/?" (
    echo FFmpeg Tools Multi-Platform Build Script
    echo.
    echo Usage: build.cmd [options]
    echo.
    echo Options:
    echo   --runtime RUNTIME      Target runtime: win-x64, win-x86, win-arm64, linux-x64, linux-arm, linux-arm64, osx-x64, osx-arm64, or all (default: all)
    echo   --config CONFIG        Build configuration: Debug or Release (default: Release)
    echo   --output DIR           Output directory (default: publish)
    echo   --compress             Create ZIP archives for each build
    echo.
    echo Examples:
    echo   build.cmd
    echo   build.cmd --runtime win-x64
    echo   build.cmd --runtime all --compress
    goto end
)
shift
goto parse_args

:args_done
REM Ensure output directory exists
if not exist "%OUTPUT_DIR%" mkdir "%OUTPUT_DIR%"

echo.
echo ========================================
echo FFmpeg Tools Multi-Platform Build Script
echo ========================================
echo Configuration: %CONFIGURATION%
echo Output Directory: %OUTPUT_DIR%
echo.

REM Determine which runtimes to build
if "%RUNTIME%"=="all" (
    set "RUNTIMES=win-x64 win-x86 win-arm64 linux-x64 linux-arm linux-arm64 osx-x64 osx-arm64"
) else (
    set "RUNTIMES=%RUNTIME%"
)

echo Selected Runtimes:
for %%R in (%RUNTIMES%) do (
    echo   - %%R
)
echo.

set "SUCCESS_COUNT=0"
set "FAILURE_COUNT=0"

REM Build for each runtime
for %%R in (%RUNTIMES%) do (
    call :build_runtime %%R
)

REM Display summary
echo.
echo ========================================
echo Build Summary:
echo   Successful: %SUCCESS_COUNT%
echo   Failed: %FAILURE_COUNT%
echo Output location: %OUTPUT_DIR%
echo Build complete!
echo ========================================

if %FAILURE_COUNT% gtr 0 exit /b 1
exit /b 0

:build_runtime
set "RUNTIME=%~1"
echo Building for %RUNTIME%...

set "OUTPUT_PATH=%OUTPUT_DIR%\%RUNTIME%"

REM Remove previous build directory
if exist "%OUTPUT_PATH%" rmdir /s /q "%OUTPUT_PATH%"

REM Run dotnet publish
dotnet publish FFmpegTools.csproj ^
    -c %CONFIGURATION% ^
    -r %RUNTIME% ^
    -o "%OUTPUT_PATH%" ^
    --self-contained

if %ERRORLEVEL% equ 0 (
    echo [SUCCESS] Built successfully for %RUNTIME%
    set /a "SUCCESS_COUNT+=1"
    
    if %COMPRESS% equ 1 (
        echo   Compressing to FFmpegTools-%RUNTIME%.zip...
        REM Note: Using PowerShell for compression as native batch lacks zip capability
        powershell -NoProfile -Command "Compress-Archive -Path '%OUTPUT_PATH%' -DestinationPath '%OUTPUT_DIR%\FFmpegTools-%RUNTIME%.zip' -CompressionLevel Optimal -Force"
        if !ERRORLEVEL! equ 0 (
            echo [SUCCESS] Compressed
        )
    )
) else (
    echo [ERROR] Failed to build for %RUNTIME%
    set /a "FAILURE_COUNT+=1"
)
echo.
exit /b 0

:end
endlocal
