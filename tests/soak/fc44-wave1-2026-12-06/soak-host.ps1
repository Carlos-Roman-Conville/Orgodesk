# Host side of the FC-44 soak: lease a VM, restore it, copy the Wave 1 build in, run soak-guest.ps1 for -Hours, release.
param([double]$Hours = 6, [string]$Exe, [string]$Owner = 'w1-orgodesk', [string]$Dir)
$ErrorActionPreference = 'Stop'
$env:ORGO_VM = & G:\VMs\orgo-tests\lease.ps1 -Take -Owner $Owner
if (-not $env:ORGO_VM) { throw 'no free VM' }
"VM $env:ORGO_VM taken $(Get-Date -Format o)"
try {
    . G:\VMs\orgo-tests\vm.ps1
    $ErrorActionPreference = 'Continue'
    RestoreClean
    Guest "New-Item -ItemType Directory -Force C:\orgodesk-w1, C:\orgo-tests | Out-Null; 'ok'" 60 | Out-Host
    CopyIn $Exe 'C:\orgodesk-w1\Orgodesk.exe' | Out-Host
    CopyIn 'G:\VMs\orgo-tests\setres.ps1' 'C:\orgo-tests\setres.ps1' | Out-Host
    & $script:vb controlvm $script:vm setscreenlayout 0 primary 0 0 1920 1080 32 1 off 2>&1 | Out-Null
    TypeRun 'powershell -WindowStyle Hidden -ExecutionPolicy Bypass -File C:\orgo-tests\setres.ps1 -W 1920 -H 1080'; Start-Sleep 15
    Guest "(Get-FileHash C:\orgodesk-w1\Orgodesk.exe).Hash" 120 | Out-Host
    Shot "$Owner-soak-before" | Out-Host
    $script = (Get-Content -Raw (Join-Path $PSScriptRoot 'soak-guest.ps1')).Replace('__HOURS__', "$Hours")
    $limit = [int]($Hours * 3600 + 1800)
    GuestScript $script -LimitSec $limit -Tag "w1desk-soak-$(Get-Date -Format MMddHHmm)" -Start RunBox -Dir $Dir -KeepDir | Out-Host
    Shot "$Owner-soak-after" | Out-Host
}
finally {
    & 'C:\Program Files\Oracle\VirtualBox\VBoxManage.exe' controlvm $env:ORGO_VM poweroff 2>&1 | Out-Null   # free the CPU for other rounds
    & G:\VMs\orgo-tests\lease.ps1 -Release -VM $env:ORGO_VM -Owner $Owner
    "VM $env:ORGO_VM released $(Get-Date -Format o)"
}
