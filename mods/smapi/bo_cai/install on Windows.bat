@echo off
setlocal enabledelayedexpansion

REM Ban Viet hoa AowVN: doi bang ma sang UTF-8 de hien chu co dau. Phan logic giu nguyen cua SMAPI.
REM Khong dung dau cham than trong cac dong echo (enabledelayedexpansion se nuot mat).
chcp 65001 >nul 2>nul

SET installerDir="%~dp0"

REM make sure we're not running within a zip folder
REM The error level is usually 0 (install dir contains temp path), 1 (it doesn't), or 9009 (findstr doesn't exist due to a Windows issue).
REM If the command doesn't exist, just skip this check.
echo %installerDir% | findstr /C:"%TEMP%" 1>nul 2>nul
if %ERRORLEVEL% EQU 0 (
    echo Có vẻ bạn đang chạy trình cài ngay trong tệp zip. Hãy giải nén ra thư mục trước rồi chạy lại.
    echo.
    pause
    exit
)

REM make sure an antivirus hasn't deleted the installer DLL
if not exist %installerDir%"internal\windows\SMAPI.Installer.dll" (
    echo SMAPI bị thiếu một tệp. Có thể phần mềm diệt virus đã xóa tệp đó.
    echo Tệp bị thiếu: %installerDir%internal\windows\SMAPI.Installer.dll
    echo.
    pause
    exit
)
if not exist %installerDir%"internal\windows\SMAPI.Installer.exe" (
    echo SMAPI bị thiếu một tệp. Có thể phần mềm diệt virus đã xóa tệp đó.
    echo Tệp bị thiếu: %installerDir%internal\windows\SMAPI.Installer.exe
    echo.
    pause
    exit
)

REM start installer
internal\windows\SMAPI.Installer.exe

REM keep window open if it failed
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo Trình cài SMAPI gặp lỗi. Chi tiết lỗi có thể nằm ở phía trên.
    echo.
    pause
    exit
)
