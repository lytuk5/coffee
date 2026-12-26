param(
    [Parameter(Mandatory)] [ValidatePattern('^CafeDuaHauTest_[A-Za-z0-9_]+$')] [string] $Database,
    [int] $Port = 5579,
    [switch] $Guest,
    [switch] $CartIsolation,
    [switch] $Operations,
    [switch] $Online,
    [switch] $Routing,
    [switch] $RoutingOffline,
    [switch] $Webhook
)

$ErrorActionPreference = 'Stop'
Import-Module Microsoft.PowerShell.Utility
$base = "http://127.0.0.1:$Port"
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
function Get-Page($path) { Invoke-WebRequest "$base$path" -WebSession $client -UseBasicParsing }
function Read-Field($html, $name) {
    $match = [regex]::Match($html, 'name="' + [regex]::Escape($name) + '"[^>]*value="([^"]*)"')
    if (!$match.Success) { throw "Missing field $name" }
    [Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
}
function Submit($path, $html, $data) {
    $data.__RequestVerificationToken = Read-Field $html '__RequestVerificationToken'
    Invoke-WebRequest "$base$path" -Method POST -WebSession $client -UseBasicParsing -Body $data
}
if (!$Guest) {
    $register = Get-Page '/Account/Register'
    $pwd = if ($env:COFFEE_TEST_PASSWORD) { $env:COFFEE_TEST_PASSWORD } else { [guid]::NewGuid().ToString('N') }
    $username = 'smoke-' + [Guid]::NewGuid().ToString('N').Substring(0,10)
    $registered = Submit '/Account/Register' $register.Content @{
        UserName = $username
        PhoneNumber = '0912345678'
        Password = $pwd
        ConfirmPassword = $pwd
    }
    if ($registered.Content -notmatch "/Account/Logout") { throw "Registration failed" }
    $signedOut = Submit "/Account/Logout" $registered.Content @{}
    if ($signedOut.Content -match "/Account/Logout") { throw "Logout failed" }
    $login = Get-Page "/Account/Login"
    $rejected = Submit "/Account/Login" $login.Content @{ UserName = $username; Password = "incorrect" }
    if ($rejected.Content -match "/Account/Logout") { throw "Incorrect password accepted" }
    $signedIn = Submit "/Account/Login" $rejected.Content @{ UserName = $username; Password = $pwd }
    if ($signedIn.Content -notmatch "/Account/Logout") { throw "Customer login failed" }
    $profile = Get-Page '/Account/Profile'
    if ($signedIn.Content -notmatch 'data-profile-url' -or $profile.Content -notmatch 'data-profile-info' -or
        $profile.Content -notmatch [regex]::Escape($username) -or $profile.Content -notmatch 'points-value">0 ') {
        throw 'New customer profile or initial points missing'
    }
    Write-Output "PASS registration, logout, wrong password rejection, login and initial points."
}
function Invoke-TestSql($query) {
    $result = sqlcmd -S '(localdb)\MSSQLLocalDB' -d $Database -E -I -b -h -1 -W -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "LocalDB query failed: $result" }
    ([string]($result -join '')).Trim()
}
$item = Invoke-TestSql 'SELECT TOP (1) item.Id FROM MenuItems item WHERE item.IsPaused=0 AND EXISTS (SELECT 1 FROM MenuSizes size WHERE size.MenuItemId=item.Id) ORDER BY item.Id;'
if ($item -notmatch '^[\w-]+$') { throw 'No seeded item with sizes' }
$size = Invoke-TestSql "SELECT TOP (1) Label FROM MenuSizes WHERE MenuItemId=N'$item' ORDER BY Label;"
if ($size -notmatch '^[A-Z]+$') { throw 'Unexpected seed size' }
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=5, IsSoldOut=0, DiscountPercent=10, Price=123456 WHERE Id=N'$item'; UPDATE MenuSizes SET Price=123456 WHERE MenuItemId=N'$item';"
$detail = Get-Page "/Menu/Details/$item"
if ($CartIsolation) {
    & "$PSScriptRoot/cart-isolation.ps1"
    return
}
if ($Routing -or $RoutingOffline) {
    & "$PSScriptRoot/routing.ps1"
    return
}
if ($Online) {
    & "$PSScriptRoot/online-ordering.ps1"
    return
}
$testPin = '106.613268,10.843652'
$null = Invoke-TestSql "UPDATE OnlineSettings SET ShopAddress='Ben Thanh',ShopPin='$testPin',PricePerKm=5000"
$quotes = @{}
$routeWindow = [Diagnostics.Stopwatch]::StartNew()
function Get-TestRoute($html) {
    $key = Read-Field $html 'CheckoutToken'
    if (!$quotes.ContainsKey($key)) {
        $result = Submit '/Cart/Shipping' $html @{CheckoutToken=$key; DeliveryPin=$testPin; Address='Ben xe An Suong'}
        $quotes[$key] = ($result.Content | ConvertFrom-Json).token
    }
    $quotes[$key]
}
foreach ($invalid in 0, -1, 100, 'bad') {
    $null = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = $invalid; note = 'invalid quantity' }
}
if ((Get-Page '/Cart').Content -match 'invalid quantity') { throw 'Invalid quantity changed the cart' }

if ($Guest) {
    # Fill a separate session and verify that merging an existing line is still allowed.
    $originalClient = $client
    $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $token = Read-Field (Get-Page "/Menu/Details/$item").Content '__RequestVerificationToken'
    $null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=99 WHERE Id=N'$item'"
    foreach ($n in (1..51 + 1)) {
        $data = @{ itemId=$item; size=$size; quantity=1; note="line-$n"; __RequestVerificationToken=$token }
        $reply = Invoke-RestMethod "$base/Cart/Add" -Method POST -WebSession $client -Body $data -Headers @{'X-Cart-Update'='1'}
        if ($n -eq 51 -and (!$reply.error -or $reply.count -ne 50)) { throw 'Cart row limit failed' }
        if ($n -ne 51 -and $reply.error) { throw "Unexpected reject $n" }
    }
    if ($reply.count -ne 51) { throw 'Existing line merge failed' }
    $null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=5 WHERE Id=N'$item'"
    $client = $originalClient
    'PASS 50 cart rows, refused row 51 and merged existing row'
}
# Exercise inline cart updates before creating the checkout quote.
$null = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = 1 }
$html = (Get-Page '/Cart').Content
$key = Read-Field $html 'key'
function Assert-CartQuantity($action, $fields, $expected) {
    $fields.key = $key
    $fields.revision = Read-Field (Get-Page '/Cart').Content 'revision'
    $fields.__RequestVerificationToken = Read-Field $html '__RequestVerificationToken'
    $response = Invoke-WebRequest "$base/Cart/$action" -Method POST -WebSession $client -Body $fields -Headers @{ 'X-Cart-Update' = '1' }
    if ($fields.quantity -eq 6) {
        if ($response.Content -notmatch 'data-error="[^"]+"') { throw 'Missing inline stock error' }
        if ((Get-Page '/Cart').Content -match 'data-error="[^"]+"') { throw 'Repeated inline error' }
    }
    if ($expected -eq 0) {
        if ($response.Content -match 'name="key"') { throw 'Last cart line was not removed' }
    } elseif ((Read-Field $response.Content 'quantity') -ne "$expected") {
        throw "$action expected quantity $expected"
    }
}
Assert-CartQuantity Update @{ delta = 9 } 2
Assert-CartQuantity SetQuantity @{ quantity = 5 } 5
Assert-CartQuantity Update @{ delta = 1 } 5
Assert-CartQuantity SetQuantity @{ quantity = 6 } 5
Assert-CartQuantity SetQuantity @{ quantity = 0 } 5
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=1 WHERE Id=N'$item'"
Assert-CartQuantity ReduceToStock @{} 1
Assert-CartQuantity Update @{ delta = -1 } 0
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=5 WHERE Id=N'$item'"
'PASS inline cart updates, quantity limits, stock reduction and last line removal.'
$checkout = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = 1; note = 'regression item'; buyNow = 'true' }
if ($checkout.Content -notmatch '<option value="transfer"' -or $checkout.Content -notmatch 'id="transfer-help"') {
    throw 'Checkout did not offer configured bank transfer with payment instructions'
}
if ($checkout.Content -match 'name="PointsUserName"') { throw 'Non-admin checkout offered assisted points' }
function Submit-Checkout($page) {
    Submit '/Cart/Checkout' $page.Content @{
        DeliveryPin = $testPin
        RouteToken = Get-TestRoute $page.Content
        CheckoutToken = Read-Field $page.Content 'CheckoutToken'
        QuotedLoyaltyPercent = Read-Field $page.Content 'QuotedLoyaltyPercent'
        QuotedLoyaltyCost = Read-Field $page.Content 'QuotedLoyaltyCost'
        RecipientName = 'Regression Receiver'
        RecipientPhone = '0912345678'
        Address = 'Ben xe An Suong'
        PaymentMethod = 'transfer'
    }
}

$changePrice = "UPDATE MenuItems SET Price=234567 WHERE Id=N'$item'; UPDATE MenuSizes SET Price=234567 WHERE MenuItemId=N'$item';"
$null = Invoke-TestSql $changePrice
$requote = Submit-Checkout $checkout
if ([Net.WebUtility]::HtmlDecode($requote.Content) -notmatch 'Giá món đã thay đổi') { throw 'Checkout accepted a stale price' }
$checkStock = "SELECT StockQuantity FROM MenuItems WHERE Id=N'$item';"
if ((Invoke-TestSql $checkStock) -ne '5') { throw 'Stale checkout touched stock' }

$order = Submit-Checkout $requote
$orderHtml = [Net.WebUtility]::HtmlDecode($order.Content)
if ($orderHtml -notmatch 'Thanh toán chuyển khoản' -or $orderHtml -notmatch 'Nội dung chuyển khoản' -or
    $orderHtml -notmatch 'Số tiền</dt><dd>211\.110' -or $orderHtml -match 'ConfirmDemoPayment|VietQR') { throw 'Missing order or transfer instructions with payable amount' }
if ((Invoke-TestSql $checkStock) -ne '4') { throw 'Checkout failed to deduct stock' }
function Read-PaymentOrder($page) {
    $match = [regex]::Match($page.Content, 'data-check="/Orders/PaymentStatus/([0-9a-f]{32})')
    if (!$match.Success) { throw 'Expected payment status URL with order ID' }
    $match.Groups[1].Value
}
$id = Read-PaymentOrder $order
if ($id -notmatch '^[a-f0-9]{32}$') { throw 'Unexpected order identifier' }
if ($Guest) {
    $ownerCheck = "SELECT CASE WHEN CustomerAccountId IS NULL AND LEN(CustomerKey)=64 AND LoyaltyDiscountPercent=0 AND LoyaltyDiscountAmount=0 AND LoyaltyOrdersUsed=0 AND TotalAmount=211110 THEN 1 ELSE 0 END FROM Orders WHERE Id='$id';"
    if ((Invoke-TestSql $ownerCheck) -ne '1') { throw 'Guest order did not get only the item discount' }
    $retry = Submit-Checkout $requote
    if ($retry.Content -notmatch $id -or (Invoke-TestSql $checkStock) -ne '4') { throw 'Guest checkout retry was not idempotent' }

    $batchPath = "/Orders/PaymentStatuses?ids=$id&ids=$([guid]::NewGuid().ToString('N'))"
    if ((Get-Page $batchPath).Content -ne ('["' + $id + '"]')) { throw 'Incorrect waiting order list' }
    $ownerSession = $client
    try {
        $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
        if ((Get-Page $batchPath).Content -ne '[]') { throw 'Guest payment status exposed to another session' }
        $otherHistory = Get-Page '/Orders'
        if ($otherHistory.Content -match $id) { throw 'Guest order was visible in a different session' }
        $null = Submit '/Orders/Cancel' (Get-Page '/Cart').Content @{ id = $id; page = 1 }
        if ((Invoke-TestSql $checkStock) -ne '4') { throw 'Another browser cancelled a guest order' }
    } finally {
        $client = $ownerSession
    }
}
$recipient = Invoke-TestSql "SELECT BankTransferRecipient FROM Orders WHERE Id='$id';"
foreach ($part in ($recipient -split ' · ')) {
    if (!$part -or !$orderHtml.Contains($part)) { throw 'Missing transfer recipient field' }
}
$summary = [Net.WebUtility]::HtmlDecode((Get-Page '/Orders').Content)
if ($summary -match 'Regression Receiver' -or !$summary.Contains('R*** R***') -or !$summary.Contains("/Orders/Payment/$id") -or $summary -notmatch 'Xem thông tin chuyển khoản') {
    throw 'Missing payment link in order history'
}
$utcCheck = "SELECT CASE WHEN ABS(DATEDIFF(second, CreatedAtUtc, SYSUTCDATETIME())) < 120 THEN 1 ELSE 0 END FROM Orders WHERE Id='$id';"
if ((Invoke-TestSql $utcCheck) -ne '1') { throw 'Order creation time was not stored as UTC' }

if ($orderHtml -match '/Orders/Reorder') { throw 'Pending order displayed the reorder button' }
$token = Read-Field $order.Content '__RequestVerificationToken'
$blocked = Invoke-WebRequest "$base/Orders/Reorder/$id" -Method POST -WebSession $client -UseBasicParsing -SkipHttpErrorCheck -Body @{ __RequestVerificationToken = $token }
if ([Net.WebUtility]::HtmlDecode($blocked.Content) -notmatch 'Chỉ có thể đặt lại đơn đã hủy hoặc đã giao hàng') { throw 'Pending order could be reordered' }

$history = Submit '/Orders/Cancel' $order.Content @{ id = $id; page = 1 }
if (!$Webhook -and !$env:BankTransfer__WebhookApiKey) {
    if ((Invoke-TestSql $checkStock) -ne '4') { throw 'Unreviewed cancellation released stock' }
    $customerSession = $client
    $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    if ($Guest) {
        $username = 'review-test'
        $pwd = if ($env:COFFEE_TEST_PASSWORD) { $env:COFFEE_TEST_PASSWORD } else { [guid]::NewGuid().ToString('N') }
        $null = Submit '/Account/Register' (Get-Page '/Account/Register').Content @{
            UserName=$username; PhoneNumber='0912345678'; Password=$pwd; ConfirmPassword=$pwd
        }
        $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    }
    $null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='$username'"
    $null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{ UserName='admin'; Password=$pwd }
    $adminPage = (Get-Page '/AdminOrders').Content
    $null = Submit '/Orders/ReportTransfer' $adminPage @{id=$id}
    if ((Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE Id='$id' AND TransferReportedAtUtc IS NOT NULL") -ne '0') { throw 'Non-owner reported a transfer' }
    $null = Submit '/AdminOrders/SetStatus' $adminPage @{id=$id; status='Cancelled'; expectedStatus='Pending'}
    if ((Invoke-TestSql $checkStock) -ne '4') { throw 'Manual reconciliation bypassed' }
    foreach ($attempt in 1..2) {
        $null = Submit '/AdminOrders/RejectManualTransfer' $adminPage @{id=$id; checkedStatement='true'; reported='false'}
    }
    $client = $customerSession
    $history = Get-Page '/Orders'
}
if ((Invoke-TestSql $checkStock) -ne '5') { throw 'Cancellation failed to restore stock' }

$historyHtml = [Net.WebUtility]::HtmlDecode($history.Content)
$reorderPath = [regex]::Match($historyHtml, 'action="([^"]*/Orders/Reorder[^"]*)"').Groups[1].Value
if (!$reorderPath) { throw 'Cancelled order did not display the reorder button' }
$null = Invoke-TestSql ($changePrice.Replace('234567', '345678'))
$cart = Submit $reorderPath $history.Content @{}
if ([Net.WebUtility]::HtmlDecode($cart.Content) -notmatch '311\.110') { throw 'Reorder did not use the current price' }

$null = Invoke-TestSql ($changePrice.Replace('234567', '345679'))
$checkoutWithSize = Get-Page '/Cart/Checkout'
$checkoutHtml = [Net.WebUtility]::HtmlDecode($checkoutWithSize.Content)
$dialog = [regex]::Match($checkoutHtml, '(?s)<dialog id="checkout-dialog".*?</dialog>').Value
if ($dialog -notmatch 'Giá món đã thay đổi. Vui lòng kiểm tra tổng tiền trước khi đặt hàng\.') {
    throw 'Changed price was not reported inside the checkout dialog'
}
$variant = "MenuItemId=N'$item' AND Label=N'$size'"
$originalSize = Invoke-TestSql "SELECT Id FROM MenuSizes WHERE $variant;"
if ($originalSize -notmatch '^\d+$') { throw 'Seed item must have the selected variant' }
try {
    $null = Invoke-TestSql "DELETE FROM MenuSizes WHERE $variant;"
    $rejected = Submit-Checkout $checkoutWithSize
    if ([Net.WebUtility]::HtmlDecode($rejected.Content) -notmatch "Size $size đã ngừng bán") { throw 'Checkout accepted a removed size' }
    if ((Invoke-TestSql $checkStock) -ne '5') { throw 'Removed size checkout touched stock' }
} finally {
    $null = Invoke-TestSql "IF NOT EXISTS (SELECT 1 FROM MenuSizes WHERE $variant) INSERT INTO MenuSizes (MenuItemId, Label, Price) VALUES (N'$item', N'$size', 345678);"
}

if (!$Webhook -and !$Guest -and !$env:BankTransfer__WebhookApiKey) {
    $placed = Submit-Checkout (Get-Page '/Cart/Checkout')
    $manualId = Read-PaymentOrder $placed
    if ($manualId -notmatch '^[0-9a-f]{32}$' -or $placed.Content -notmatch '/Orders/TransferQr') { throw 'Missing real QR' }
    if ($placed.Content -notmatch 'ReportTransfer') { throw 'Missing report button' }
    foreach ($n in 1..2) { $null = Submit '/Orders/ReportTransfer' $placed.Content @{id=$manualId} }
    $null = Submit '/Orders/Cancel' $placed.Content @{id=$manualId}
    if ((Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE Id='$manualId' AND TransferReportedAtUtc IS NOT NULL AND TransferConfirmedAtUtc IS NULL AND Status=0") -ne '1') { throw 'Report lost or treated as payment' }
    $null = Invoke-TestSql "UPDATE Orders SET CreatedAtUtc=DATEADD(minute,-21,SYSUTCDATETIME()) WHERE Id='$manualId' AND ManualTransfer=1"
    $null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='$username' AND NOT EXISTS (SELECT 1 FROM AdminAccounts)"
    $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{ UserName='admin'; Password=$pwd }
    $adminHtml = (Get-Page '/AdminOrders').Content
    if ((Get-Page '/AdminOrders?payment=review').Content -notmatch $manualId) { throw 'Missing statement review' }
    $null = Submit '/AdminOrders/RejectManualTransfer' $adminHtml @{id=$manualId; reported='false'; checkedStatement='true'}
    if ($adminHtml -notmatch 'ConfirmManualTransfer') { throw 'Missing manual action' }
    foreach ($attempt in 1..2) {
        $null = Submit '/AdminOrders/ConfirmManualTransfer' $adminHtml @{ id=$manualId }
    }
    if ((Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE Id='$manualId' AND ManualTransfer=1 AND Status=0 AND TransferConfirmedAtUtc IS NOT NULL AND BankTransferTransactionId IS NULL") -ne '1') { throw 'Manual confirmation failed' }
    'PASS bank QR and manual admin confirmation after QR expiry'
}
if ($Webhook) {
    if (!$env:BankTransfer__WebhookApiKey -or !$env:BankTransfer__AccountNumber) {
        throw 'Set the demo webhook key and account number in this terminal'
    }
    $correctHeaders = @{ Authorization = "Apikey $env:BankTransfer__WebhookApiKey" }

    function Send-Transfer($transfer, $headers = $correctHeaders) {
        if (!$transfer.transactionDate) {
            $transfer = $transfer.Clone()
            $transfer.transactionDate = [DateTime]::UtcNow.AddHours(7).ToString('yyyy-MM-dd HH:mm:ss')
        }
        $body = $transfer | ConvertTo-Json -Compress
        Invoke-WebRequest "$base/webhooks/sepay" -Method POST -Headers $headers -ContentType 'application/json' -Body $body -SkipHttpErrorCheck
    }

    $placed = Submit-Checkout (Get-Page '/Cart/Checkout')
    $pendingId = Read-PaymentOrder $placed
    if ($pendingId -notmatch '^[0-9a-f]{32}$') { throw 'Missing pending transfer order' }
    $total = [int](Invoke-TestSql "SELECT TotalAmount FROM Orders WHERE Id='$pendingId'")
    $payment = @{
        id = [Random]::Shared.NextInt64(1, [long]::MaxValue)
        content = "DH-$pendingId"
        transferAmount = $total
        transferType = 'in'
        gateway = $env:BankTransfer__BankCode
        accountNumber = $env:BankTransfer__AccountNumber
    }
    if ((Send-Transfer $payment @{}).StatusCode -ne 401) { throw 'Unauthenticated webhook was not rejected' }
    $wrongAmount = $payment.Clone()
    $wrongAmount.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
    $wrongAmount.transferAmount--
    $null = Send-Transfer $wrongAmount
    $wrongAccount = $payment.Clone()
    $wrongAccount.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
    $wrongAccount.accountNumber += '1'
    $null = Send-Transfer $wrongAccount
    $wrongBank = $payment.Clone()
    $wrongBank.id = [Random]::Shared.NextInt64(1,[long]::MaxValue)
    $wrongBank.gateway = 'Unknown'
    $null = Send-Transfer $wrongBank
    $wrongBank.gateway = $payment.gateway
    $null = Send-Transfer $wrongBank
    $confirmation = "SELECT IIF(TransferConfirmedAtUtc IS NULL, 'pending', 'confirmed') FROM Orders WHERE Id='$pendingId'"
    if ((Invoke-TestSql $confirmation) -ne 'pending') { throw 'Wrong amount or account confirmed the order' }

    $null = Invoke-TestSql "UPDATE Orders SET CreatedAtUtc=DATEADD(minute,-16,SYSUTCDATETIME()) WHERE Id='$pendingId'"
    $payment.transactionDate = [DateTime]::UtcNow.AddHours(7).AddMinutes(-2).ToString('yyyy-MM-dd HH:mm:ss')
    $response = Send-Transfer $payment
    $payment.Remove('transactionDate')
    if ($response.StatusCode -ne 200 -or !(ConvertFrom-Json $response.Content).success) {
        throw 'Valid bank transfer notification was rejected'
    }
    $record = "SELECT CONCAT(BankTransferTransactionId, '|', TransferConfirmedAtUtc) FROM Orders WHERE Id='$pendingId'"
    $saved = Invoke-TestSql $record
    if (!$saved.StartsWith("$($payment.id)|") -or (Invoke-TestSql $confirmation) -ne 'confirmed') {
        throw 'Valid bank transfer did not confirm the order'
    }
    $null = Send-Transfer $payment
    if ((Invoke-TestSql $record) -ne $saved) { throw 'Duplicate webhook modified the confirmed payment' }
    if ([Net.WebUtility]::HtmlDecode((Get-Page '/Orders').Content) -notmatch 'Đã xác nhận nhận tiền') {
        throw 'Customer payment status did not show confirmation'
    }

    $detail = Get-Page "/Menu/Details/$item"
    $checkout = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = 1; buyNow = 'true' }
    $placed = Submit-Checkout $checkout
    $cancelledId = Read-PaymentOrder $placed
    if ($cancelledId -notmatch '^[0-9a-f]{32}$' -or $cancelledId -eq $pendingId) { throw 'Missing second transfer order' }
    $null = Submit '/Orders/Cancel' $placed.Content @{ id = $cancelledId; page = 1 }
    $stockBeforeLatePayment = Invoke-TestSql $checkStock
    $payment.content = "DH-$cancelledId"
    $null = Send-Transfer $payment
    $late = "SELECT CONCAT(Status, '|', COALESCE(CONVERT(varchar(20), BankTransferTransactionId), 'none')) FROM Orders WHERE Id='$cancelledId'"
    if ((Invoke-TestSql $late) -ne '1|none') { throw 'The same transaction ID was accepted for another order' }
    $payment.id = [Random]::Shared.NextInt64(1, [long]::MaxValue)
    $null = Send-Transfer $payment
    if ((Invoke-TestSql $late) -ne "1|$($payment.id)" -or (Invoke-TestSql $checkStock) -ne $stockBeforeLatePayment) {
        throw 'Late transfer was not recorded without reopening the cancelled order'
    }
    'PASS automatic transfer authentication, account and amount matching, duplicate callbacks, customer status, and late transfers.'
}

'PASS invalid quantities, stale quote, removed size, transfer instructions, UTC, reorder at current price and stock restoration.'

if ($Operations) { & "$PSScriptRoot/order-operations.ps1" }
