param([Parameter(Mandatory)][string]$GlslangValidator, [Parameter(Mandatory)][string]$SpirvValidator)
$ErrorActionPreference = 'Stop'
foreach ($bits in -1..7) {
    $defines = @('-DAETHER_TEXTURED=1')
    if ($bits -lt 0) {
        $suffix = 'visibility'
        $defines += '-DAETHER_VISIBILITY_WRITE=1'
    } else {
        $suffix = 'resolve'
        $defines += '-DAETHER_VISIBILITY_RESOLVE=1'
        if ($bits -band 1) { $suffix += '-bounds'; $defines += '-DAETHER_RAY_BOUNDS=1' }
        if ($bits -band 2) { $suffix += '-sky'; $defines += '-DAETHER_SKY_BOUNDS=1' }
        if ($bits -band 4) { $suffix += '-sun'; $defines += '-DAETHER_SUN_PACKET=1' }
    }
    $target = "$PSScriptRoot/mesh-gi-textured-$suffix.frag.spv"
    & $GlslangValidator -V --target-env vulkan1.1 @defines "$PSScriptRoot/mesh-gi.frag" -o $target
    if ($LASTEXITCODE) { throw "Compilation failed for $suffix" }
    & $SpirvValidator --target-env vulkan1.1 $target
    if ($LASTEXITCODE) { throw "Validation failed for $suffix" }
}
