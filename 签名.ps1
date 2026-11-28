param(
    [string]$Files,          # 要签名的文件，多个用 ; 分隔；默认签主程序和安装包
    [string]$Thumbprint,     # 证书指纹（CurrentUser\My 里的代码签名证书）
    [string]$Pfx,            # 或者 .pfx 文件路径
    [string]$Password,       # pfx 密码
    [string]$Subject = "*Aegis*",  # 按主题筛选证书，避免误用机器上别的签名证书
    [string]$Timestamp = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $Files) { $Files = (Join-Path $root "系统小工具.exe") + ";" + (Join-Path $root "AegisSetup.exe") }
$targets = $Files -split ";" | Where-Object { $_ -and (Test-Path $_) }

if (-not $targets) { throw "没有找到要签名的文件" }

# 取证书
$cert = $null
if ($Pfx) {
    $secure = ConvertTo-SecureString -String $Password -AsPlainText -Force
    $cert = Get-PfxCertificate -FilePath $Pfx
    if (-not $cert) { throw "无法读取 pfx：$Pfx" }
}
elseif ($Thumbprint) {
    $cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq $Thumbprint }
}
else {
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert -ErrorAction SilentlyContinue |
            Where-Object { $_.Subject -like $Subject } |
            Sort-Object NotAfter -Descending | Select-Object -First 1
    if (-not $cert) {
        $all = (Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert -ErrorAction SilentlyContinue |
                ForEach-Object { $_.Subject }) -join "; "
        throw "没有找到匹配 '$Subject' 的代码签名证书（当前可用：$all）"
    }
}
if (-not $cert) { throw "没有找到代码签名证书（可用 -Thumbprint 或 -Pfx 指定）" }

$selfSigned = ($cert.Subject -eq $cert.Issuer)
Write-Host ("证书: {0}" -f $cert.Subject)
Write-Host ("指纹: {0}" -f $cert.Thumbprint)
Write-Host ("类型: {0}" -f $(if ($selfSigned) { "自签名（仅本机/内部可信，公网仍会提示未知发布者）" } else { "第三方签发" }))

foreach ($f in $targets) {
    $done = $false
    for ($try = 1; $try -le 4 -and -not $done; $try++) {
        try {
            $null = Set-AuthenticodeSignature -FilePath $f -Certificate $cert -TimestampServer $Timestamp -HashAlgorithm SHA256 -ErrorAction Stop
            $check = Get-AuthenticodeSignature $f
            Write-Host ("签名 {0}  ->  {1}" -f (Split-Path $f -Leaf), $check.Status)
            $done = $true
        }
        catch {
            # 刚编译出来的 exe 常被杀软/索引器短暂占用，等一下重试
            if ($try -lt 4) { Start-Sleep -Milliseconds (800 * $try) }
            else { Write-Host ("签名失败 {0}: {1}" -f (Split-Path $f -Leaf), $_.Exception.Message) }
        }
    }
}

if ($selfSigned) {
    Write-Host ""
    Write-Host "注意：自签名证书只有在这台机器（或把证书装进「受信任的根证书颁发机构」的机器）上才算有效。"
    Write-Host "      公网分发要消除 SmartScreen 提示，需要 OV/EV 代码签名证书或 Microsoft Azure Trusted Signing。"
}
