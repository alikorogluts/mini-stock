param([switch]$RunSql, [switch]$LocalDb)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'MiniStock'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products '*' -property installationPath
& "$vs\MSBuild\Current\Bin\MSBuild.exe" "$project\MiniStock.csproj" /t:Build /p:Configuration=Debug /p:MvcBuildViews=true /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
if (!$RunSql -and !$LocalDb) { Write-Host 'Build passed. Use -RunSql for configured SQL or -LocalDb for a disposable local database.'; exit 0 }
$out = Join-Path $root ('TestResults\' + $(if($LocalDb){'LocalDb'}else{'ConfiguredSql'}))
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item "$project\bin\*.dll" $out
Copy-Item "$project\Web.config" "$out\IntegrationTests.exe.config"
Copy-Item "$project\Web.config" "$out\MigrationTests.exe.config"
if ($LocalDb) {
    $catalog = 'MiniStockAcceptance_' + [Guid]::NewGuid().ToString('N')
    [xml]$cfg = Get-Content "$project\ConnectionStrings.example.config"
    $cfg.connectionStrings.add.connectionString = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$catalog;Integrated Security=True;MultipleActiveResultSets=True"
    $cfg.Save("$out\ConnectionStrings.config")
} else { Copy-Item "$project\ConnectionStrings.config" "$out\ConnectionStrings.config" }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
try {
    foreach ($name in @('IntegrationTests','MigrationTests')) {
        & $csc /nologo /target:exe "/out:$out\$name.exe" "/r:$out\MiniStock.dll" "/r:$out\EntityFramework.dll" "/r:$out\System.Web.Mvc.dll" /r:System.Web.dll /r:System.ComponentModel.DataAnnotations.dll /r:System.Data.dll "$PSScriptRoot\$name.cs"
        if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
    }
    if ($LocalDb) {
        & "$out\MigrationTests.exe"
        if ($LASTEXITCODE -ne 0) { throw 'Migration tests failed.' }
    }
    & "$out\IntegrationTests.exe"
    if ($LASTEXITCODE -ne 0) { throw 'SQL tests failed.' }
} finally {
    if ($LocalDb -and $catalog -match '^MiniStockAcceptance_[a-f0-9]{32}$') {
        $connection = New-Object System.Data.SqlClient.SqlConnection('Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True')
        try {
            $connection.Open()
            $cmd = $connection.CreateCommand()
            $cmd.CommandText = "IF DB_ID('$catalog') IS NOT NULL BEGIN ALTER DATABASE [$catalog] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$catalog]; END"
            $cmd.ExecuteNonQuery() | Out-Null
            Write-Host 'Dedicated LocalDB test database removed.'
        } finally { $connection.Dispose() }
    }
}
