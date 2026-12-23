param([Parameter(Mandatory)][string]$GlslangValidator, [Parameter(Mandatory)][string]$SpirvValidator)
$ErrorActionPreference = 'Stop'
foreach ($shader in 'directional-depth','sky-bounds') {
    foreach ($layout in 'resident','unified') {
        $defines = @('-DAETHER_RESIDENT=1')
        if ($layout -eq 'unified') { $defines += '-DAETHER_UNIFIED=1' }
        $target = "$PSScriptRoot/$shader-$layout.comp.spv"
        & $GlslangValidator -V --target-env vulkan1.1 @defines "$PSScriptRoot/$shader.comp" -o $target
        if ($LASTEXITCODE) {throw "Compilation failed for $target"}
        & $SpirvValidator --target-env vulkan1.1 $target
        if ($LASTEXITCODE) {throw "Validation failed for $target"}
    }
}
foreach ($shader in 'mesh-gi','mesh-gi-textured') {
    foreach ($sky in '','-sky') {
        foreach ($sun in '','-sun') {
            foreach ($suffix in '-solar','-solar-early','-adaptive','-adaptive-solar','-adaptive-solar-early','-four','-smooth','-blend','-thin','-direct','-packet','-unified','-address','-resident','-cull','-cull-solar','-cull-solar-early') {
                if ($suffix -eq '-packet' -and !$sun) { continue }
                $defines = @('-DAETHER_RAY_BOUNDS=1')
                if ($suffix.Contains('-solar')) { $defines += '-DAETHER_SUN_COUNTERS=1' }
                $resident = $suffix -in '-resident','-unified','-address'
                if ($resident) { $defines += '-DAETHER_RESIDENT=1' }
                if ($suffix -eq '-unified') { $defines += '-DAETHER_UNIFIED=1' }
                if ($suffix -eq '-address') { $defines += '-DAETHER_CELL_ADDRESS=1' }
                if ($suffix.StartsWith('-cull') -or $resident) {
                    $defines += '-DAETHER_PACKET_CULL=1','-DAETHER_THIN_SUN=1','-DAETHER_FOUR_SUN=1','-DAETHER_SMOOTH_SUN=1','-DAETHER_ADAPTIVE_SUN=1'
                }
                if ($suffix -eq '-direct') { $defines += '-DAETHER_SUN_DIRECT=1' }
                if ($suffix -eq '-packet') { $defines += '-DAETHER_PACKET_PROBE=1' }
                if ($suffix -in '-thin','-packet') { $defines += '-DAETHER_THIN_SUN=1' }
                if ($suffix -in '-four','-blend','-thin','-packet') { $defines += '-DAETHER_FOUR_SUN=1' }
                if ($suffix -in '-smooth','-blend','-thin','-packet') { $defines += '-DAETHER_SMOOTH_SUN=1' }
                if ($suffix.StartsWith('-adaptive') -or $suffix -in '-four','-smooth','-blend','-thin','-packet') { $defines += '-DAETHER_ADAPTIVE_SUN=1' }
                if ($shader -eq 'mesh-gi-textured') { $defines += '-DAETHER_TEXTURED=1' }
                if ($sky) { $defines += '-DAETHER_SKY_BOUNDS=1' }
                if ($sun) { $defines += '-DAETHER_SUN_PACKET=1' }
                if ($suffix.EndsWith('-early')) { $defines += '-DAETHER_SKY_EARLY=1' }
                $target = "$PSScriptRoot/$shader-bounds$sky$sun$suffix.frag.spv"
                & $GlslangValidator -V --target-env vulkan1.1 @defines "$PSScriptRoot/mesh-gi.frag" -o $target
                if ($LASTEXITCODE) {throw "Compilation failed for $target"}
                & $SpirvValidator --target-env vulkan1.1 $target
                if ($LASTEXITCODE) {throw "Validation failed for $target"}
            }
        }
    }
}
