param([Parameter(Mandatory)][string]$GlslangValidator, [Parameter(Mandatory)][string]$SpirvValidator)
$ErrorActionPreference = 'Stop'
foreach ($name in @('cube.vert', 'cube.frag', 'mesh.vert', 'mesh.frag', 'dda-rays.comp', 'dda-light-lists.comp', 'dda-light-compact.comp', 'mesh-gi.vert', 'mesh-gi.frag')) {
    $source = Join-Path $PSScriptRoot $name
    & $GlslangValidator -V --target-env vulkan1.1 $source -o "$source.spv"
    if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $name" }
    & $SpirvValidator --target-env vulkan1.1 "$source.spv"
    if ($LASTEXITCODE -ne 0) { throw "SPIR-V validation failed: $name" }
}
$source = Join-Path $PSScriptRoot 'dda-rays.comp'
$target = Join-Path $PSScriptRoot 'dda-probe-workgroup.comp.spv'
& $GlslangValidator -V --target-env vulkan1.1 -DAETHER_PROBE_WORKGROUP=1 $source -o $target
if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $target" }
& $SpirvValidator --target-env vulkan1.1 "$target"
if ($LASTEXITCODE -ne 0) { throw "SPIR-V validation failed: $target" }
foreach ($stage in @('vert', 'frag')) {
    $source = Join-Path $PSScriptRoot "mesh-gi.$stage"
    $target = Join-Path $PSScriptRoot "mesh-gi-textured.$stage.spv"
    & $GlslangValidator -V --target-env vulkan1.1 -DAETHER_TEXTURED=1 $source -o $target
    if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $target" }
    & $SpirvValidator --target-env vulkan1.1 $target
    if ($LASTEXITCODE -ne 0) { throw "SPIR-V validation failed: $target" }
}
foreach ($shader in @('mesh-gi', 'mesh-gi-textured')) {
    $source = Join-Path $PSScriptRoot 'mesh-gi.frag'
    $target = Join-Path $PSScriptRoot "$shader-history.frag.spv"
    $defines = @('-DAETHER_SHADOW_HISTORY=1')
    if ($shader -eq 'mesh-gi-textured') { $defines += '-DAETHER_TEXTURED=1' }
    & $GlslangValidator -V --target-env vulkan1.1 @defines $source -o $target
    if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $target" }
    & $SpirvValidator --target-env vulkan1.1 $target
    if ($LASTEXITCODE -ne 0) { throw "SPIR-V validation failed: $target" }
}
$variants = [ordered]@{
    'compact' = @('-DAETHER_COMPACT_LIGHT_LISTS=1')
    'mask-read' = @('-DAETHER_LIGHT_LIST_READ_ONLY=1')
    'compact-read' = @('-DAETHER_COMPACT_LIGHT_LISTS=1', '-DAETHER_LIGHT_LIST_READ_ONLY=1')
    'compact-word' = @('-DAETHER_COMPACT_LIGHT_LISTS=1', '-DAETHER_COMPACT_WORD_REUSE=1')
    'compact-word-read' = @('-DAETHER_COMPACT_LIGHT_LISTS=1', '-DAETHER_COMPACT_WORD_REUSE=1', '-DAETHER_LIGHT_LIST_READ_ONLY=1')
    'mask-no-dda' = @('-DAETHER_DIRECT_NO_DDA=1')
    'compact-no-dda' = @('-DAETHER_COMPACT_LIGHT_LISTS=1', '-DAETHER_DIRECT_NO_DDA=1')
}
foreach ($suffix in $variants.Keys) {
    foreach ($shader in @('mesh-gi', 'mesh-gi-textured')) {
        $target = Join-Path $PSScriptRoot "$shader-$suffix.frag.spv"
        $defines = $variants[$suffix]
        if ($shader -eq 'mesh-gi-textured') { $defines += '-DAETHER_TEXTURED=1' }
        & $GlslangValidator -V --target-env vulkan1.1 @defines $source -o $target
        if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $target" }
        & $SpirvValidator --target-env vulkan1.1 $target
        if ($LASTEXITCODE -ne 0) { throw "SPIR-V validation failed: $target" }
    }
}
