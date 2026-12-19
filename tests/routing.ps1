# Run through checkout-regression.ps1 with a fresh, isolated LocalDB database.
if ($Database -notmatch '^CafeDuaHauTest_[A-Za-z0-9_]+$' -or $Guest -or !($Routing -or $RoutingOffline)) {
    throw 'Requires isolated routing test'
}
$customer = $client
$null = Invoke-TestSql "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='$username'"
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Submit '/Account/Login' (Get-Page '/Account/Login').Content @{ UserName='admin'; Password=$pwd }
$shop = '106.698200,10.772500'
$pin = '106.705600,10.787800'
$settings = @{
    Revision=Read-Field (Get-Page '/Store').Content 'Revision'
    Opens='00:00'; Closes='00:00'; ShopAddress='Ben Thanh, HCMC'
    ShopPin=$shop; PricePerKm='5000'; FreeKm='1'; MaxKm='10'; Coupons='TEST10=10'
}
$null = Submit '/Store' (Get-Page '/Store').Content $settings
if ((Invoke-TestSql 'SELECT PricePerKm FROM OnlineSettings') -ne '5000') { throw 'Map settings failed' }
if ((Get-Page '/Store').Content -match 'name="(UseMaps|Zones|Extras)"') { throw 'Legacy settings visible' }
$client = $customer
$address = 'Nguyen Binh Khiem, HCMC'
$null = Submit '/Addresses/Save' (Get-Page '/Addresses').Content @{ address=$address; deliveryPin=$pin; primary='true' }
$page = (Submit '/Cart/Add' $detail.Content @{ itemId=$item; size=$size; quantity=1; topping='Pearl'; buyNow='true' }).Content
if ((Read-Field $page 'DeliveryPin') -ne $pin) { throw 'Default pin missing' }
$fields = @{
    CheckoutToken=Read-Field $page 'CheckoutToken'
    RecipientName='Test'; RecipientPhone='0912345678'; Address=$address; PaymentMethod='cash'
    DeliveryPin=$pin; Voucher='TEST10'; QuotedVoucher='11111'; QuotedFee='0'
}
function Get-Shipping($point, $destination=$address) {
    $data = @{ address=$destination; useCurrentLocation="true"; deliveryPin=$point; checkoutToken=$fields.CheckoutToken
        __RequestVerificationToken=Read-Field $page '__RequestVerificationToken' }
    Invoke-WebRequest "$base/Cart/Shipping" -WebSession $client -Method POST -Body $data -SkipHttpErrorCheck
}
function Assert-Rejected {
    $null = Submit '/Cart/Checkout' $page $fields
    if ((Invoke-TestSql 'SELECT COUNT(*) FROM Orders') -ne '0') { throw 'Invalid checkout accepted' }
}
$fields.Zone = 'Legacy'
Assert-Rejected
$unknown = Get-Shipping $shop 'Unknown test destination'
if ($unknown.StatusCode -ne 400) { throw 'Unverified GPS accepted' }
$response = Get-Shipping $pin
if ($RoutingOffline) {
    if ($response.StatusCode -ne 400 -or !($response.Content | ConvertFrom-Json).error) { throw 'Missing routing error' }
    Assert-Rejected
    'PASS unavailable OSRM blocks checkout'
    return
}
$quote = $response.Content | ConvertFrom-Json
$url = if ($env:Osrm__BaseUrl) { $env:Osrm__BaseUrl } else { 'http://127.0.0.1:5050' }
$raw = Invoke-RestMethod "$url/route/v1/driving/$shop;$($pin)?overview=false&radiuses=250;250"
$meters = [math]::Round($raw.routes[0].distance, [MidpointRounding]::AwayFromZero)
$fee = ($meters - 1000) * 5
if ($quote.remainingMs -lt 500000 -or $quote.remainingMs -gt 600000) { throw 'Invalid quote lifetime' }
if ($fee -le 0 -or $quote.meters -ne $meters -or $quote.fee -ne $fee) { throw "Incorrect fee $($response.Content)" }
if ($page -match 'data-route-button|pin-map' -or $page.IndexOf('checkout-bill') -lt $page.IndexOf('data-preview')) { throw 'Unexpected checkout layout' }
$null = Submit '/Addresses/Save' (Get-Page '/Addresses').Content @{ address='Ben xe An Suong'; deliveryPin=$shop }
$far = Get-Shipping $shop 'Ben xe An Suong'
if ($far.StatusCode -ne 400 -or ($far.Content | ConvertFrom-Json).error -notmatch '10 km') { throw 'Outside range accepted' }
$null = Submit '/Addresses/Save' (Get-Page '/Addresses').Content @{ address='Test nearby'; deliveryPin=$shop }
$near = (Get-Shipping $shop 'Test nearby').Content | ConvertFrom-Json
if (!$near.token -or $near.fee -ne 0) { throw 'Free radius failed' }
$fields.RouteToken = $quote.token
Assert-Rejected
$fields.QuotedFee = $fee
$fields.RouteToken = 'invalid'
Assert-Rejected
$fields.RouteToken = $quote.token
$fields.Address = 'Other destination'
Assert-Rejected
$fields.Address = $address
$fields.DeliveryPin = $shop
Assert-Rejected
$fields.DeliveryPin = $pin
$fields.preview = 'true'
$preview = (Submit '/Cart/Checkout' $page $fields).Content
if ((Read-Field $preview 'QuotedFee') -ne $fee -or (Read-Field $preview 'QuotedVoucher') -ne 11111) { throw 'Invalid preview' }
$fields.Remove('preview')
$null = Submit '/Cart/Checkout' $preview $fields
$total = 99999 + $fee
if ((Invoke-TestSql "SELECT COUNT(*) FROM Orders WHERE RouteMeters=$meters AND DeliveryFee=$fee AND TotalAmount=$total AND VoucherDiscount=11111 AND DeliveryPin='$pin'") -ne '1') { throw 'Incorrect order' }
"PASS OSRM $meters m, fee $fee, voucher 11111, total $total, saved pin, limits, tampering, COD"
