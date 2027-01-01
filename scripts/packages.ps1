$identity = Get-Content -Raw -LiteralPath Utils/Constants.cs
if ($identity -cnotmatch 'public const string ModAuthor = "([^"]+)";') { throw 'Missing author in Constants.cs.' }
$author = $Matches[1]
if ($identity -cnotmatch 'internal const string Code = "([^"]+)";') { throw 'Missing vehicle code in Constants.cs.' }
$vehicleCode = $Matches[1]
$pin = (Get-Content -Raw .config/dotnet-tools.json | ConvertFrom-Json).tools.s1interop.version
$cache = (dotnet nuget locals global-packages --list --force-english-output) -replace "^global-packages: ", ""
$toolDir = "$cache/s1interop/$pin/tools/net8.0/any"
Add-Type -Path "$toolDir/Mono.Cecil.dll"
$outputs = [ordered]@{
    Il2cpp = 'bin/DualRuntime/Il2Cpp/net6.0/Bruhthrrr_Il2cpp.dll'
    Mono = 'bin/DualRuntime/Mono/netstandard2.1/Bruhthrrr_Mono.dll'
}

function Test-PortableModule($module) {
    # The 0.4.9f5 IL2CPP wrapper for this out parameter crashed on the first lean.
    if ($module.GetMemberReferences().Where({
        $_.DeclaringType.FullName -eq 'UnityEngine.WheelCollider' -and $_.Name -eq 'GetGroundHit'
    }).Count) { throw 'Unsafe WheelCollider.GetGroundHit binding in the IL2CPP build.' }
    $calls = $module.GetType('<Module>').Methods.Body.Instructions.Operand.FullName
    $types = @($module.Types.FullName) + @($module.GetTypeReferences().FullName)
    if ($types -match 'S1InteropEventRepair' -or $calls -match 'EventRepair') {
        throw 'Machine-specific S1Interop event repairs detected. See S1Interop issue #5.'
    }
    # Inspect IL string literals only. The compiler also emits legitimate AuthoringSha256 metadata.
    $code = $module.GetTypes().Methods.Body.Instructions
    $events = $code | Where-Object {
        $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -match '^(add|remove)_' -and
        $_.Operand.DeclaringType.Namespace -match '^(Il2Cpp|UnityEngine)'
    }
    if ($events) { throw 'Native event usage requires reviewing the S1Interop issue #5 exclusion.' }
    $identities = $code | Where-Object {
        $_.OpCode.Name -eq 'ldstr' -and $_.Operand -match '^(?:[0-9a-f]{64}|[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})$'
    }
    if ($identities) { throw 'Unexpected embedded hash or module identity. Review generated IL.' }
    $validation = $module.GetType('S1Interop.Compiler.Generated.S1InteropRuntimeCheck').Methods.Body.Instructions.Operand.FullName
    if (!($calls -match 'S1InteropRuntimeCheck::Initialize') -or !($validation -match 'S1InteropRuntimeContract::Validate')) {
        throw 'Missing S1Interop module validation.'
    }
}

function Test-Assembly($runtime, $file) {
    $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $file).Path)
    try {
        $numeric = $version.Split('-')[0] + '.0'
        $attributes = @{}
        foreach ($a in $asm.CustomAttributes) { $attributes[$a.AttributeType.Name] = $a }
        $info = $attributes.MelonInfoAttribute.ConstructorArguments
        if ($asm.Name.Name -cne "Bruhthrrr_$runtime" -or $asm.Name.Version.ToString() -ne $numeric -or
            $attributes.AssemblyFileVersionAttribute.ConstructorArguments[0].Value -ne $numeric -or
            $attributes.AssemblyInformationalVersionAttribute.ConstructorArguments[0].Value -cne $version -or
            $info[0].Value.FullName -cne 'Bruhthrrr.Core' -or $info[1].Value -cne 'Bruhthrrr' -or
            $info[2].Value -cne $version -or $info[3].Value -cne $author -or
            $attributes.MelonGameAttribute.ConstructorArguments[1].Value -cne 'Schedule I') { throw "Wrong metadata in $file" }
        $constants = $asm.MainModule.GetType('Bruhthrrr.Utils.Constants')
        if (($constants.Fields | Where-Object Name -eq Code).Constant -cne $vehicleCode) {
            throw "Stale vehicle code in $file"
        }
        if ($asm.MainModule.Resources.Count) { throw "Unexpected embedded resources in $file" }
        $refs = $asm.MainModule.AssemblyReferences
        if ('Chassis' -in $refs.Name -or 'MarcosBodyshop' -in $refs.Name) {
            throw "Optional tuning mod referenced directly in $file"
        }
        foreach ($name in 'Assembly-CSharp','0Harmony','MelonLoader','UnityEngine.CoreModule','S1API') {
            if ($name -cnotin $refs.Name) { throw "Missing $name in $file" }
        }
        $native = $runtime -eq 'Il2cpp'
        if ($native) { Test-PortableModule $asm.MainModule }
        # MelonLoader 0.7.5 serializes CompatibleDomains as an Int32 after the attribute prolog.
        $domain = [BitConverter]::ToInt32($attributes.MelonPlatformDomainAttribute.GetBlob(), 2)
        if ($domain -ne (1 + [int]$native) -or
            $attributes.MelonGameAttribute.ConstructorArguments[0].Value -cne 'TVGS' -or
            ($refs | Where-Object Name -eq S1API).Version.ToString() -ne ($apiVersion + ".0") -or
            ('S1Interop.Runtime' -in $refs.Name) -ne $native -or ('netstandard' -in $refs.Name) -eq $native -or
            ('Il2CppScheduleOne.Vehicles.LandVehicle' -in $asm.MainModule.GetTypeReferences().FullName) -ne $native) {
            throw "Wrong runtime references in $file"
        }
    } finally { $asm.Dispose() }
}

function Test-Packages($root, [switch]$CompareBuild) {
    $expected = foreach ($runtime in $outputs.Keys) {
        "mods/Bruhthrrr_$runtime.dll"
        "Bruhthrrr-$version-$runtime.zip"
    }
    $base = (Resolve-Path -LiteralPath $root).Path
    foreach ($file in Get-ChildItem -LiteralPath $base -Recurse -File -Force) {
        $name = [IO.Path]::GetRelativePath($base, $file.FullName).Replace('\','/')
        if ($name -cnotin $expected) { throw "Unexpected package file $name" }
    }
    foreach ($runtime in $outputs.Keys) {
        $entry = "mods/Bruhthrrr_$runtime.dll"
        $file = Join-Path $root $entry
        Test-Assembly $runtime $file
        $hash = (Get-FileHash -LiteralPath $file).Hash
        if ($CompareBuild -and (Get-FileHash -LiteralPath $outputs[$runtime]).Hash -ne $hash) {
            throw "Stale $entry. Run just package after rebuilding the mod."
        }
        $zip = [IO.Compression.ZipFile]::OpenRead("$root/Bruhthrrr-$version-$runtime.zip")
        try {
            if ($zip.Entries.Count -ne 1 -or $zip.Entries[0].FullName -cne $entry) { throw "Expected only $entry" }
            $stream = $zip.Entries[0].Open()
            try {
                if ((Get-FileHash -InputStream $stream).Hash -ne $hash) { throw "Wrong ZIP contents for $entry" }
            } finally { $stream.Dispose() }
        } finally { $zip.Dispose() }
        if ($root -eq "packages") { Write-Host "Verified $root/$entry and $root/Bruhthrrr-$version-$runtime.zip" }
    }
}

function New-Packages {
    $stage = New-Item -ItemType Directory -Path "obj/pack-$([guid]::NewGuid())"
    try {
        $null = New-Item -ItemType Directory "$stage/mods"
        foreach ($runtime in $outputs.Keys) {
            Test-Assembly $runtime $outputs[$runtime]
            $entry = "mods/Bruhthrrr_$runtime.dll"
            Copy-Item -LiteralPath $outputs[$runtime] -Destination "$stage/$entry"
            $zip = [IO.Compression.ZipFile]::Open("$stage/Bruhthrrr-$version-$runtime.zip",'Create')
            try { $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$stage/$entry",$entry) }
            finally { $zip.Dispose() }
        }
        Test-Packages $stage -CompareBuild
        $null = New-Item -ItemType Directory packages/mods -Force
        Copy-Item "$stage/mods/*.dll" packages/mods -Force
        Copy-Item "$stage/*.zip" packages -Force
        # Retire only superseded generated archives after both replacements passed validation.
        foreach ($file in Get-ChildItem -LiteralPath packages -File -Filter 'Bruhthrrr-*.zip') {
            if ($file.Name -cmatch '^Bruhthrrr-([0-9]+\.[0-9]+\.[0-9]+(?:-(?:alpha|beta)\.[0-9]+)?)-(Il2cpp|Mono)\.zip$' -and
                $Matches[1] -cne $version) { Remove-Item -LiteralPath $file.FullName }
        }
        Test-Packages packages -CompareBuild
    } finally {
        if ($stage.Parent.FullName -eq (Resolve-Path obj).Path) { Remove-Item -LiteralPath $stage.FullName -Recurse -Force }
    }
}
