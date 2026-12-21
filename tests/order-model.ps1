# Exercise the compiled order model without starting IIS or opening SQL Server.
param([string]$Dll = (Join-Path $PSScriptRoot '../coffee/bin/Release/net10.0/do_an_1.dll'))
$ErrorActionPreference='Stop'
$type=[Reflection.Assembly]::LoadFrom($dll).GetType('CafeDuaHau.Models.Order',$true)
$o=[Activator]::CreateInstance($type)
function Assert-OrderCase([bool]$condition,[string]$name){
    if(!$condition){throw $name}
    Write-Output "PASS $name"
}
$start=[datetime]::UtcNow
$o.CreatedAtUtc=$start
$o.CreatedAt=$start.AddHours(7)
Assert-OrderCase ($o.DirectCancelUntilUtc -eq $start.AddMinutes(5)) '5 minute cancellation deadline'
Assert-OrderCase ($o.DeadlineUtc -eq $start.AddMinutes(15)) '15 minute payment deadline'
$o.CreatedAtUtc=$null
Assert-OrderCase ($o.DirectCancelUntilUtc -eq $start.AddMinutes(5) -and $o.DeadlineUtc -eq $start.AddMinutes(15)) 'legacy Vietnam local timestamp'
Assert-OrderCase (!$o.AwaitsTransfer) 'cash order'
$o.PaymentMethod='transfer'
Assert-OrderCase ($o.AwaitsTransfer) 'pending transfer'
$o.TransferConfirmedAtUtc=$start
Assert-OrderCase (!$o.AwaitsTransfer) 'confirmed transfer'
$o.CancellationRequestId=[guid]::NewGuid()
foreach($stage in 'Pending','Preparing','Shipping'){
    $o.Status=$stage
    Assert-OrderCase ($o.CancellationPending -and !$o.CanReorder) "open request in $stage"
}
$o.CancellationDeniedUtc=$start
Assert-OrderCase (!$o.CancellationPending) 'denied request'
$o.CancellationDeniedUtc=$null
foreach($stage in 'Cancelled','Delivered'){
    $o.Status=$stage
    Assert-OrderCase (!$o.CancellationPending -and $o.CanReorder) "reorder after $stage"
}
