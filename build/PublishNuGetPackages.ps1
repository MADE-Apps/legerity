param (
    [Parameter(Mandatory)] [string[]] $PackagePaths,
    [Parameter(Mandatory)] [string] $ApiKey
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

foreach ($packagePath in $PackagePaths) {
    dotnet nuget push $packagePath --source 'https://api.nuget.org/v3/index.json' --api-key $ApiKey --skip-duplicate
    if ($LASTEXITCODE -ne 0) {
        throw "NuGet push failed for '$packagePath' (exit $LASTEXITCODE)."
    }
}
