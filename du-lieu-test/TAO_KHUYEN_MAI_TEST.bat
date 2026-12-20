@echo off
rem ======================================================================
rem  Chi them khuyen mai vao CSDL demo QL_BanThoiTrang: 40 chuong trinh cho
rem  moi hinh thuc (SAN_PHAM, HOA_DON, VOUCHER, KET_HOP, THANH_VIEN_MOI),
rem  chia deu dang chay / sap dien ra / da ket thuc. Tao qua KhuyenMaiBLL.
rem  Cach dung: TAO_KHUYEN_MAI_TEST.bat [may_chu] [ten_csdl] [so_moi_loai]
rem ======================================================================
setlocal
chcp 65001 >nul
cd /d "%~dp0.."
set "MAY=%~1"
set "CSDL=%~2"
set "SO=%~3"
if "%MAY%"=="" set "MAY=localhost"
if "%CSDL%"=="" set "CSDL=QL_BanThoiTrang"
if "%SO%"=="" set "SO=40"
echo Se THEM %SO% khuyen mai cho moi hinh thuc vao %CSDL% tren %MAY%.
choice /c CK /m "Tiep tuc (C = co, K = khong)"
if errorlevel 2 exit /b 0
dotnet run --project du-lieu-test\TaoDuLieuTest --artifacts-path "%TEMP%\qlbtt-tao-du-lieu" -- %MAY% %CSDL% khuyen-mai %SO%
pause
