param([string]$BaseUrl = 'http://localhost:53721')
$ErrorActionPreference='Stop'
function Assert($condition, $name) { if (!$condition) { throw "FAIL $name" }; Write-Host "PASS $name" }
foreach($route in @('/Products','/Products/Create','/Orders','/Orders/Create')) {
    $response=Invoke-WebRequest "$BaseUrl$route" -UseBasicParsing
    Assert ($response.StatusCode -eq 200) "GET $route"
}
[xml]$cfg=Get-Content (Join-Path (Split-Path $PSScriptRoot) 'MiniStock\ConnectionStrings.config')
$sql=New-Object System.Data.SqlClient.SqlConnection($cfg.connectionStrings.add.connectionString)
$sql.Open()
function Snapshot {
    $cmd=$sql.CreateCommand()
    $cmd.CommandText="SELECT CONCAT((SELECT COUNT(*) FROM dbo.Orders),':',(SELECT COUNT(*) FROM dbo.OrderLines),':',(SELECT COUNT(*) FROM dbo.StockMovements),':',(SELECT SUM(CONVERT(bigint,Stock)) FROM dbo.Products))"
    return $cmd.ExecuteScalar()
}
$before=Snapshot
# Valid-looking request without a token must never reach the action.
$response=Invoke-WebRequest "$BaseUrl/Orders/Create" -Method Post -Body @{CustomerName='TokenTest'; 'Lines[0].ProductId'='1'; 'Lines[0].Quantity'='1'} -SkipHttpErrorCheck
Assert ($response.StatusCode -ge 400) 'C tokenless POST rejected'
Assert ((Snapshot) -eq $before) 'C database unchanged'
Assert (!$response.Content.Contains('SqlException')) 'C no SQL exception details'
$page=Invoke-WebRequest "$BaseUrl/Products/Create" -SessionVariable session
$token=[System.Net.WebUtility]::HtmlDecode([regex]::Match($page.Content,'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value)
Assert ($token.Length -gt 0) 'product anti-forgery token'
foreach($price in @('12.50','0','-1','0,001')) {
    $response=Invoke-WebRequest "$BaseUrl/Products/Create" -Method Post -WebSession $session -Body @{__RequestVerificationToken=$token; Name=''; Sku=''; Price=$price; Stock='-1'}
    Assert ($response.Content -match 'field-validation-error' -and $response.Content -match 'data-valmsg-for="Price"') "invalid price $price shows field error"
}
$page=Invoke-WebRequest "$BaseUrl/Orders/Create" -SessionVariable orderSession
$token=[System.Net.WebUtility]::HtmlDecode([regex]::Match($page.Content,'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value)
$response=Invoke-RestMethod "$BaseUrl/Orders/Create" -Method Post -WebSession $orderSession -Body @{__RequestVerificationToken=$token;CustomerName='ValidationTest';'Lines[0].ProductId'='2147483647';'Lines[0].Quantity'='1'}
Assert (!$response.success) 'AJAX invalid product rejected with JSON'

# Two actual MVC POST requests race for one SKU. Only our unique SKU is cleaned up.
$sku='HTTPTEST-'+[Guid]::NewGuid().ToString('N')
try {
    $page=Invoke-WebRequest "$BaseUrl/Products/Create" -SessionVariable productSession
    $token=[System.Net.WebUtility]::HtmlDecode([regex]::Match($page.Content,'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value)
    $handler=[System.Net.Http.HttpClientHandler]::new()
    $handler.CookieContainer=$productSession.Cookies
    $client=[System.Net.Http.HttpClient]::new($handler)
    $data=[System.Collections.Generic.Dictionary[string,string]]::new()
    $data.Add('__RequestVerificationToken',$token)
    $data.Add('Name','Controlled HTTP test')
    $data.Add('Sku',$sku)
    $data.Add('Price','12,50')
    $data.Add('Stock','1')
    $first=$client.PostAsync("$BaseUrl/Products/Create",[System.Net.Http.FormUrlEncodedContent]::new($data))
    $second=$client.PostAsync("$BaseUrl/Products/Create",[System.Net.Http.FormUrlEncodedContent]::new($data))
    $a=$first.GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $b=$second.GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $cmd=$sql.CreateCommand()
    $cmd.CommandText='SELECT COUNT(*) FROM dbo.Products WHERE Sku=@sku AND Price=12.50'
    $cmd.Parameters.AddWithValue('@sku',$sku) | Out-Null
    Assert ($cmd.ExecuteScalar() -eq 1) 'concurrent SKU creates one product with Turkish decimal 12,50'
    Assert (($a -match 'field-validation-error') -xor ($b -match 'field-validation-error')) 'concurrent SKU loser shows field error'
} finally {
    $cmd=$sql.CreateCommand()
    $cmd.CommandText='DELETE FROM dbo.Products WHERE Sku=@sku'
    $cmd.Parameters.AddWithValue('@sku',$sku) | Out-Null
    $cmd.ExecuteNonQuery() | Out-Null
    if ($client) { $client.Dispose() }
    $sql.Dispose()
}
