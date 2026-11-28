param(
    [switch]$Test,
    [switch]$Sign,
    [string]$Thumbprint
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src\WinTool.cs"
$apps = Join-Path $root "src\Apps.cs"
$accs = Join-Path $root "src\Accounts.cs"
$adl = Join-Path $root "src\Adl.cs"
$power = Join-Path $root "src\Power.cs"
$setupSrc = Join-Path $root "src\Setup.cs"
$ico = Join-Path $root "src\app.ico"
$man = Join-Path $root "src\app.manifest"
$setupMan = Join-Path $root "src\setup.manifest"
$cert = Join-Path $root "src\AegisCodeSigning.cer"
$signScript = Join-Path $root "签名.ps1"
$rogue = Get-ChildItem (Join-Path $root "M_app") -Filter "RogueCleaner*.exe" -ErrorAction SilentlyContinue | Select-Object -First 1

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path $csc)) { throw "找不到 .NET Framework 4.x 的 csc.exe（需要 .NET Framework 4.8）" }

$common = @(
    "/nologo", "/optimize+", "/platform:anycpu", "/warn:4",
    "/reference:System.dll", "/reference:System.Drawing.dll",
    "/reference:System.Windows.Forms.dll", "/reference:System.Core.dll",
    "/reference:System.Security.dll"
)
$sources = @($src, $apps, $accs, $adl, $power)

# RogueCleaner 只内嵌进主程序；安装包只内嵌主程序本身
$res = @()
if ($rogue) { $res += "/resource:$($rogue.FullName),rogue.bin" }
if (Test-Path $cert) { $res += "/resource:$cert,cert.cer" }

function Sign-File($path) {
    if (-not $Sign) { return }
    if (-not (Test-Path $signScript)) { Write-Host "跳过签名：找不到 签名.ps1"; return }
    $a = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $signScript, "-Files", $path)
    if ($Thumbprint) { $a += @("-Thumbprint", $Thumbprint) }
    & powershell @a
}

if ($Test) {
    $out = Join-Path $root "build\WinTool_test.exe"
    & $csc @common @res "/target:exe" "/out:$out" "/win32icon:$ico" @sources
    if ($LASTEXITCODE -ne 0) { throw "编译失败 (test)" }
    Write-Host "built: $out"
}
else {
    $out = Join-Path $root "系统小工具.exe"
    & $csc @common @res "/target:winexe" "/out:$out" "/win32icon:$ico" "/win32manifest:$man" @sources
    if ($LASTEXITCODE -ne 0) { throw "编译失败 (main)" }
    Write-Host "built: $out"
    # 先签主程序，再打包，安装包内嵌的才是已签名副本
    Sign-File $out

    $setup = Join-Path $root "AegisSetup.exe"
    & $csc @common "/target:winexe" "/out:$setup" "/win32icon:$ico" "/win32manifest:$setupMan" "/resource:$out,payload.bin" "/resource:$cert,cert.cer" $setupSrc
    if ($LASTEXITCODE -ne 0) { throw "编译失败 (setup)" }
    Write-Host "built: $setup"
    Sign-File $setup
}
