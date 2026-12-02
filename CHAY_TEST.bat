@echo off
rem Chay toan bo test tren CSDL rieng QL_BanThoiTrang_Test (tao moi moi lan), khong dung toi CSDL demo.
rem Xem giai thich trong CHAY_TEST.ps1
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0CHAY_TEST.ps1" %*
pause
