# Test fixtures only. The caller starts Kestrel with a localhost development certificate and a fresh LocalDB.
param(
    [Parameter(Mandatory)][ValidatePattern('^CafeDuaHauTest_[a-f0-9]{32}$')][string]$Database,
    [Parameter(Mandatory)][int]$Port,
    [Parameter(Mandatory)][int]$HttpPort,
    [Parameter(Mandatory)][string]$BuildDir
)
$ErrorActionPreference = 'Stop'
$base = "https://localhost:$Port"
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
function Read-Page($path) {
    Invoke-WebRequest "$base$path" -WebSession $client -SkipCertificateCheck -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
}
function Find-Field($page,$key) {
    $found = [regex]::Match($page.Content, 'name="'+$key+'"[^>]*value="([^"]+)"')
    if (!$found.Success) { throw "Missing $key, HTTP $($page.StatusCode)" }
    [Net.WebUtility]::HtmlDecode($found.Groups[1].Value)
}
function Send-Form($path,$page,$fields) {
    $fields.__RequestVerificationToken = Find-Field $page '__RequestVerificationToken'
    Invoke-WebRequest "$base$path" -MaximumRedirection 5 -Method POST -Body $fields -WebSession $client -SkipCertificateCheck -SkipHttpErrorCheck
}
function Query-Fixture($sql) {
    $r = sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d $Database -b -I -h -1 -W -Q "SET NOCOUNT ON; $sql"
    if ($LASTEXITCODE) { throw 'SQL fixture failed' }
    ("$r").Trim()
}
function Require-True($value,$description) {
    if (!$value) { throw $description }
}
function Read-Qr([byte[]]$png) {
    $stream = [IO.MemoryStream]::new($png)
    $bitmap = [Drawing.Bitmap]::new($stream)
    try {
        $rect = [Drawing.Rectangle]::new(0,0,$bitmap.Width,$bitmap.Height)
        $data = $bitmap.LockBits($rect,[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $pixels = [byte[]]::new($data.Stride*$data.Height)
        [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)
        $bitmap.UnlockBits($data)
        $reader = [ZXing.BarcodeReaderGeneric]::new()
        $reader.Decode($pixels,$bitmap.Width,$bitmap.Height,[ZXing.RGBLuminanceSource+BitmapFormat]::BGRA32).Text
    } finally { $bitmap.Dispose(); $stream.Dispose() }
}
Add-Type -Path "$BuildDir/zxing.dll"
Add-Type -Path "$BuildDir/Otp.NET.dll"
$http = Invoke-WebRequest "http://127.0.0.1:$HttpPort/Menu" -SkipHttpErrorCheck -MaximumRedirection 0 -ErrorAction SilentlyContinue
Require-True ($http.StatusCode -in 307,308,400) 'HTTP not protected'
$register = Read-Page '/Account/Register'
$site = Invoke-WebRequest "$base/Menu" -Headers @{Host="coffee.example.test"} -SkipCertificateCheck
Require-True ($site.Headers['Strict-Transport-Security'] -match 'max-age=') 'HSTS on production host'
foreach ($key in 'Content-Security-Policy','X-Content-Type-Options','X-Frame-Options','Referrer-Policy') {
    Require-True $register.Headers[$key] "Missing $key"
}
Require-True ($register.Headers['Cache-Control'] -match 'no-store') 'Page cache'
$pwd = [guid]::NewGuid().ToString('N')
$null = Send-Form '/Account/Register' $register @{ UserName='TestSecurity'; PhoneNumber='0912345678'; Password=$pwd; ConfirmPassword=$pwd }
# Keep all six submissions in the same fixed window.
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$approval = Read-Page '/Account/Register'
foreach ($n in 1..5) {
    $limited = Send-Form '/Account/Register' $approval @{}
    if ($n -lt 5) { Require-True ($limited.StatusCode -ne 429) 'Registration limited too early' }
}
Require-True ($limited.StatusCode -eq 429) 'Expected registration limit'
'PASS registration rate limit'
Require-True ((Query-Fixture 'SELECT COUNT(*) FROM AdminAccounts') -eq '0') 'Expected fresh fixture'
$null = Query-Fixture "INSERT INTO AdminAccounts(UserName,PasswordHash) SELECT 'admin',PasswordHash FROM CustomerAccounts WHERE UserName='TestSecurity'"
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
function Login-TestAdmin($code='') {
    Send-Form '/Account/Login' (Read-Page '/Account/Login') @{ UserName='admin'; Password=$pwd; AdminCode=$code }
}
$null = Login-TestAdmin
$cookie = $client.Cookies.GetCookies([uri]$base)['.DuaHau.Account']
Require-True ($cookie.HttpOnly -and $cookie.Secure) 'Cookie flags'
'PASS HTTPS, HSTS, headers, no-store, Secure and HttpOnly'
$profile = Read-Page '/Account/Profile'
Require-True ($profile.Content -match 'LogoutAll') 'Profile logout link'
# A dedicated, disposable local connection to check active chat revocation.
$chat = [Net.WebSockets.ClientWebSocket]::new()
$handler = [Net.Http.HttpClientHandler]::new()
$handler.ServerCertificateCustomValidationCallback = [Net.Http.HttpClientHandler]::DangerousAcceptAnyServerCertificateValidator
$handler.CookieContainer = $client.Cookies
$invoker = [Net.Http.HttpMessageInvoker]::new($handler)
$timeout = [Threading.CancellationTokenSource]::new(15000)
$chat.ConnectAsync([uri]"wss://localhost:$Port/cafe-chat",$invoker,$timeout.Token).GetAwaiter().GetResult() | Out-Null
$hello = [Text.Encoding]::UTF8.GetBytes('{"protocol":"json","version":1}'+[char]30)
$chat.SendAsync([ArraySegment[byte]]::new($hello),[Net.WebSockets.WebSocketMessageType]::Text,$true,$timeout.Token).GetAwaiter().GetResult() | Out-Null
$buf = [ArraySegment[byte]]::new([byte[]]::new(4096))
$reply = $chat.ReceiveAsync($buf,$timeout.Token).GetAwaiter().GetResult()
Require-True ($reply.Count -gt 0) 'Chat handshake'
$old = $client
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Login-TestAdmin
$null = Send-Form '/Account/LogoutAll' (Read-Page '/Account/Profile') @{}
$client = $old
Require-True ((Read-Page '/Account/Security').StatusCode -eq 302) 'Second session should be invalidated'
try {
    $closed = $chat.ReceiveAsync($buf,$timeout.Token).GetAwaiter().GetResult()
    Require-True ($closed.MessageType -eq 'Close' -or [Text.Encoding]::UTF8.GetString($buf.Array,0,$closed.Count) -match '"type":7') 'Chat still open'
} catch [Net.WebSockets.WebSocketException] {
    if ($timeout.IsCancellationRequested) { throw }
} finally { $chat.Dispose(); $invoker.Dispose(); $timeout.Dispose() }
'PASS logout on all devices and active chat revocation'
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Login-TestAdmin
$setup = Send-Form '/Account/Security' (Read-Page '/Account/Security') @{password=$pwd}
$token = Find-Field $setup 'token'
$image = [regex]::Match($setup.Content,'data:image/png;base64,([^"]+)').Groups[1].Value
$uri = Read-Qr ([Convert]::FromBase64String([Net.WebUtility]::HtmlDecode($image)))
$key = [regex]::Match($uri,'secret=([A-Z2-7]+)').Groups[1].Value
Require-True ($key.Length -gt 20) 'Setup QR'
$totp = [OtpNet.Totp]::new([OtpNet.Base32Encoding]::ToBytes($key),30,[OtpNet.OtpHashMode]::Sha1,6,$null)
$code = $totp.ComputeTotp()
$confirmed = Send-Form '/Account/Security' $setup @{password=$pwd;token=$token;code=$code}
Require-True ($confirmed.Content -match '<code>[A-F0-9]{32}</code>') 'MFA enrollment'
$challenge = Login-TestAdmin
Require-True ($challenge.Content -match 'name="AdminCode"') 'MFA challenge'
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Login-TestAdmin ($totp.ComputeTotp([DateTime]::UtcNow.AddSeconds(30)))
Require-True ((Read-Page '/Account/Audit').Content -match 'Account.Login') 'MFA login and audit'
$recovery = [regex]::Match($confirmed.Content,'<code>([A-F0-9]{32})</code>').Groups[1].Value
$null = Send-Form '/Account/Security' (Read-Page '/Account/Security') @{password=$pwd;code=$recovery}
Require-True ((Query-Fixture 'SELECT COUNT(*) FROM AdminFactors') -eq '0') 'Disable MFA with recovery code'
Require-True ((Query-Fixture "SELECT COUNT(*) FROM AdminAccounts a JOIN CustomerAccounts c ON c.PasswordHash=a.PasswordHash WHERE c.UserName='TestSecurity'") -eq '1') 'Unexpected password change'
'PASS MFA enrollment, challenge, TOTP sign-in, audit and unchanged password'
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$null = Login-TestAdmin
$null = Send-Form '/PaymentSettings' (Read-Page '/PaymentSettings') @{
    BankName='MBBank'; AccountNumber='0000000003781'; AccountName='TEST RECEIVER'
}
Require-True ((Query-Fixture 'SELECT BankCode FROM PaymentSettings WHERE Id=1') -eq 'MB') 'Admin saved MB recipient'
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$item = Query-Fixture "SELECT TOP 1 MenuItemId FROM MenuSizes ORDER BY MenuItemId"
$size = Query-Fixture "SELECT TOP 1 Label FROM MenuSizes WHERE MenuItemId='$item' ORDER BY Label"
$null = Query-Fixture "UPDATE MenuItems SET StockQuantity=3, IsSoldOut=0, IsPaused=0, DiscountPercent=0 WHERE Id='$item'; UPDATE MenuSizes SET Price=42000 WHERE MenuItemId='$item'"
$checkout = Send-Form '/Cart/Add' (Read-Page "/Menu/Details/$item") @{itemId=$item;size=$size;quantity=1;buyNow='true'}
$pin = '106.613268,10.843652'
$null = Query-Fixture "UPDATE OnlineSettings SET ShopAddress='Ben Thanh',ShopPin='$pin',PricePerKm=5000"
$quote = Send-Form '/Cart/Shipping' $checkout @{
    CheckoutToken=Find-Field $checkout 'CheckoutToken'
    DeliveryPin=$pin; Address='Ben xe An Suong'
}
$placed = Send-Form '/Cart/Checkout' $checkout @{
    DeliveryPin=$pin; RouteToken=($quote.Content | ConvertFrom-Json).token
    CheckoutToken = Find-Field $checkout 'CheckoutToken'
    QuotedLoyaltyPercent = Find-Field $checkout 'QuotedLoyaltyPercent'
    QuotedLoyaltyCost = Find-Field $checkout 'QuotedLoyaltyCost'
    RecipientName='Test'; RecipientPhone='0912345678'; Address='Ben xe An Suong'; PaymentMethod='transfer'
}
$id=Find-Field $placed 'id'
Require-True ($placed.Content -match '/Orders/TransferQr' -and $placed.Content -notmatch 'vietqr.app') 'Local QR'
$qr = Read-Page "/Orders/TransferQr/$id"
$data = Read-Qr $qr.Content
Require-True ($data.Contains('97042201130000000003781') -and $data.Contains('540542000') -and $data.Contains("DH$id")) 'QR bank/amount/reference'
$client = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
Require-True ((Read-Page "/Orders/TransferQr/$id").StatusCode -eq 404) 'QR scope'
'PASS local VietQR bank, amount, reference and order ownership'
