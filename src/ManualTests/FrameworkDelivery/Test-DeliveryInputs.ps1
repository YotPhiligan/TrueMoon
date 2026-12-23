#Requires -Version 7.2
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot/../DeliveryInputs.ps1"
$workspace = [IO.Path]::GetFullPath("$PSScriptRoot/../..")
$inventory = Get-DeliveryInputs $workspace
$packages = @(Get-ConfigurationPackageIds)
foreach ($id in $packages) {
    if (!(Test-Path -LiteralPath "$workspace/$id/$id.csproj")) { throw "Missing $id" }
}
if ($packages.Count -ne ($packages | Sort-Object -Unique).Count) { throw 'Duplicate package' }
# Synthetic rows exercise the inventory validator only. No test result is published.
$hash = (Get-FileHash -LiteralPath $PSCommandPath).Hash
$rows = @(foreach ($path in $inventory.Tests) {
    foreach ($configuration in 'Debug','Release') {
        [pscustomobject]@{
            Module=[IO.Path]::GetFileNameWithoutExtension($path); Configuration=$configuration
            Passed=1; Failed=0; Skipped=0; Path=$PSCommandPath; Sha256=$hash
        }
    }
})
$fixture = @{Completed=$true;Failure=$null;Tests=$rows}
Assert-DeliveryRegression $inventory $fixture
foreach ($case in 'short','duplicate','changed','skipped','failed') {
    $fixture.Tests = @($rows | ForEach-Object { $_.PSObject.Copy() })
    switch ($case) {
        short     { $fixture.Tests = $fixture.Tests[1..($rows.Count-1)] }
        duplicate { $fixture.Tests[0] = $rows[1] }
        changed   { $fixture.Tests[0].Sha256 = '0'*64 }
        skipped   { $fixture.Tests[0].Skipped = 1 }
        failed    { $fixture.Tests[0].Failed = 1 }
    }
    $rejected=$false
    try { Assert-DeliveryRegression $inventory $fixture }
    catch { $rejected=$true }
    if (!$rejected) { throw "Invalid matrix accepted ($case)" }
}
[pscustomobject]@{TestProjects=$inventory.Tests.Count; Configurations=$rows.Count; Packages=$packages.Count; Rejections=5}
