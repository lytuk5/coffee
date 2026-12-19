# Run via checkout-regression.ps1 -Online against a new test database.
if ($Database -notmatch '^CafeDuaHauTest_[A-Za-z0-9_]+$' -or $Guest -or !$Online) { throw 'Requires isolated customer checkout test' }
$customer = $client
$null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='$username' AND NOT EXISTS (SELECT 1 FROM AdminAccounts)"
$admin = $client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{ UserName='admin'; Password=$pwd }
function Set-Shop($paused) {
    $html = (Get-Page '/Store').Content
    $saved = Submit '/Store' $html @{
        Opens='00:00'; Closes='00:00'; ShopAddress='Ben Thanh'; ShopPin='106.698200,10.772500'; PricePerKm='5000'
        Coupons='TEST10=10'; Revision=Read-Field $html 'Revision'; Paused=$paused
    }
    if ($saved.Content -notmatch 'Ben Thanh') { throw 'Store settings not saved' }
}
Set-Shop 'true'
$storePage = (Get-Page '/Store').Content
foreach ($field in 'ShopAddress','ShopPin','PricePerKm','FreeKm') {
    if (!$storePage.Contains('name="' + $field + '"')) { throw "Missing shipping field $field" }
}
$invalidConfig = Submit '/Store' $storePage @{
    Revision=Read-Field $storePage 'Revision'
    UseMaps='true'; PricePerKm='-1'; FreeKm='-2'; ShopAddress=''
}
if ($invalidConfig.Content -notmatch 'validation-summary-errors' -or
    (Invoke-TestSql 'SELECT PricePerKm FROM OnlineSettings WHERE Id=1') -ne '5000') {
    throw 'Invalid shipping configuration accepted'
}
$client = $customer
$invalid = Submit '/Addresses/Save' (Get-Page '/Addresses').Content @{ address='Unknown test address'; primary='true' }
if ($invalid.Content -notmatch 'value="Unknown test address"' -or
    (Invoke-TestSql 'SELECT COUNT(*) FROM SavedAddresses') -ne '0') { throw 'Address draft lost or inserted' }
$book = Submit '/Addresses/Save' (Get-Page '/Addresses').Content @{ address='Test street'; primary='true' }
if ($book.Content -notmatch 'Test street') { throw 'Saved address missing' }
$null = Submit '/Cart/Add' $detail.Content @{itemId=$item;size=$size;quantity=1}
if ((Get-Page '/Cart').Content -match 'class="cart-item-name"') { throw 'Paused shop accepted a new item' }
$client = $admin
Set-Shop 'false'
$client = $customer
$page = Submit '/Cart/Add' $detail.Content @{ itemId=$item; size=$size; quantity=1; sugar='25'; ice='0'; topping='Pearl'; buyNow='true' }
if ($page.Content -notmatch 'Test street' -or $page.Content -match 'Pearl') { throw 'Missing default address or retired topping still visible' }
$fields = @{
    CheckoutToken=Read-Field $page.Content 'CheckoutToken'
    RecipientName='Test'; RecipientPhone='0912345678'; Address='Test street'; PaymentMethod='cash'
    DeliveryPin='106.698200,10.772500'; Voucher='test10'; QuotedFee='0'; QuotedVoucher='11111'
}
function Reject-Checkout {
    $null = Submit '/Cart/Checkout' $page.Content $fields
    if ((Invoke-TestSql 'SELECT COUNT(*) FROM Orders') -ne '0') { throw 'Unexpected order accepted' }
}
$client = $admin
Set-Shop 'true'
$client = $customer
Reject-Checkout
$client = $admin
Set-Shop 'false'
$client = $customer
$fields.Zone = 'Legacy'
Reject-Checkout
$quote = Submit '/Cart/Shipping' $page.Content $fields
$fields.RouteToken = ($quote.Content | ConvertFrom-Json).token
$fields.QuotedFee = '0'
$fields.Voucher = 'unsupported'
Reject-Checkout
$fields.Voucher = 'test10'
$fields.Note = 'n' * 501
Reject-Checkout
$fields.Remove('Note')
$fields.RecipientName = 'x' * 101
Reject-Checkout
$fields.RecipientName = 'Test'
$fields.QuotedFee = '100'
Reject-Checkout
$fields.preview = 'true'
$preview = Submit '/Cart/Checkout' $page.Content $fields
if ((Read-Field $preview.Content 'QuotedFee') -ne '0' -or (Read-Field $preview.Content 'QuotedVoucher') -ne '11111') { throw 'Incorrect preview' }
$fields.Remove('preview')
$fields.QuotedFee='0'
$result = Submit '/Cart/Checkout' $page.Content $fields
if ((Invoke-TestSql 'SELECT COUNT(*) FROM CustomerCarts') -ne '0') { throw 'Checkout did not clear member cart' }
$id = Invoke-TestSql "SELECT Id FROM Orders WHERE TotalAmount=99999 AND VoucherDiscount=11111 AND DeliveryFee=0"
if ($id -notmatch '^[a-f0-9]{32}$' -or $result.Content -match 'Pearl') { throw 'Incorrect online order' }
if ((Get-Page "/Orders/Stages?ids=$id").Content -notmatch $id) { throw 'Owner stage missing' }
$client = $admin
if ((Get-Page '/Store/Latest').Content -notmatch $id) { throw 'New order missing' }
if ((Get-Page "/Orders/Stages?ids=$id").Content -match $id) { throw 'Stage visible to other session' }
'PASS online settings, pause, mandatory routing, addresses, drink options, voucher, quote, order total and status ownership.'
