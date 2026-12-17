<#
.SYNOPSIS
    Downloads projectM and the libraries it needs on Windows, for clims-milk built from source. The released zip already has them.

.DESCRIPTION
    The libraries come from the MSYS2 ucrt64 repository (prebuilt): libprojectm (LGPL 2.1), glew and the GCC runtime they were
    built with (libstdc++, libgcc, libwinpthread). The versions are pinned here, and every package is checked against its SHA-256
    before it is unpacked. To update one, change its file name and checksum (and THIRD-PARTY.md).

    They go to the native folder of the cLiMS data folder (%LOCALAPPDATA%\cLiMS\milk\native, or $env:CLIMS_DATA\milk\native),
    where clims-milk looks. The presets are not downloaded here: clims-milk offers them when it finds none.

.PARAMETER Bundle
    For a release: the folder of a published clims-milk. The libraries go to its native folder, GLFW replaces the one next to the
    program (that one needs the Visual C++ runtime, which a clean Windows does not have) and the licences go to licenses.

.EXAMPLE
    ./setup.ps1
    ./setup.ps1 -Bundle publish
#>
[CmdletBinding()]
param(
    [string] $Bundle
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$repo = 'https://repo.msys2.org/mingw/ucrt64'
$packages = [ordered]@{
    'mingw-w64-ucrt-x86_64-libprojectm-4.1.8-1-any.pkg.tar.zst' = 'e9eed69dda298d31e7d1c95dc3ba5769594c897fdcfeb1094dc3eaee5f274d1a'
    'mingw-w64-ucrt-x86_64-glew-2.3.1-4-any.pkg.tar.zst' = '69cf8d2d95edc36f481d44e2a926520bd43d3aa098246e46b57abe5d11364065'
    'mingw-w64-ucrt-x86_64-libstdc++-16.2.0-7-any.pkg.tar.zst' = '4dd4b216b0e92ffa160127dd50620372609e98cb219ff1c5dcb9b3fbfe153253'
    'mingw-w64-ucrt-x86_64-libgcc-16.2.0-7-any.pkg.tar.zst' = 'bc0ae31c582e0847964b4c8c4b55bb2404a9b7ddce7ebf0b176b6693b76e0c62'
    'mingw-w64-ucrt-x86_64-libwinpthread-14.0.0.r777.g38da246f8-2-any.pkg.tar.zst' = '521ff237e112e56378d0a29457e88dabdccc1d8d1718d26cd813ab22e25ea875'
}

if ($Bundle) {
    if (-not (Test-Path (Join-Path $Bundle 'clims-milk.exe'))) { throw "No clims-milk.exe in $Bundle." }
    $packages['mingw-w64-ucrt-x86_64-glfw-3.5.1-1-any.pkg.tar.zst'] = 'c2963b68c534199bb4cf65e4dc6c7984ae6709b36a946290d93994964cd2ec30'
    $native = Join-Path $Bundle 'native'
}
else {
    $data = if ($env:CLIMS_DATA) { $env:CLIMS_DATA } else { Join-Path $env:LOCALAPPDATA 'cLiMS' }
    $native = Join-Path $data 'milk\native'
}

$tar = Join-Path $env:SystemRoot 'System32\tar.exe' # reads .zst; the tar of Git for Windows does not
$work = Join-Path ([IO.Path]::GetTempPath()) ("clims-milk-setup-" + [guid]::NewGuid().ToString('N'))
$root = Join-Path $work 'root'
New-Item -ItemType Directory -Force $root | Out-Null

try {
    foreach ($package in $packages.GetEnumerator()) {
        Write-Host $package.Key
        $file = Join-Path $work $package.Key
        Invoke-WebRequest "$repo/$($package.Key.Replace('+', '%2B'))" -OutFile $file
        $sum = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($sum -ne $package.Value) { throw "$($package.Key): checksum $sum, expected $($package.Value). Nothing installed." }
        & $tar -xf $file -C $root
        if ($LASTEXITCODE -ne 0) { throw "Could not unpack $($package.Key)." }
    }

    if (Test-Path $native) { Remove-Item $native -Recurse -Force }
    New-Item -ItemType Directory -Force $native | Out-Null
    Copy-Item (Join-Path $root 'ucrt64\bin\*.dll') $native
    if ($Bundle) {
        Move-Item (Join-Path $native 'glfw3.dll') $Bundle -Force
        $licenses = Join-Path $Bundle 'licenses'
        if (Test-Path $licenses) { Remove-Item $licenses -Recurse -Force }
        Copy-Item (Join-Path $root 'ucrt64\share\licenses') $licenses -Recurse
    }

    Write-Host "Done: $native"
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
