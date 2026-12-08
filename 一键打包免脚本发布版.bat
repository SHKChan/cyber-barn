@echo off
chcp 65001 >nul
setlocal EnableExtensions
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"
set "OUT=%ROOT%\dist"
set "EXE=%OUT%\CyberBarn.exe"

echo ============================================================
echo   赛博牛棚 CyberBarn v2 · 一键打包
echo ============================================================

rem ---- 结束正在运行的旧版本，避免 exe 被占用导致覆盖失败
tasklist /FI "IMAGENAME eq CyberBarn.exe" 2>nul | find /I "CyberBarn.exe" >nul
if not errorlevel 1 (
    echo [提示] 检测到赛博牛棚正在运行，先将其关闭…
    taskkill /IM CyberBarn.exe /F >nul 2>nul
    timeout /t 1 /nobreak >nul
)

if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%"

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [错误] 未找到 Windows 内置 .NET Framework 4.x 编译器。
    pause
    exit /b 1
)

set "WPF=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF"
if not exist "%WPF%\PresentationFramework.dll" set "WPF=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\WPF"

set "ICON_ARG="
if exist "%ROOT%\assets\icon.ico" set ICON_ARG=/win32icon:"%ROOT%\assets\icon.ico"
set "MANIFEST_ARG="
if exist "%ROOT%\src\app.manifest" set MANIFEST_ARG=/win32manifest:"%ROOT%\src\app.manifest"

echo 正在编译 dist\CyberBarn.exe …
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /utf8output /codepage:65001 ^
  /out:"%EXE%" %ICON_ARG% %MANIFEST_ARG% ^
  /reference:"%WPF%\PresentationFramework.dll" ^
  /reference:"%WPF%\PresentationCore.dll" ^
  /reference:"%WPF%\WindowsBase.dll" ^
  /reference:System.Xaml.dll ^
  /reference:System.Core.dll ^
  /reference:System.Windows.Forms.dll ^
  /reference:System.Drawing.dll ^
  /reference:System.Web.Extensions.dll ^
  "%ROOT%\src\*.cs"

if errorlevel 1 (
    echo.
    echo [错误] 编译失败！请把上面的报错发给开发者。
    pause
    exit /b 1
)

echo 正在复制资源…
if exist "%ROOT%\assets" xcopy /e /i /q /y "%ROOT%\assets" "%OUT%\assets" >nul
if exist "%ROOT%\engine" xcopy /e /i /q /y "%ROOT%\engine" "%OUT%\engine" >nul
if exist "%ROOT%\docs" xcopy /e /i /q /y "%ROOT%\docs" "%OUT%\docs" >nul
if exist "%ROOT%\sounds" xcopy /e /i /q /y "%ROOT%\sounds" "%OUT%\sounds" >nul
if exist "%ROOT%\README.md" copy /y "%ROOT%\README.md" "%OUT%\README.md" >nul

rem ---- 杀毒软件检查：编译出的 exe 如果几秒内消失，说明被隔离了
timeout /t 3 /nobreak >nul
if not exist "%EXE%" goto :quarantined

echo.
echo [完成] 发布版已生成到：
echo   %OUT%
echo 把整个 dist 文件夹打包发给别人，双击 CyberBarn.exe 即可使用。
echo.
pause
exit /b 0

:quarantined
echo.
echo ============================================================
echo [警告] CyberBarn.exe 刚生成就被删除了 —— 被杀毒软件隔离了。
echo ============================================================
echo  原因：本机现场编译的 exe 没有数字签名、没有下载信誉，
echo  Windows Defender 的机器学习规则偶尔会把这类小工具误报成
echo  Trojan:Win32/Wacatac.B!ml 之类并直接删除（源码完全公开，可自查）。
echo.
echo  查看是谁删的（管理员 PowerShell）：
echo    Get-MpThreatDetection ^| Select-Object -Last 3 ^| Format-List
echo.
echo  解决办法（任选其一）：
echo   1. Windows 安全中心 → 病毒和威胁防护 → 保护历史记录
echo      找到 CyberBarn.exe → 操作 → 还原 / 允许在设备上
echo   2. 把本文件夹加入排除项（管理员 PowerShell）：
echo      Add-MpPreference -ExclusionPath "%ROOT%"
echo   3. 若是 360 / 火绒 / 腾讯电脑管家，在其「隔离区 / 信任区」恢复并添加信任
echo  处理后重新运行本脚本即可。
echo.
pause
exit /b 2
