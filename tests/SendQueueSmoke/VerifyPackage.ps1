# AI generated code. Read-only exact-package and decoded-debug-metadata verification.
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$AssemblyPath,
    [Parameter(Mandatory)][string]$ExpectedVersion,
    [Parameter(Mandatory)][string]$ExpectedCommit,
    [Parameter(Mandatory)][string[]]$PrivateRoots
)
$ErrorActionPreference = 'Stop'
function Assert-NoPrivateRoot([string]$Text, [string]$Context) {
    $normalized = $Text.Replace('\','/')
    foreach($root in $PrivateRoots) {
        if($normalized.IndexOf($root.Replace('\','/'), [StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "Private build root remains in $Context"
        }
    }
}
$expected = "$ExpectedVersion+$ExpectedCommit"
$actual = [Diagnostics.FileVersionInfo]::GetVersionInfo($AssemblyPath).ProductVersion
if($actual -ne $expected) { throw "Informational version does not match expected clean commit: $actual" }
$archive = [IO.Compression.ZipFile]::OpenRead($Zip)
$count = 0; $matched = $false; $documents = 0; $embeddedFiles = 0; $codeViewRecords = 0
$ownedAssemblies = @([IO.Path]::GetFileName($AssemblyPath), 'NightmareUI.dll')
try {
    foreach($entry in $archive.Entries) {
        if($entry.Name.EndsWith('.pdb', [StringComparison]::OrdinalIgnoreCase)) { throw 'Standalone debug symbols remain in package' }
        if(!$entry.Name.EndsWith('.dll', [StringComparison]::OrdinalIgnoreCase)) { continue }
        $stream = $entry.Open(); $buffer = [IO.MemoryStream]::new()
        try { $stream.CopyTo($buffer); $bytes = $buffer.ToArray() } finally { $stream.Dispose(); $buffer.Dispose() }
        Assert-NoPrivateRoot ([Text.Encoding]::Latin1.GetString($bytes)) "$($entry.FullName) raw bytes"
        Assert-NoPrivateRoot ([Text.Encoding]::Unicode.GetString($bytes)) "$($entry.FullName) UTF-16 bytes"
        if($bytes.Length -gt 1) { Assert-NoPrivateRoot ([Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)) "$($entry.FullName) shifted UTF-16 bytes" }
        $image = [IO.MemoryStream]::new($bytes, $false)
        $pe = [Reflection.PortableExecutable.PEReader]::new($image)
        $ownSymbols = 0
        try {
            foreach($debug in $pe.ReadDebugDirectory()) {
                if($debug.Type -eq [Reflection.PortableExecutable.DebugDirectoryEntryType]::CodeView) {
                    $codeViewRecords++; $ownSymbols++
                    $cv = $pe.ReadCodeViewDebugDirectoryData($debug)
                    Assert-NoPrivateRoot $cv.Path "$($entry.FullName) CodeView path"
                }
                if($debug.Type -eq [Reflection.PortableExecutable.DebugDirectoryEntryType]::EmbeddedPortablePdb) {
                    $embeddedFiles++; $ownSymbols++
                    # The runtime decompresses MPDB and GetString decodes segmented DocumentName blobs.
                    $provider = $pe.ReadEmbeddedPortablePdbDebugDirectoryData($debug)
                    try {
                        $reader = $provider.GetMetadataReader()
                        foreach($handle in $reader.Documents) {
                            $document = $reader.GetDocument($handle)
                            $name = $reader.GetString($document.Name)
                            $documents++
                            Assert-NoPrivateRoot $name "$($entry.FullName) embedded PDB document"
                        }
                    } finally { $provider.Dispose() }
                }
            }
        } finally { $pe.Dispose(); $image.Dispose() }
        if($entry.Name -in $ownedAssemblies -and $ownSymbols -ne 0) { throw "Release debug symbols remain in $($entry.Name)" }
        $count++
        if($entry.Name -eq [IO.Path]::GetFileName($AssemblyPath)) {
            $packaged = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
            $built = (Get-FileHash $AssemblyPath -Algorithm SHA256).Hash
            if($packaged -ne $built) { throw 'Packaged assembly differs from exact-commit build' }
            $matched = $true
        }
    }
} finally { $archive.Dispose() }
if(!$matched) { throw 'Main assembly missing from package' }
"PASS: exact informational version $actual; packaged main DLL matches; $count DLLs scanned; $embeddedFiles embedded PDBs / $documents decoded documents / $codeViewRecords CodeView records; no private build roots; both owned Release assemblies have no debug symbols."
"ZIP_SHA256=$((Get-FileHash $Zip -Algorithm SHA256).Hash)"