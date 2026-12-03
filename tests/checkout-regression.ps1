param(
    [Parameter(Mandatory)] [ValidatePattern('^CafeDuaHauTest_[A-Za-z0-9_]+$')] [string] $Database,
    [int] $Port = 5579
)

$ErrorActionPreference = 'Stop'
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
$register = Get-Page '/Account/Register'
$pwd = 'Smoke-test-only-797a'
$null = Submit '/Account/Register' $register.Content @{
    UserName = 'smoke-' + [Guid]::NewGuid().ToString('N').Substring(0,10)
    PhoneNumber = '0912345678'
    Password = $pwd
    ConfirmPassword = $pwd
}
function Invoke-TestSql($query) {
    $result = sqlcmd -S '(localdb)\MSSQLLocalDB' -d $Database -E -b -h -1 -W -Q "SET NOCOUNT ON; $query"
    if ($LASTEXITCODE -ne 0) { throw "LocalDB query failed: $result" }
    ([string]($result -join '')).Trim()
}
$item = Invoke-TestSql 'SELECT TOP (1) item.Id FROM MenuItems item WHERE item.IsPaused=0 AND EXISTS (SELECT 1 FROM MenuSizes size WHERE size.MenuItemId=item.Id) ORDER BY item.Id;'
if ($item -notmatch '^[\w-]+$') { throw 'No seeded item with sizes' }
$size = Invoke-TestSql "SELECT TOP (1) Label FROM MenuSizes WHERE MenuItemId=N'$item' ORDER BY Label;"
if ($size -notmatch '^[A-Z]+$') { throw 'Unexpected seed size' }
$null = Invoke-TestSql "UPDATE MenuItems SET StockQuantity=5, IsSoldOut=0, DiscountPercent=0, Price=123456 WHERE Id=N'$item'; UPDATE MenuSizes SET Price=123456 WHERE MenuItemId=N'$item';"
$detail = Get-Page "/Menu/Details/$item"
foreach ($invalid in 0, -1, 100, 'bad') {
    $null = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = $invalid; note = 'invalid quantity' }
}
if ((Get-Page '/Cart').Content -match 'invalid quantity') { throw 'Invalid quantity changed the cart' }

$checkout = Submit '/Cart/Add' $detail.Content @{ itemId = $item; size = $size; quantity = 1; note = 'regression item'; buyNow = 'true' }
function Submit-Checkout($page) {
    Submit '/Cart/Checkout' $page.Content @{
        CheckoutToken = Read-Field $page.Content 'CheckoutToken'
        QuotedLoyaltyPercent = Read-Field $page.Content 'QuotedLoyaltyPercent'
        RecipientName = 'Regression Receiver'
        RecipientPhone = '0912345678'
        Address = 'Regression Address'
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
if ($orderHtml -notmatch 'Regression Receiver' -or $orderHtml -notmatch 'Nội dung chuyển khoản') { throw 'Missing order or transfer instructions' }
if ((Invoke-TestSql $checkStock) -ne '4') { throw 'Checkout failed to deduct stock' }
$id = Read-Field $order.Content 'id'
if ($id -notmatch '^[a-f0-9]{32}$') { throw 'Unexpected order identifier' }
$utcCheck = "SELECT CASE WHEN ABS(DATEDIFF(second, CreatedAtUtc, SYSUTCDATETIME())) < 120 THEN 1 ELSE 0 END FROM Orders WHERE Id='$id';"
if ((Invoke-TestSql $utcCheck) -ne '1') { throw 'Order creation time was not stored as UTC' }

$reorderPath = [regex]::Match($orderHtml, 'action="([^"]*/Orders/Reorder[^"]*)"').Groups[1].Value
if (!$reorderPath) { throw 'Missing reorder form' }
$null = Invoke-TestSql ($changePrice.Replace('234567', '345678'))
$cart = Submit $reorderPath $order.Content @{}
if ([Net.WebUtility]::HtmlDecode($cart.Content) -notmatch '345\.678') { throw 'Reorder did not use the current price' }

$history = Get-Page '/Orders'
$null = Submit '/Orders/Cancel' $history.Content @{ id = $id; page = 1 }
if ((Invoke-TestSql $checkStock) -ne '5') { throw 'Cancellation failed to restore stock' }

$checkoutWithSize = Get-Page '/Cart/Checkout'
$variant = "MenuItemId=N'$item' AND Label=N'$size'"
$originalSize = Invoke-TestSql "SELECT Id FROM MenuSizes WHERE $variant;"
if ($originalSize -notmatch '^\d+$') { throw 'Seed item must have the selected variant' }
try {
    $null = Invoke-TestSql "DELETE FROM MenuSizes WHERE $variant;"
    $rejected = Submit-Checkout $checkoutWithSize
    if ([Net.WebUtility]::HtmlDecode($rejected.Content) -notmatch 'Kích cỡ của món') { throw 'Checkout accepted a removed size' }
    if ((Invoke-TestSql $checkStock) -ne '5') { throw 'Removed size checkout touched stock' }
} finally {
    $null = Invoke-TestSql "IF NOT EXISTS (SELECT 1 FROM MenuSizes WHERE $variant) INSERT INTO MenuSizes (MenuItemId, Label, Price) VALUES (N'$item', N'$size', 345678);"
}

'PASS invalid quantities, stale quote, removed size, transfer instructions, UTC, reorder at current price and stock restoration.'
