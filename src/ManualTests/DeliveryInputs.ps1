# Both acceptance runners use the same test inventory, including in a snapshot without .git.
function Get-DeliveryInputs([string]$Workspace) {
    $solution = Join-Path $Workspace 'TrueMoon.slnx'
    [xml]$xml = Get-Content -LiteralPath $solution -Raw
    $listed = @($xml.SelectNodes('//Project[@Path]') | ForEach-Object {
        $_.GetAttribute('Path').Replace('\','/')
    } | Where-Object { $_ -like '*.Tests.csproj' } | Sort-Object)
    if (!$listed.Count -or ($listed | Sort-Object -Unique).Count -ne $listed.Count) { throw 'Empty or duplicate test inventory' }
    if ($env:TRUEMOON_RUN_WORK -and $Workspace -eq [IO.Path]::GetFullPath("$env:TRUEMOON_RUN_WORK/TrueMoon/src")) {
        $manifest = Join-Path $env:TRUEMOON_RUN_WORK '../results/sources.sha256'
        $paths = @(foreach ($line in Get-Content -LiteralPath $manifest) {
            if ($line -match '^([A-F0-9]{64})  src/(.+)$') {
                $path = $Matches[2]
                $file = [IO.Path]::GetFullPath($path,$Workspace)
                if (!$file.StartsWith($Workspace+[IO.Path]::DirectorySeparatorChar) -or
                    (Get-FileHash -LiteralPath $file).Hash -cne $Matches[1]) { throw "Invalid snapshot $path" }
                $path
            }
        })
    } else {
        $paths = @(& git -C $Workspace -c core.quotepath=false ls-files --cached --others --exclude-standard)
        if ($LASTEXITCODE) { throw 'Cannot enumerate source inputs.' }
    }
    $tests = @($paths | Where-Object { $_ -like '*.Tests.csproj' } | Sort-Object)
    if (!$tests.Count -or (Compare-Object $listed $tests -CaseSensitive)) { throw 'Test projects differ from TrueMoon.slnx' }
    foreach ($test in $tests) {
        if (!(Test-Path -LiteralPath (Join-Path $Workspace $test) -PathType Leaf)) { throw "Missing $test" }
    }
    [pscustomobject]@{
        Tests = $tests
        Sources = @($paths | Where-Object { $_ -match '\.(cs|csproj|props|targets|ps1|runsettings|md)$|^(global.json|NuGet.Config|TrueMoon.slnx)$' })
    }
}
function Assert-DeliveryRegression($Inputs, $Regression) {
    if (!$Regression.Completed -or $Regression.Failure) { throw 'Full Debug/Release regression is required.' }
    $expected = @(foreach ($project in $Inputs.Tests) {
        $name = [IO.Path]::GetFileNameWithoutExtension($project)
        "$name/Debug"; "$name/Release"
    })
    $actual = @(foreach ($test in $Regression.Tests) {
        if ($test.Passed -le 0 -or $test.Failed -or $test.Skipped -or
            (Get-FileHash -LiteralPath $test.Path).Hash -cne $test.Sha256) { throw "Invalid test report $($test.Module)" }
        "$($test.Module)/$($test.Configuration)"
    })
    if ($actual.Count -ne $expected.Count -or (Compare-Object $expected $actual -CaseSensitive)) { throw 'Incomplete project/configuration matrix' }
}
function Get-ConfigurationPackageIds {
    @('TrueMoon.Contracts','TrueMoon.Core','TrueMoon.Cobalt','TrueMoon','TrueMoon.Extensions.DependencyInjection',
    'TrueMoon.Enerit.Generator','TrueMoon.Enerit','TrueMoon.Mithril','TrueMoon.Argentis','TrueMoon.Alloy',
    'TrueMoon.Alloy.Rendering.Skia','TrueMoon.Alloy.Platform.Silk','TrueMoon.Alloy.Hosting','TrueMoon.Aether.Abstractions','TrueMoon.Aether.Runtime','TrueMoon.Aether.Tooling','TrueMoon.Aether.Editor.UI','TrueMoon.Aether.Editor.Tooling','TrueMoon.Nom')
}
