param([Parameter(Mandatory)][string]$GlslangValidator, [Parameter(Mandatory)][string]$SpirvValidator)
$ErrorActionPreference = 'Stop'
foreach ($shader in 'mesh-gi','mesh-gi-textured') {
  foreach ($sky in '','-sky') {
    foreach ($sun in '','-sun') {
        $defines = @('-DAETHER_RAY_BOUNDS=1','-DAETHER_MASK_LIGHT=1')
        if ($sky) { $defines += '-DAETHER_SKY_BOUNDS=1' }
        if ($shader -eq 'mesh-gi-textured') { $defines += '-DAETHER_TEXTURED=1' }
        if ($sun) { $defines += '-DAETHER_SUN_PACKET=1' }
        $target = "$PSScriptRoot/$shader-bounds$sky$sun-light.frag.spv"
        & $GlslangValidator -V --target-env vulkan1.1 @defines "$PSScriptRoot/mesh-gi.frag" -o $target
        if ($LASTEXITCODE) {throw "Compilation failed for $target"}
        & $SpirvValidator --target-env vulkan1.1 $target
        if ($LASTEXITCODE) {throw "Validation failed for $target"}
    }
  }
}
