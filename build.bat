@echo off
chcp 65001 >nul
title ISFP-Connect Installer Builder

setlocal enabledelayedexpansion

set PROJ_DIR=%~dp0
set RELEASE_DIR=F:\Project\ISFP\ISFP-Connect\build\release\ISFP-Connect
set TMP_DIR=%PROJ_DIR%build_tmp

echo ===================================================
echo  ISFP-Connect 安装程序构建工具 (WPF + ZIP)
echo ===================================================
echo.

if not exist "%PROJ_DIR%ISFPInstaller.csproj" (
    echo [错误] 未找到项目文件
    exit /b 1
)

if not exist "%RELEASE_DIR%" (
    echo [错误] 未找到打包后的程序目录
    echo   请先执行: cd /d F:\Project\ISFP\ISFP-Connect ^&^& python scripts/build_app.py --build
    exit /b 1
)

if exist "%TMP_DIR%" rmdir /s /q "%TMP_DIR%"
mkdir "%TMP_DIR%"

REM ---- 1. 编译并发布卸载器 ----
echo [1/4] 编译卸载器...
dotnet publish "%PROJ_DIR%ISFPInstaller.csproj" -c Release -p:UninstallerOnly=true -o "%TMP_DIR%\uninst_pub" --self-contained true -p:DebugType=none -p:PublishSingleFile=true
if errorlevel 1 (
    echo [错误] 卸载器发布失败
    rmdir /s /q "%TMP_DIR%"
    exit /b 1
)
if not exist "%PROJ_DIR%uninst" mkdir "%PROJ_DIR%uninst"
copy /y "%TMP_DIR%\uninst_pub\ISFP-Uninstaller.exe" "%PROJ_DIR%uninst\ISFP-Uninstaller.exe" >nul
echo   [OK] 卸载器编译成功

REM ---- 2. 编译并发布单文件安装器，内嵌卸载器 ----
echo [2/4] 编译安装程序...
dotnet build "%PROJ_DIR%ISFPInstaller.csproj" -c Release
if errorlevel 1 (
    echo [错误] 编译失败
    exit /b 1
)
dotnet publish "%PROJ_DIR%ISFPInstaller.csproj" -c Release -o "%TMP_DIR%" --self-contained true -p:DebugType=none -p:PublishSingleFile=true
if errorlevel 1 (
    echo [错误] 发布失败
    rmdir /s /q "%TMP_DIR%"
    exit /b 1
)
echo   [OK] 编译成功，卸载器已内嵌

REM ---- 3. 用 ZIP 压缩程序数据并嵌入 ----
echo [3/4] 压缩程序数据 (ZIP)...
powershell -NoProfile -Command "Compress-Archive -Path '%RELEASE_DIR%\*' -DestinationPath '%TMP_DIR%\data.zip' -CompressionLevel Optimal -Force"
if errorlevel 1 (
    echo [错误] ZIP 压缩失败
    rmdir /s /q "%TMP_DIR%"
    exit /b 1
)

REM 用 PowerShell 写入纯字节标记（无换行符）
powershell -NoProfile -Command "[System.IO.File]::WriteAllBytes('%TMP_DIR%\startmark.bin', [System.Text.Encoding]::UTF8.GetBytes('ISFP_ZIP_START'))"
powershell -NoProfile -Command "[System.IO.File]::WriteAllBytes('%TMP_DIR%\endmark.bin', [System.Text.Encoding]::UTF8.GetBytes('ISFP_ZIP_END'))"

REM 拼接：exe + start标记 + ZIP数据 + end标记
copy /b "%TMP_DIR%\ISFP-Connect-Installer.exe" + "%TMP_DIR%\startmark.bin" + "%TMP_DIR%\data.zip" + "%TMP_DIR%\endmark.bin" "%TMP_DIR%\ISFP-Connect-Installer.exe" >nul
echo   [OK] ZIP 数据已嵌入

if not exist "%PROJ_DIR%build" mkdir "%PROJ_DIR%build"
copy /y "%TMP_DIR%\ISFP-Connect-Installer.exe" "%PROJ_DIR%build\ISFP-Connect-Installer.exe" >nul

REM ---- 4. 清理临时文件 ----
echo [4/4] 清理临时文件...
if exist "%TMP_DIR%" rmdir /s /q "%TMP_DIR%"
if exist "%PROJ_DIR%bin" rmdir /s /q "%PROJ_DIR%bin"
if exist "%PROJ_DIR%obj" rmdir /s /q "%PROJ_DIR%obj"
echo   [OK] 清理完成

echo.
echo ===================================================
echo  🎉 构建完成！
echo ===================================================
echo.
echo   安装程序: %PROJ_DIR%build\ISFP-Connect-Installer.exe
for %%F in ("%PROJ_DIR%build\ISFP-Connect-Installer.exe") do (
    set SIZE=%%~zF
    set /a SIZE_MB=!SIZE! / 1048576
    echo   文件大小: !SIZE_MB! MB
)
echo.
echo   ⚡ Zip压缩完成
echo   ⚡ 单文件 exe，无需 .NET 运行时
echo   ⚡ 卸载器已内嵌，安装时释放到安装目录 uninst 子目录
echo.
pause
