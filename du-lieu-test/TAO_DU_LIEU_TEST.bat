@echo off
rem ======================================================================
rem  Tao them ~50 ban ghi cho moi chuc nang vao CSDL demo QL_BanThoiTrang
rem  (khuyen mai 5 hinh thuc, NCC, SKU, phieu nhap, khach hang, hoa don,
rem   doi tra, don online du trang thai, hoan tien, nhan vien, gio hang).
rem  Dung chinh cac ham BLL nen du lieu dung quy tac nghiep vu va CSDL khong lung.
rem  Moi lan chay THEM 1 lo moi, khong xoa gi. Muon ve du lieu mau sach:
rem  demo\4_LAM_MOI_DU_LIEU.bat
rem  Chay vao CSDL khac: TAO_DU_LIEU_TEST.bat <may_chu> <ten_csdl>
rem ======================================================================
setlocal
chcp 65001 >nul
cd /d "%~dp0.."
set "MAY=%~1"
set "CSDL=%~2"
if "%MAY%"=="" set "MAY=localhost"
if "%CSDL%"=="" set "CSDL=QL_BanThoiTrang"
echo Se THEM du lieu test vao %CSDL% tren %MAY%.
choice /c CK /m "Tiep tuc (C = co, K = khong)"
if errorlevel 2 exit /b 0
rem build ra thu muc rieng de khong khoa file khi App Admin / WebApi dang mo
dotnet run --project du-lieu-test\TaoDuLieuTest --artifacts-path "%TEMP%\qlbtt-tao-du-lieu" -- %MAY% %CSDL%
echo.
echo Kiem tra CSDL khong lung:
sqlcmd -S %MAY% -E -C -I -W -f 65001 -d %CSDL% -i du-lieu-test\sql\KiemTra_CSDL_KhongLung.sql
pause
