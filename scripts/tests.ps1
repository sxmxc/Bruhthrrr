$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/version.ps1"
function Assert-Rejected([scriptblock]$Action) {
    try { & $Action } catch { return }
    throw "Expected rejection of $Action"
}
foreach ($bad in '1.2.3-rc.1','01.0.0','1.0.0+build','1.0.0-beta.02','1.2.3-preview','1.2','1.2.3-ALPHA.1') {
    Assert-Rejected { Read-Version $bad }
}
foreach ($case in @(
    '0.1.0-alpha.1 alpha 0.1.0-alpha.2','0.1.0-alpha.2 beta 0.1.0-beta.1',
    '0.1.0-beta.1 beta 0.1.0-beta.2','0.1.0-beta.2 stable 0.1.0','0.1.0 minor 0.2.0-alpha.1 alpha',
    '1.2.3 major 2.0.0','1.2.3-beta.2 minor 1.3.0','1.2.3 patch 1.2.4',
    '1.2.3 alpha 1.2.4-alpha.1','1.2.4-alpha.1 alpha 1.2.4-alpha.2',
    '1.2.3 beta 1.2.4-beta.1','1.2.4-alpha.5 beta 1.2.4-beta.1',
    '1.2.4-beta.1 beta 1.2.4-beta.2','1.2.4-beta.2 stable 1.2.4',
    '1.2.3 minor 1.3.0-alpha.1 alpha','1.2.3 major 2.0.0-beta.1 beta'
)) {
    $from,$part,$expected,$channel = $case.Split(' ')
    if ((Step-Version $from $part $channel) -cne $expected) { throw "Failed $case" }
}
Assert-Rejected { Step-Version 1.2.3 stable }
Assert-Rejected { Step-Version '1.2.3-beta.2' alpha }
Assert-Rejected { Step-Version 1.2.3 patch rc }
Assert-Rejected { Step-Version 1.2.3 rc }
Write-Host 'Version tests passed.'
$source = foreach ($name in 'EngineEnvelope','EngineLoop','MotorcycleAudio') {
    $code = Get-Content -Raw "$PSScriptRoot/../Vehicles/$name.cs"
    "namespace Bruhthrrr {`n" + $code.Replace('namespace Bruhthrrr;', '') + "`n}"
}
$tests = Get-Content -Raw "$PSScriptRoot/audio-tests.csx"
$loopTests = Get-Content -Raw "$PSScriptRoot/loop-tests.csx"
$audio = $loopTests + "`n" + ($source -join "`n") + "`nnamespace Bruhthrrr {`n" + $tests + "`n}"
# Keep the audio stand-ins separate from the garage fixtures in this PowerShell session.
Add-Type -TypeDefinition "namespace AudioTest {`n$audio`n}"
[AudioTest.Bruhthrrr.LoopTests]::Run()
[AudioTest.Bruhthrrr.AudioTests]::Run()
Write-Host 'Rev envelope and streamed loop tests passed.'
# Compile the real handling and compatibility logic against isolated stand-ins.
$source = foreach ($name in 'Tuning','Bodyshop','Cornering','Xenon','Headlamp','BikerFinish','FinishSave') {
    $code = Get-Content -Raw "$PSScriptRoot/../Vehicles/$name.cs"
    "namespace Bruhthrrr {`n" + $code.Replace('namespace Bruhthrrr;', '') + "`n}"
}
$constants = Get-Content -Raw "$PSScriptRoot/../Utils/Constants.cs"
$source += $constants.Replace('namespace Bruhthrrr.Utils;', 'namespace Bruhthrrr.Utils {') + "`n}"
$tests = Get-Content -Raw "$PSScriptRoot/tuning-tests.csx"
$tests += Get-Content -Raw "$PSScriptRoot/finish-tests.csx"
Add-Type -TypeDefinition ($tests + "`n" + ($source -join "`n"))
[Bruhthrrr.TuningTests]::Run()
Write-Host 'Cornering, optional tuning, lighting and finish tests passed.'
if (!(Get-Command Test-Packages -ErrorAction Ignore)) { return }
$temp = New-Item -ItemType Directory -Path "obj/test-$([guid]::NewGuid())"
try {
    Copy-Item packages/mods $temp -Recurse
    Copy-Item "packages/Bruhthrrr-$version-*.zip" $temp
    Test-Packages $temp
    $extra = "$temp/Bruhthrrr-0.0.0-alpha.0-Mono.zip"
    Set-Content -LiteralPath $extra -Value stale
    Assert-Rejected { Test-Packages $temp }
    if ((Get-Content -LiteralPath $extra) -ne 'stale') { throw 'Verification changed an old archive.' }
    Remove-Item -LiteralPath $extra
    foreach ($runtime in 'Il2cpp','Mono') {
        $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$temp/mods/Bruhthrrr_$runtime.dll")
        try {
            if ($runtime -eq 'Il2cpp') {
                $repair = [Mono.Cecil.TypeDefinition]::new('S1Interop.Compiler.Generated','S1InteropEventRepairInitialization',0)
                $asm.MainModule.Types.Add($repair)
                Assert-Rejected { Test-PortableModule $asm.MainModule }
            }
        } finally { $asm.Dispose() }
    }
    # Simulate a newer build while keeping the staged DLL and ZIP identical.
    $outputs = @{ Mono = 'packages/mods/Bruhthrrr_Mono.dll'; Il2cpp = 'packages/mods/Bruhthrrr_Il2cpp.dll' }
    Test-Packages $temp -CompareBuild
    $outputs.Mono = $outputs.Il2cpp
    Assert-Rejected { Test-Packages $temp -CompareBuild }
    $mono = "$temp/mods/Bruhthrrr_Mono.dll"
    Copy-Item "$temp/mods/Bruhthrrr_Il2cpp.dll" $mono -Force
    Assert-Rejected { Test-Packages $temp }
    Set-Content $mono stale
    Assert-Rejected { Test-Packages $temp }
    Copy-Item packages/mods/Bruhthrrr_Mono.dll $mono -Force
    $file = "$temp/Bruhthrrr-$version-Mono.zip"
    Copy-Item "$temp/Bruhthrrr-$version-Il2cpp.zip" $file -Force
    Assert-Rejected { Test-Packages $temp }
    Copy-Item "packages/Bruhthrrr-$version-Mono.zip" $file -Force
    $zip = [IO.Compression.ZipFile]::Open($file,'Update')
    try { $null = $zip.CreateEntry('extra') } finally { $zip.Dispose() }
    Assert-Rejected { Test-Packages $temp }
    Set-Content -LiteralPath $file -Value broken
    Assert-Rejected { Test-Packages $temp }
    Remove-Item -LiteralPath $file
    Assert-Rejected { Test-Packages $temp }
    & "$PSScriptRoot/release-tests.ps1" $temp.FullName
} finally {
    if ($temp.Parent.FullName -eq (Resolve-Path obj).Path) { Remove-Item -LiteralPath $temp.FullName -Recurse -Force }
}
Write-Host 'Package rejection tests passed.'
