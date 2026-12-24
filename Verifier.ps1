param(
    [string]$ConnectionString = $(if ($env:TADKIRA_TEST_CONNECTION) { $env:TADKIRA_TEST_CONNECTION } else { "Server=127.0.0.1;Port=3306;User=root;Password=;" }),
    [string]$ServerVersion = "10.4.0-mariadb"
)
$ErrorActionPreference = "Stop"
$ancienneConnexion = $env:TADKIRA_TEST_CONNECTION
$ancienneVersion = $env:TADKIRA_TEST_SERVER_VERSION

Push-Location $PSScriptRoot
try {
    $env:TADKIRA_TEST_CONNECTION = $ConnectionString
    $env:TADKIRA_TEST_SERVER_VERSION = $ServerVersion
    Write-Host "Verification Tadkira : programme, tests unitaires et integration MySQL/MariaDB."
    Write-Host "Les tests creent une base temporaire tadkira_test_<GUID>, jamais billetterie_db."
    dotnet restore Billetterie.sln
    if ($LASTEXITCODE -ne 0) { throw "Restauration NuGet en echec." }
    dotnet build Billetterie.sln -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Compilation en echec." }
    dotnet test Billetterie.sln -c Release --no-build --logger "console;verbosity=normal" --logger "trx;LogFileName=Validation.trx" --results-directory RapportsTests
    if ($LASTEXITCODE -ne 0) { throw "Un ou plusieurs tests ont echoue." }
    Write-Host "Verification terminee. Rapport disponible dans RapportsTests." -ForegroundColor Green
}
finally {
    $env:TADKIRA_TEST_CONNECTION = $ancienneConnexion
    $env:TADKIRA_TEST_SERVER_VERSION = $ancienneVersion
    Pop-Location
}
