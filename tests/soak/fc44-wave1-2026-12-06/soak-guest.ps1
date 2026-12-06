# FC-44 soak, in the guest (started from the Run box by GuestScript, so it runs in the user's desktop session).
# Seeds three Orgos through command mode, starts Orgodesk, then every 5 minutes samples the process; every 30 minutes a
# file is created on the desktop and deleted 10 s later (the old soak's churn). Samples go to samples.csv beside this
# script (the host reads them with no guest call). Test files only; the VM is restored from its snapshot afterwards.
$ErrorActionPreference = 'Continue'
$hours = [double]'__HOURS__'
$exe = 'C:\orgodesk-w1\Orgodesk.exe'
$out = $PSScriptRoot
$csv = Join-Path $out 'samples.csv'
$desk = [Environment]::GetFolderPath('Desktop')

Add-Type -Namespace Soak -Name Gui -MemberDefinition '[DllImport("user32.dll")] public static extern int GetGuiResources(System.IntPtr h, int flags);'

# The VM snapshot has an installed Orgodesk in its Run key, which Windows may start late (it did, 11 minutes after logon,
# and the first soak measured it). This round uses only the Wave 1 build: the Run value goes (VM only, restored after).
Remove-ItemProperty HKCU:\Software\Microsoft\Windows\CurrentVersion\Run -Name Orgodesk -EA SilentlyContinue
Get-Process Orgodesk -EA SilentlyContinue | Stop-Process -Force; Start-Sleep 2
Remove-Item "$env:APPDATA\orgodesk" -Recurse -Force -EA SilentlyContinue
"installed copy present: $(Test-Path "$env:LOCALAPPDATA\Programs\Orgodesk\Orgodesk.exe")"
foreach ($n in 'Report.docx', 'Budget.xlsx', 'Notes.txt', 'Plan.pdf', 'Invoice.pdf', 'Readme.md', 'Photo 1.jpg', 'Photo 2.png', 'Song.mp3', 'Setup.zip', 'Game one.url', 'Game two.url') {
    Set-Content -LiteralPath (Join-Path $desk $n) 'orgodesk soak test file'
}

function Cmd($o) {
    $in = "$env:TEMP\w1-in.json"; $out = "$env:TEMP\w1-out.json"
    [IO.File]::WriteAllText($in, ($o | ConvertTo-Json -Compress -Depth 6), (New-Object Text.UTF8Encoding $false))
    Start-Process -FilePath $exe -ArgumentList '--orgo-command' -RedirectStandardInput $in -RedirectStandardOutput $out -Wait -WindowStyle Hidden
    Get-Content $out -Raw
}
function Change($action, $a) {
    $p = Cmd @{ protocol = 1; verb = 'preview'; action = $action; args = $a }
    $id = ($p | ConvertFrom-Json).result.previewId
    if (-not $id) { return "$action preview: $p" }
    $r = Cmd @{ protocol = 1; verb = 'apply'; previewId = $id }
    "$action -> ok=$(($r | ConvertFrom-Json).ok)"
}
Change 'new_group' @{ name = 'Documents' }
Change 'new_group' @{ name = 'Pictures' }
Change 'new_group' @{ name = 'Games' }
Change 'add_rule' @{ group = 'Documents'; match = @{ ext = @('docx', 'xlsx', 'pdf', 'txt', 'md') } }
Change 'add_rule' @{ group = 'Pictures'; match = @{ ext = @('jpg', 'png') } }
Change 'add_rule' @{ group = 'Games'; match = @{ ext = @('url') } }
Change 'sort_icons' @{}

Start-Process $exe
Start-Sleep 60
$all = @(Get-Process Orgodesk -ErrorAction SilentlyContinue)
$p = $all | Where-Object { $_.Path -eq $exe } | Select-Object -First 1
if (-not $p) { 'Orgodesk did not start'; exit 2 }
if ($all.Count -ne 1) { "other Orgodesk processes: $(($all | % { "$($_.Id) $($_.Path)" }) -join '; ')"; exit 4 }
"sampling pid $($p.Id) $($p.Path)"
"started pid $($p.Id) at $(Get-Date -Format o)"
'time,minutes,workingSetMB,privateMB,handles,gdi,user,cpuSec,event' | Set-Content $csv
$t0 = Get-Date
$n = 0
while (((Get-Date) - $t0).TotalHours -lt $hours) {
    $p.Refresh()
    if ($p.HasExited) { "Orgodesk exited at $(Get-Date -Format o)"; exit 3 }
    $others = @(Get-Process Orgodesk -EA SilentlyContinue | Where-Object { $_.Id -ne $p.Id })
    if ($others) { "another Orgodesk started at $(Get-Date -Format o): $(($others | % { "$($_.Id) $($_.Path)" }) -join '; ')" }
    $event = ''
    if ($n -gt 0 -and $n % 6 -eq 0) {
        $f = Join-Path $desk "soak $n.txt"
        Set-Content -LiteralPath $f 'churn'; Start-Sleep 10; Remove-Item -LiteralPath $f
        $event = 'file created and deleted'
        Start-Sleep 20
        $p.Refresh()
    }
    $line = '{0},{1:0.0},{2:0.0},{3:0.0},{4},{5},{6},{7:0.0},{8}' -f (Get-Date -Format s), ((Get-Date) - $t0).TotalMinutes,
        ($p.WorkingSet64 / 1MB), ($p.PrivateMemorySize64 / 1MB), $p.HandleCount,
        [Soak.Gui]::GetGuiResources($p.Handle, 0), [Soak.Gui]::GetGuiResources($p.Handle, 1), $p.TotalProcessorTime.TotalSeconds, $event
    Add-Content $csv $line
    $n++
    Start-Sleep 300
}
"soak finished at $(Get-Date -Format o), $n samples"
exit 0
