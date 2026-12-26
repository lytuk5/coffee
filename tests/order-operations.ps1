# Invoked by checkout-regression.ps1 only on a fresh, isolated LocalDB instance.
if ($Database -notmatch '^CafeDuaHauTest_[A-Za-z0-9_]+$' -or !$Webhook -or $Guest) { throw 'Requires isolated checkout test' }
function Assert-Value($actual, $expected, $label) {
    if ("$actual" -ne "$expected") { throw "$label expected $expected, got $actual" }
}
function New-TestCheckout {
    $page = Get-Page "/Menu/Details/$item"
    Submit '/Cart/Add' $page.Content @{ itemId = $item; size = $size; quantity = 1; buyNow = 'true' }
}
$customer = $client
$null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='$username' AND NOT EXISTS (SELECT 1 FROM AdminAccounts)"
$admin = $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{ UserName = 'admin'; Password = $pwd }
$adminHtml = (Get-Page '/AdminOrders').Content
function Set-TestStatus($orderId, $target, $expected) {
    $null = Submit '/AdminOrders/SetStatus' $adminHtml @{ id=$orderId; status=$target }
    Assert-Value (Invoke-TestSql "SELECT Status FROM Orders WHERE Id='$orderId'") $expected "Transition $target"
}
Set-TestStatus $pendingId Delivered 0
Set-TestStatus $pendingId Preparing 3
$null = Submit '/AdminOrders/SetStatus' $adminHtml @{ id=$pendingId; status='Cancelled'; expectedStatus='Pending'; transferConfirmed='true' }
Assert-Value (Invoke-TestSql "SELECT Status FROM Orders WHERE Id='$pendingId'") 3 "Stale cancellation"
Set-TestStatus $pendingId Delivered 3
Set-TestStatus $pendingId Shipping 4
Set-TestStatus $pendingId Delivered 2
Set-TestStatus $pendingId Cancelled 2
$null = Get-Page "/AdminOrders/History/$pendingId"
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM OrderEvents WHERE OrderId='$pendingId'") 5 'Audit events'
$ops = Get-Page '/AdminOrders/Operations?tab=refunds'
if ($ops.Content -notmatch $cancelledId) { throw 'Missing refund' }
$refundAmount = Invoke-TestSql "SELECT TotalAmount FROM Orders WHERE Id='$cancelledId'"
$refund = @{ id=$cancelledId; reference='TEST-REFUND'; amount=$refundAmount }
$null = Submit '/AdminOrders/Refund' $ops.Content $refund
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM OrderEvents WHERE OrderId='$cancelledId' AND IsRefund=1") 0 'Statement confirmation required'
$refund.checkedStatement = 'true'
foreach ($attempt in 1..2) {
    $null = Submit '/AdminOrders/Refund' $ops.Content $refund
}
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM OrderEvents WHERE OrderId='$cancelledId' AND IsRefund=1") 1 'Refund once'
$wrongAmount.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
$wrongAmount.content = 'missing reference'
$null = Send-Transfer $wrongAmount
$ops = Get-Page '/AdminOrders/Operations?tab=reviews'
if ($ops.Content -notmatch "$($wrongAmount.id)" -or $ops.Content -match $cancelledId) { throw 'Reconciliation queue incorrect' }
$null = Submit '/AdminOrders/Resolve' $ops.Content @{ transactionId=$wrongAmount.id; outcome='other'; resolution='Reviewed'; checkedStatement='true' }
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM TransferReviews WHERE TransactionId=$($wrongAmount.id) AND ResolvedUtc IS NOT NULL AND Resolution=N'Kết quả khác · Reviewed'") 1 'Resolution'
'PASS admin transitions, audit, refunds and reconciliation.'
$client = $customer
$null = Invoke-TestSql 'UPDATE LoyaltySettings SET RequiredOrders=1, DiscountPercent=10'
$initialStock = Invoke-TestSql $checkStock
$checkout = New-TestCheckout
Assert-Value (Read-Field $checkout.Content 'QuotedLoyaltyPercent') 10 'Earned points'
$null = Submit-Checkout $checkout
$expired = Invoke-TestSql "SELECT Id FROM Orders WHERE Status=0 AND LoyaltyOrdersUsed=1"
if ($expired -notmatch '^[0-9a-f]{32}$') { throw 'Missing reward reservation' }
$wrongAmount.content = "DH-$expired"
$wrongAmount.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
$null = Send-Transfer $wrongAmount
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM TransferReviews WHERE OrderId='$expired' AND ResolvedUtc IS NULL") 1 'Amount mismatch'
$client = $admin
Set-TestStatus $expired Preparing 0
$null = Invoke-TestSql "UPDATE Orders SET CreatedAtUtc=DATEADD(minute,-21,SYSUTCDATETIME()) WHERE Id='$expired'"
foreach ($second in 1..25) {
    if ((Invoke-TestSql "SELECT Status FROM Orders WHERE Id='$expired'") -eq '1') { break }
    Start-Sleep -Seconds 1
}
Assert-Value (Invoke-TestSql "SELECT Status FROM Orders WHERE Id='$expired'") 1 'Auto expiry'
Assert-Value (Invoke-TestSql $checkStock) $initialStock 'Restored inventory'
$client = $customer
$checkout = New-TestCheckout
Assert-Value (Read-Field $checkout.Content 'QuotedLoyaltyPercent') 10 'Restored points'
$null = Submit-Checkout $checkout
$lateId = Invoke-TestSql "SELECT Id FROM Orders WHERE Status=0 AND LoyaltyOrdersUsed=1"
$payment.content = "DH-$lateId"
$payment.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
$payment.transferAmount = [int](Invoke-TestSql "SELECT TotalAmount FROM Orders WHERE Id='$lateId'")
$null = Invoke-TestSql "UPDATE Orders SET CreatedAtUtc=DATEADD(minute,-16,SYSUTCDATETIME()) WHERE Id='$lateId'"
# A late transfer must remain visible for reconciliation even if restoring stock would overflow.
$beforeOverflow = Invoke-TestSql $checkStock
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=2147483647 WHERE Id='$item'"
foreach ($attempt in 1..2) {
    Assert-Value (Send-Transfer $payment).StatusCode 200 'Overflow callback'
}
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM TransferReviews WHERE TransactionId=$($payment.id)") 1 'Single review'
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE Id='$lateId' AND Status=0 AND BankTransferTransactionId IS NULL") 1 'Rollback expiry'
Assert-Value (Invoke-TestSql $checkStock) 2147483647 'Rollback stock'
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=$beforeOverflow WHERE Id='$item'"
$payment.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
$null = Send-Transfer $payment
Assert-Value (Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE Id='$lateId' AND Status=1 AND BankTransferTransactionId=$($payment.id)") 1 'Expired webhook'
Assert-Value (Invoke-TestSql $checkStock) $initialStock 'Late payment stock'
'PASS expiry, unpaid status guard, mismatched amount, late payment, inventory and points.'
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=1,IsSoldOut=0 WHERE Id='$item'"
$before = [int](Invoke-TestSql 'SELECT COUNT(*) FROM Orders')
# Start the six parallel buyers in a fresh shipping rate-limit window.
if ($routeWindow.Elapsed.TotalSeconds -lt 65) { Start-Sleep -Seconds (65 - $routeWindow.Elapsed.TotalSeconds) }
$requests = foreach ($n in 1..6) {
    $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $html = (New-TestCheckout).Content
    $handler = [Net.Http.HttpClientHandler]::new()
    $handler.CookieContainer = $client.Cookies
    $handler.AllowAutoRedirect = $false
    $http = [Net.Http.HttpClient]::new($handler)
    $data = [Collections.Generic.Dictionary[string,string]]::new()
    foreach ($field in 'CheckoutToken','QuotedLoyaltyPercent','QuotedLoyaltyCost','__RequestVerificationToken') {
        $data.Add($field,(Read-Field $html $field))
    }
    $data.Add('DeliveryPin',$testPin)
    $data.Add('RouteToken',(Get-TestRoute $html))
    $data.Add('RecipientName',"Race $n")
    $data.Add('RecipientPhone','0912345678')
    $data.Add('Address','Ben xe An Suong')
    $data.Add('PaymentMethod','cash')
    @{ http=$http; body=[Net.Http.FormUrlEncodedContent]::new($data) }
}
try {
    $tasks = foreach ($request in $requests) { $request.http.PostAsync("$base/Cart/Checkout",$request.body) }
    foreach ($task in $tasks) { Assert-Value ([int]$task.GetAwaiter().GetResult().StatusCode) 302 'Concurrent checkout' }
    Assert-Value (Invoke-TestSql 'SELECT COUNT(*) FROM Orders') ($before+1) 'Last portion order count'
    Assert-Value (Invoke-TestSql $checkStock) 0 'Last portion stock'
} finally { foreach ($request in $requests) { $request.http.Dispose() } }
'PASS six concurrent customers, one last portion, one successful order.'
