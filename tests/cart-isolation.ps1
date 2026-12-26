# Run with checkout-regression.ps1 -Guest -CartIsolation on a fresh test database.
if (!$Guest -or !$CartIsolation -or $Database -notmatch '^CafeDuaHauTest_[A-Za-z0-9_]+$') { throw 'Requires guest fixture' }
$pwd = if ($env:COFFEE_TEST_PASSWORD) { $env:COFFEE_TEST_PASSWORD } else { [guid]::NewGuid().ToString('N') }
function Add-Line($note) {
    $null = Submit '/Cart/Add' (Get-Page "/Menu/Details/$item").Content @{itemId=$item;size=$size;quantity=1;note=$note}
}
function Assert-Cart($expected) {
    $html = (Get-Page '/Cart').Content
    $notes = ([regex]::Matches($html,'<p class="cart-item-note">[^<]*(CART-[A-Z]+)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) -join ','
    if ([regex]::Matches($html, 'class="cart-item-name"').Count -ne [int][bool]$expected) { throw "Unexpected cart size for $expected" }
    if ($notes -ne $expected) { throw "Expected '$expected', got '$notes'" }
}
function Sign-OutTest {
    $null = Submit '/Account/Logout' (Get-Page '/Menu').Content @{}
}
Add-Line 'CART-GUEST'
Assert-Cart 'CART-GUEST'
$guestVersion = Read-Field (Get-Page '/Cart/Checkout').Content 'CheckoutToken'
foreach ($n in 1,2) {
    $name = "shopper$n"
    $signed = Submit '/Account/Register' (Get-Page '/Account/Register').Content @{
        UserName=$name; PhoneNumber="091234567$n"; Password=$pwd; ConfirmPassword=$pwd
    }
    if ($signed.Content -notmatch '/Account/Logout') { throw 'Registration failed' }
    Assert-Cart ''
    Add-Line 'CART-USER'
    Assert-Cart 'CART-USER'
    if ((Read-Field (Get-Page '/Cart/Checkout').Content 'CheckoutToken') -eq $guestVersion) { throw 'Shared checkout version' }
    Sign-OutTest
    Assert-Cart 'CART-GUEST'
}
$guestSession = $client
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{UserName='shopper1';Password=$pwd}
Assert-Cart 'CART-USER'
$client = $guestSession
Assert-Cart 'CART-GUEST'
$null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='shopper1'"
foreach ($login in 'admin','shopper2') {
    $signed = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{UserName=$login;Password=$pwd}
    if ($signed.Content -notmatch '/Account/Logout') { throw 'Login failed' }
    if ($login -eq 'admin') {
        Assert-Cart ''
        Add-Line 'CART-PRIVATE'
        Assert-Cart 'CART-PRIVATE'
    } else {
        Assert-Cart 'CART-USER'
    }
    Sign-OutTest
    Assert-Cart 'CART-GUEST'
}
$null = Invoke-TestSql "UPDATE OnlineSettings SET ShopAddress='Test store', ShopPin='106.694839,10.859672', FreeKm=2, PricePerKm=5000, MaxKm=10"
$html = (Get-Page '/Cart/Checkout').Content
if ((Read-Field $html 'CheckoutToken') -ne $guestVersion) { throw 'Guest version lost' }
$fields = @{CheckoutToken=$guestVersion; Address='331 quốc lộ 1A'}
$quote = (Submit '/Cart/Shipping' $html $fields).Content | ConvertFrom-Json
if (!$quote.token -or !$quote.location -or $quote.meters -gt 500 -or $quote.fee -ne 0) { throw 'Guest address not resolved' }
$fields.RouteToken=$quote.token
$fields.DeliveryPin=$quote.deliveryPin
$fields.QuotedFee=$quote.fee
$fields.RecipientName='Test Guest'
$fields.RecipientPhone='0912345678'
$fields.PaymentMethod='cash'
$null=Submit '/Cart/Checkout' $html $fields
if ((Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE CustomerAccountId IS NULL AND DeliveryFee=0 AND TotalAmount=111110 AND RouteMeters=$($quote.meters)") -ne '1') { throw 'Missing guest order' }
Assert-Cart ''
"PASS guest, two customers, admin isolation and 331 QL1A guest COD ($($quote.meters) m)"

# Start without the original browser cookies.
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$id = Invoke-TestSql "SELECT TOP 1 Id FROM Orders WHERE CustomerPhone='0912345678' AND CustomerAccountId IS NULL"
$short = $id.Substring($id.Length - 6).ToUpperInvariant()
foreach ($code in "#$short", $id) {
    $lookup = Submit '/Orders/Lookup' (Get-Page '/Orders').Content @{lookup=$code}
    if ((!$lookup.Content.Contains("#$short") -and !$lookup.Content.Contains('class="lookup-state"')) -or $lookup.Content.Contains('0912345678') -or $lookup.Content.Contains('Test Guest') -or $lookup.Content.Contains('331 ')) {
        throw 'Guest lookup missing or leaking private details'
    }
}
$wrong = Submit '/Orders/Lookup' (Get-Page '/Orders').Content @{lookup='0912345679'}
if ($wrong.Content.Contains("#$short")) { throw 'Wrong phone accepted' }
"PASS short and full guest codes, privacy and wrong phone rejection"
