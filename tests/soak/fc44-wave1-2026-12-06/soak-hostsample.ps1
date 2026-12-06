# Host-clock samples of the soak's Orgodesk (the guest's own timer runs slow under this host): one guest call every 30 min.
param([string]$VM = 'Orgo-Test-2', [int]$Count = 12, [string]$Csv)
$env:ORGO_VM = $VM
. G:\VMs\orgo-tests\vm.ps1
$ErrorActionPreference = 'Continue'
if (-not (Test-Path $Csv)) { 'hostTime,guestTime,workingSetMB,privateMB,handles,gdi,user,cpuSec' | Set-Content $Csv }
$cmd = @'
Add-Type -Namespace HS -Name Gui -MemberDefinition '[DllImport("user32.dll")] public static extern int GetGuiResources(System.IntPtr h, int flags);'
$p = Get-Process Orgodesk -EA SilentlyContinue | Where-Object { $_.Path -eq 'C:\orgodesk-w1\Orgodesk.exe' } | Select-Object -First 1
if (-not $p) { 'none' } else {
  '{0},{1:0.0},{2:0.0},{3},{4},{5},{6:0.0}' -f (Get-Date -Format s), ($p.WorkingSet64 / 1MB), ($p.PrivateMemorySize64 / 1MB), $p.HandleCount,
    [HS.Gui]::GetGuiResources($p.Handle, 0), [HS.Gui]::GetGuiResources($p.Handle, 1), $p.TotalProcessorTime.TotalSeconds }
'@
for ($i = 0; $i -lt $Count; $i++) {
    $line = @(Guest $cmd 120 -NoRetry) | Where-Object { "$_" -match '^\d{4}-|^none' } | Select-Object -First 1
    "$(Get-Date -Format s),$line" | Add-Content $Csv
    if ("$line" -eq 'none') { break }
    Start-Sleep 1800
}
