$ErrorActionPreference = "Continue"
$root = "C:\Users\k\Desktop\WT"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$common = @("/nologo","/optimize+","/platform:anycpu","/warn:4","/reference:System.dll","/reference:System.Drawing.dll","/reference:System.Windows.Forms.dll","/reference:System.Core.dll")
$srcs = @("$root\src\WinTool.cs","$root\src\Apps.cs","$root\src\Accounts.cs","$root\src\Adl.cs","$root\src\Power.cs")
$rogueItem = Get-ChildItem "$root\M_app" -Filter "RogueCleaner*.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
$rogue = if ($rogueItem) { $rogueItem.FullName } else { "" }
$rogueAvailable = ($rogue -ne "")
$test = "$root\build\selftest.exe"
$pass = 0; $fail = 0

function Check($name, $ok, $detail) {
    if ($ok) { $script:pass++; Write-Host ("[PASS] {0}  {1}" -f $name, $detail) }
    else { $script:fail++; Write-Host ("[FAIL] {0}  {1}" -f $name, $detail) }
}

Write-Host "==== 1. 编译（5 个源文件 + 内嵌 RogueCleaner） ===="
$resArgs = @()
if ($rogueAvailable) { $resArgs += "/resource:$rogue,rogue.bin" }
if (Test-Path "$root\src\AegisCodeSigning.cer") { $resArgs += "/resource:$root\src\AegisCodeSigning.cer,cert.cer" }
& $csc @common @resArgs /target:exe "/out:$test" "/win32icon:$root\src\app.ico" @srcs 2>&1 | ForEach-Object { Write-Host "  $_" }
Check "compile" ($LASTEXITCODE -eq 0) "exit=$LASTEXITCODE"

Write-Host "`n==== 2. 运行时状态自检 --check ===="
$out = & $test --check 2>&1
$out | ForEach-Object { Write-Host "  $_" }
$need = @("ADMIN=","UPDATE_DISABLED=","FIREWALL_ON=","FAST=","EXT_SHOWN=","INDEX_ON=","DUMP_TYPE=","DUMP_OK=","WINDBG=","ACTIVATION=","ADL_POWER=","SLEEP_SECS=","MONITOR_SECS=","LOCK_SECS=","ACCOUNTS=","APPS=","HW_BOARD=","HW_CPU=","HW_MEM=","HW_DISK=","HW_GPU=","LIVE_CPU=","LIVE_CPU_W=","LIVE_RAM_W=")
foreach ($k in $need) { Check "check.$k" (($out -join "`n") -match [regex]::Escape($k)) "" }

Write-Host "`n==== 3. 内嵌 RogueCleaner 解包 ===="
$rp = & $test --rogue-test 2>&1
if ($rogueAvailable) {
    Check "rogue.extract" (Test-Path $rp) $rp
} else {
    Write-Host "[SKIP] rogue.extract  （M_app 里没有 RogueCleaner，可选项）"
}
if (Test-Path $rp) { Check "rogue.size" ((Get-Item $rp).Length -eq (Get-Item $rogue).Length) ("{0} bytes" -f (Get-Item $rp).Length) }

Write-Host "`n==== 4. 主窗口渲染（中文 / 英文 / 收起 / 高级模式） ===="
foreach ($mode in @(@("zh"), @("en"), @("zh","collapse"), @("zh","adv"))) {
    $png = "$root\build\t_" + ($mode -join "_") + ".png"
    $r = & $test --preview $png demo 6000 @mode 2>&1
    Check ("preview." + ($mode -join "_")) ((Test-Path $png) -and (Get-Item $png).Length -gt 20000) $r
}

Write-Host "`n==== 5. 三个对话框渲染 ===="
$r = & $test --preview-apps "$root\build\t_apps.png" zh 2>&1
Check "dialog.apps" ((Test-Path "$root\build\t_apps.png") -and (Get-Item "$root\build\t_apps.png").Length -gt 20000) $r
$r = & $test --preview-accounts "$root\build\t_accounts.png" 2>&1
Check "dialog.accounts" ((Test-Path "$root\build\t_accounts.png") -and (Get-Item "$root\build\t_accounts.png").Length -gt 20000) $r
$r = & $test --preview-power "$root\build\t_power.png" 2>&1
Check "dialog.power" ((Test-Path "$root\build\t_power.png") -and (Get-Item "$root\build\t_power.png").Length -gt 15000) $r

Write-Host "`n==== 6. 安装包：解包一致性 ===="
$stage = "$root\build\stage"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
# AegisSetup.exe 带 requireAdministrator，非提权下无法直接运行；
# 用同一份 Setup.cs + 同样的 payload 资源编一个无清单副本验证解包逻辑
$extractor = "$root\build\extract_setup.exe"
& $csc @common /target:exe "/out:$extractor" "/win32icon:$root\src\app.ico" "/resource:$root\系统小工具.exe,payload.bin" "$root\src\Setup.cs" 2>&1 | Out-Null
$r = & $extractor --extract $stage 2>&1
$exeInStage = "$stage\AegisSystemSuite.exe"
Check "setup.extract" (Test-Path $exeInStage) $r
if (Test-Path $exeInStage) {
    $h1 = (Get-FileHash $exeInStage -Algorithm SHA256).Hash
    $h2 = (Get-FileHash "$root\系统小工具.exe" -Algorithm SHA256).Hash
    Check "setup.payload" ($h1 -eq $h2) "stage=$($h1.Substring(0,12)) app=$($h2.Substring(0,12))"
}

Write-Host "`n==== 7. 清单 / 资源 ===="
$b1 = [System.IO.File]::ReadAllBytes("$root\系统小工具.exe")
$b2 = [System.IO.File]::ReadAllBytes("$root\AegisSetup.exe")
$t1 = [System.Text.Encoding]::UTF8.GetString($b1)
$t2 = [System.Text.Encoding]::UTF8.GetString($b2)
Check "manifest.app" $t1.Contains('requireAdministrator') ""
Check "manifest.setup" $t2.Contains('requireAdministrator') ""
$minApp = if ($rogueAvailable) { 600000 } else { 150000 }
Check "size.app" ($b1.Length -gt $minApp) ("{0} KB" -f [math]::Round($b1.Length/1KB,1))
Check "size.setup" ($b2.Length -gt ($minApp + 40000)) ("{0} KB" -f [math]::Round($b2.Length/1KB,1))

Write-Host "`n==== 8. 源码 / 文档 ===="
foreach ($f in @("$root\src\WinTool.cs","$root\src\Apps.cs","$root\src\Accounts.cs","$root\src\Adl.cs","$root\src\Power.cs","$root\src\Setup.cs","$root\README.md","$root\docs\简介.md","$root\build.ps1")) {
    Check ("file." + (Split-Path $f -Leaf)) (Test-Path $f) ""
}

Write-Host "`n==== 9. 中英文案（抽样，按 UTF-16 解码 IL 字符串） ===="
$u = [System.Text.Encoding]::Unicode.GetString($b1) + "|" + [System.Text.Encoding]::Unicode.GetString($b1, 1, $b1.Length - 1)
$known = @("启动和故障恢复","收起","高级模式：开","账户管理","电源设置","系统软件","WinDbg：未安装","显卡功耗","高级模式：关","已暂停 {0} 天（到期自动恢复）","Crash Tools","Installed apps","Switch user")
foreach ($k in $known) { Check ("i18n." + $k) ($u.Contains($k)) "" }

Write-Host "`n==== 汇总 ===="
Write-Host ("PASS={0}  FAIL={1}" -f $pass, $fail)
if ($fail -gt 0) { exit 1 } else { exit 0 }
