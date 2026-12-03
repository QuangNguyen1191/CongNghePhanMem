# ======================================================================
#  Chay TOAN BO test tren CSDL RIENG QL_BanThoiTrang_Test, tao moi sach moi lan chay.
#
#  Vi sao: truoc day xUnit, test API va test E2E deu ghi thang vao CSDL demo QL_BanThoiTrang
#  -> moi lan test sinh them "SP test 123...", "KM SP ... sua", don / hoa don rac, san pham khong co anh
#  lan vao web ban hang va App Admin. Script nay tach han ra:
#    - CSDL test : QL_BanThoiTrang_Test (xoa + tao lai tu database\*.sql moi lan chay)
#    - WebApi test: cong 5213 (WebApi demo van o 5212, khong bi dung toi)
#    - Web test   : cong 5175 (web demo van o 5173)
#    - Build ra thu muc rieng trong %TEMP% -> khong bi khoa file khi WebApi / App Admin demo dang chay
#  CSDL QL_BanThoiTrang (demo) KHONG bi doc ghi gi.
#
#  Chay:  powershell -ExecutionPolicy Bypass -File CHAY_TEST.ps1            (tat ca)
#         powershell -ExecutionPolicy Bypass -File CHAY_TEST.ps1 -BoQuaE2E  (bo test trinh duyet)
# ======================================================================
#         powershell -ExecutionPolicy Bypass -File CHAY_TEST.ps1 -ChiDoAn  (chi kiem tra 10 yeu cau do an bang Playwright)
param([switch]$BoQuaE2E, [switch]$BoQuaApi, [switch]$BoQuaXUnit, [switch]$ChiDoAn)
if ($ChiDoAn) { $BoQuaE2E = $BoQuaApi = $BoQuaXUnit = $true }

# Continue: lenh ngoai (sqlcmd, dotnet, npx) ghi stderr khong lam dung script; loi kiem tra bang $LASTEXITCODE
$ErrorActionPreference = 'Continue'
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$goc = $PSScriptRoot
$csdl = 'QL_BanThoiTrang_Test'
$congApi = 5213
$congWeb = 5175
$tam = Join-Path $env:TEMP 'qlbtt_test'
$ketQua = [ordered]@{}

function Buoc($chu) { Write-Host "`n==== $chu ====" -ForegroundColor Cyan }

# ---- 1. tim may chu SQL (giong demo\1_CAI_DAT_CSDL.bat)
Buoc '1. Tim may chu SQL'
$may = $null
foreach ($s in 'localhost', '.\SQLEXPRESS') {
    sqlcmd -S $s -E -C -l 5 -b -Q 'SET NOCOUNT ON' *> $null
    if ($LASTEXITCODE -eq 0) { $may = $s; break }
}
if (-not $may) { throw 'Khong ket noi duoc SQL Server o localhost hay .\SQLEXPRESS (Windows Authentication).' }
Write-Host "May chu: $may"
$chuoi = "Server=$may;Database=$csdl;Trusted_Connection=True;TrustServerCertificate=True"

# ---- 2. tao lai CSDL test sach (cau truc v3 + du lieu mau), chi doi ten CSDL trong ban chep tam
Buoc "2. Tao lai CSDL $csdl tu du lieu mau"
New-Item -ItemType Directory -Force $tam | Out-Null
sqlcmd -S $may -E -C -b -Q "IF DB_ID(N'$csdl') IS NOT NULL BEGIN ALTER DATABASE [$csdl] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$csdl]; END" | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Khong xoa duoc CSDL $csdl cu (con chuong trinh nao dang mo?)." }
$utf8Bom = New-Object Text.UTF8Encoding $true
foreach ($f in 'QL_BanThoiTrang_v3.sql', 'QL_BanThoiTrang_DuLieuMau.sql', 'KiemThu_QL_BanThoiTrang.sql') {
    $nd = [IO.File]::ReadAllText((Join-Path $goc "database\$f"), [Text.Encoding]::UTF8)
    # \b: chi doi dung ten CSDL, khong dung toi ten file kieu QL_BanThoiTrang_v3
    [IO.File]::WriteAllText((Join-Path $tam $f), ($nd -replace '\bQL_BanThoiTrang\b', $csdl), $utf8Bom)
}
foreach ($f in 'QL_BanThoiTrang_v3.sql', 'QL_BanThoiTrang_DuLieuMau.sql') {
    sqlcmd -S $may -E -C -I -b -f 65001 -i (Join-Path $tam $f) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Chay $f that bai." }
}
$kt = sqlcmd -S $may -E -C -I -W -f 65001 -i (Join-Path $tam 'KiemThu_QL_BanThoiTrang.sql') 2>&1 | Out-String
$pass = ([regex]::Matches($kt, 'PASS')).Count
$fail = ([regex]::Matches($kt, 'FAIL')).Count
$ketQua['Kiem thu CSDL (SQL)'] = "$pass PASS, $fail FAIL"
Write-Host $ketQua['Kiem thu CSDL (SQL)']
# CSDL khong lung (yeu cau 1): moi KH co hoa don, moi NCC co phieu nhap, moi SP da nhap + da ban, tong tien khop...
$kl = sqlcmd -S $may -E -C -I -W -f 65001 -d $csdl -i (Join-Path $goc 'du-lieu-test\sql\KiemTra_CSDL_KhongLung.sql') 2>&1 | Out-String
$ketQua['CSDL khong lung'] = "$(([regex]::Matches($kl, '\(OK\)')).Count) DAT, $(([regex]::Matches($kl, '\(LOI\)')).Count) LUNG"
Write-Host $ketQua['CSDL khong lung']

# ---- 3. build ra thu muc rieng (khong khoa file cua ban demo dang chay)
Buoc '3. Build backend (thu muc rieng)'
$art = Join-Path $tam 'build'
dotnet build (Join-Path $goc 'backend\QLBanThoiTrang.sln') --artifacts-path $art -v q -nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Build backend that bai.' }

$env:QLBTT_KET_NOI = $chuoi
$env:ConnectionStrings__QLBanThoiTrang = $chuoi

# ---- 4. xUnit
if (-not $BoQuaXUnit) {
    Buoc '4. xUnit (backend\Tests)'
    $x = dotnet test (Join-Path $goc 'backend\Tests') --no-build --artifacts-path $art --nologo 2>&1 | Out-String
    $dong = ($x -split "`n" | Where-Object { $_ -match '(Passed|Failed)!' }) -join ' '
    Write-Host $x.Substring([Math]::Max(0, $x.Length - 1500))
    $ketQua['xUnit'] = if ($dong) { $dong.Trim() } else { "exit $LASTEXITCODE" }
}

# ---- 5. WebApi test o cong rieng
$api = $null
if ($ChiDoAn -or -not ($BoQuaApi -and $BoQuaE2E)) {
    Buoc "5. Bat WebApi test o cong $congApi (CSDL $csdl)"
    $thuMucApi = Get-ChildItem -Directory (Join-Path $art 'bin\WebApi') | Select-Object -First 1
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "http://localhost:$congApi"
    # CORS: web test (5175) + giu 5173 / 5174 nhu cau hinh goc (test API co kiem tra 5174)
    $env:Cors__CacNguon__0 = 'http://localhost:5173'
    $env:Cors__CacNguon__1 = 'http://localhost:5174'
    $env:Cors__CacNguon__2 = "http://localhost:$congWeb"
    $env:Cors__CacNguon__3 = 'http://localhost:5176'   # web staff test (kiem tra 10 yeu cau do an)
    $api = Start-Process dotnet -ArgumentList "`"$($thuMucApi.FullName)\WebApi.dll`"" -WorkingDirectory $thuMucApi.FullName `
        -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $tam 'webapi.log') -RedirectStandardError (Join-Path $tam 'webapi.err')
    $san = $false
    for ($i = 0; $i -lt 60 -and -not $san; $i++) {
        Start-Sleep -Milliseconds 500
        try { Invoke-WebRequest "http://localhost:$congApi/api/san-pham" -UseBasicParsing -TimeoutSec 2 | Out-Null; $san = $true } catch { }
    }
    if (-not $san) { Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue; throw "WebApi test khong len (xem $tam\webapi.err)." }
    Write-Host "WebApi test: http://localhost:$congApi"
}

try {
    $env:API_URL = "http://localhost:$congApi"

    # ---- 6. test API (Playwright)
    if (-not $BoQuaApi) {
        Buoc '6. Test API (api-tests)'
        Push-Location (Join-Path $goc 'api-tests')
        $a = npx playwright test --reporter=line 2>&1 | Out-String
        Pop-Location
        Write-Host $a.Substring([Math]::Max(0, $a.Length - 1500))
        $ketQua['Test API'] = (($a -split "`n" | Where-Object { $_ -match '^\s*\d+ (passed|failed|skipped|flaky)' }) -join ', ').Trim()
    }

    # ---- 7. test E2E web ban hang (Playwright tu bat vite o cong 5175, tro vao WebApi test)
    if (-not $BoQuaE2E) {
        Buoc "7. Test E2E web ban hang (cong $congWeb)"
        $env:WEB_URL = "http://localhost:$congWeb"
        $env:VITE_API_URL = "http://localhost:$congApi"
        Push-Location (Join-Path $goc 'web-ban-hang')
        $e = npx playwright test --reporter=line 2>&1 | Out-String
        Pop-Location
        Write-Host $e.Substring([Math]::Max(0, $e.Length - 1500))
        $ketQua['Test E2E'] = (($e -split "`n" | Where-Object { $_ -match '^\s*\d+ (passed|failed|skipped|flaky)' }) -join ', ').Trim()
    }

    # ---- 8. 10 yeu cau do an: can CSDL vua tao (yeu cau 1 xet du lieu mau) nen chay rieng, khong chung voi cac test khac
    if ($ChiDoAn) {
        Buoc '8. 10 yeu cau do an (Playwright)'
        Push-Location (Join-Path $goc 'api-tests')
        $d = npx playwright test -c playwright.do-an.config.ts 2>&1 | Out-String
        Pop-Location
        Write-Host $d
        $ketQua['10 yeu cau do an'] = (($d -split "`r?`n" | Where-Object { $_ -match '^\s*\d+ (passed|failed|skipped|flaky|did not run)' }) -join ', ').Trim()
    }
}
finally {
    if ($api) { Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue }
}

Buoc 'TONG KET'
$ketQua.GetEnumerator() | ForEach-Object { Write-Host ("{0,-22} {1}" -f $_.Key, $_.Value) }
Write-Host "`nCSDL demo QL_BanThoiTrang khong bi thay doi. Du lieu test nam o $csdl (tao lai moi lan chay)."
