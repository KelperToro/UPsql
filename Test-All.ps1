$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build .\UP02.sln -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $tests = @(Get-ChildItem -Path '.\*\tests\*\*.Tests.csproj' -File | Sort-Object FullName)
    if ($tests.Count -ne 5) { throw 'Expected one test project for each of the five topics.' }
    foreach ($project in $tests) {
        Write-Host ("--- " + $project.BaseName + " ---")
        dotnet run --project $project.FullName --configuration Release --no-build
        if ($LASTEXITCODE -ne 0) { throw ("Test failed: " + $project.Name) }
    }
    Write-Host 'All five test projects passed.'
}
finally {
    Pop-Location
}
