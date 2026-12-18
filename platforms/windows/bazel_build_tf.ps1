# Builds the Emgu TF native library (tfextern.dll) for Windows x64 with Bazel.
#
#   -Avx2         add /arch:AVX2 to the compiler flags
#   -Docker       build inside a docker container (uses c:\bazel_output_* and remote/docker sandbox flags)
#   -Fast         low optimization, reduced debug info build. Much faster to compile, but the binary
#                 is slower and bigger. Use for CI and development checks, not for binaries you ship.
#                 Note: Windows cannot load a dll whose image is larger than about 1.85 GiB; the script checks this.
#   -FastOptLevel optimization level used by -Fast: Od (default, no optimization) or O1.
#                 Measured on cwise_op_select.cc: /O2 107 min, /O1 65 min, /Od 4 min. With Od, the TensorFlow
#                 kernels (except the very slow cwise_op_*.cc) are still compiled with /O1, because a dll built
#                 entirely without optimization is too large to be loaded by Windows.
#   -DiskCache    directory for Bazel's --disk_cache
#   -OutputRoot   put the Bazel output_base and output_user_root under this folder instead of next to the script
#                 (the output of a full build is 25-40 GB; useful when the repository drive is small)
#   -MsvcVersion  MSVC toolset to use (sets BAZEL_VC_FULL_VERSION), for example 14.44.35207. Bazel 7.7 cannot parse the
#                 version of clang 22 and newer, and the STL of toolset 14.52 requires clang 22, so use an older toolset
#   -NoXla        build without XLA/MLIR/LLVM (--define=with_xla_support=false). Only about a fifth of the
#                 actions and a much smaller dll, but the XLA/JIT features of TensorFlow are missing.
#   -Jobs         maximum number of parallel Bazel jobs. -Fast limits it by default to the memory of the machine
#                 (about 5 GB per job), because clang-cl can run out of memory on small machines
#   -Retries      run Bazel again (up to this many times) when it fails; Bazel resumes from its cache
#   -DryRun       print the Bazel command and environment without running it
#
# Requirements: Bazel (bazelisk) on PATH or at C:\msys64\usr\bin\bazel.exe, Python 3.12,
#               Visual Studio 2022 with the C++ workload and the 'C++ Clang Compiler for Windows' component
#               (VS2026 and the standalone LLVM are not used).
[CmdletBinding()]
param(
    [switch]$Avx2,
    [switch]$Docker,
    [switch]$Fast,
    [switch]$NoXla,
    [ValidateSet('O1', 'Od')]
    [string]$FastOptLevel = 'Od',
    [string]$DiskCache,
    [string]$OutputRoot,
    [string]$MsvcVersion,
    [int]$Jobs,
    [int]$Retries = 0,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\common.ps1"

$root = Get-EmguTfRoot
$nativeRuntimeDir = Join-Path $root 'lib\runtimes\win-x64\native'

# ---- Visual Studio / LLVM / Python -----------------------------------------------------------------------------
# Only Visual Studio 2022 and the clang bundled with it are used. VS2026 is not used: its bundled clang reports a
# git hash instead of a version number (which breaks Bazel's builtin include directory detection), and the STL of
# its MSVC toolset 14.52 requires clang 22, whose version Bazel 7.7 cannot parse.
#$vsDir = Find-VisualStudio -Root $root
$vswhere = Join-Path $root 'miscellaneous\vswhere.exe'
$vsDir = $null
if (Test-Path $vswhere) {
    $vsDir = & $vswhere -latest -products '*' -version '[17.0,18.0)' `
        -requires 'Microsoft.VisualStudio.Component.VC.Tools.x86.x64' `
        -property installationPath | Select-Object -First 1
}
if (-not $vsDir) {
    Write-Error 'Visual Studio 2022 with the C++ workload (Desktop development with C++) was not found.'
    exit 1
}
$vsDir = $vsDir.Trim()
$env:BAZEL_VS = $vsDir
$env:BAZEL_VC = Join-Path $vsDir 'VC'
Write-Host "Using BAZEL_VC=$($env:BAZEL_VC)"
# Select a specific MSVC toolset of the Visual Studio installation, for example 14.44.35207
if ($MsvcVersion) { $env:BAZEL_VC_FULL_VERSION = $MsvcVersion }
if ($env:BAZEL_VC_FULL_VERSION) { Write-Host "Using BAZEL_VC_FULL_VERSION=$($env:BAZEL_VC_FULL_VERSION)" }

# The standalone LLVM is not used; only the clang bundled with VS2022.
# The literal quotes are kept on purpose: they keep the generated toolchain identical to the one built by
# bazel_build_tf.bat, so an existing Bazel cache stays valid.
#$standaloneLlvm = 'C:\Program Files\LLVM'
#if (Test-Path (Join-Path $standaloneLlvm 'bin')) { $env:BAZEL_LLVM = '"' + $standaloneLlvm + '"' }
$env:BAZEL_LLVM = Join-Path $env:BAZEL_VC 'Tools\Llvm\x64'
if (-not (Test-Path (Join-Path $env:BAZEL_LLVM 'bin\clang-cl.exe'))) {
    Write-Error ("clang-cl.exe was not found in $($env:BAZEL_LLVM)\bin. Install the component " +
        "'C++ Clang Compiler for Windows' (Microsoft.VisualStudio.Component.VC.Llvm.Clang) for Visual Studio 2022 " +
        "($vsDir) with the Visual Studio Installer.")
    exit 1
}
Write-Host "Using BAZEL_LLVM=$($env:BAZEL_LLVM)"

# Bazel links with lld-link directly, not through the clang driver, so the compiler runtime is not linked
# automatically. tfrt's crc32c_accelerate.cc uses __builtin_cpu_supports, which needs __cpu_model from
# clang_rt.builtins-x86_64.lib (otherwise: "lld-link: error: undefined symbol: __cpu_model").
$builtinsLibDir = $null
if ($env:BAZEL_LLVM) {
    $llvmDir = $env:BAZEL_LLVM.Trim('"')
    $builtinsLib = Get-ChildItem (Join-Path $llvmDir 'lib\clang\*\lib\windows\clang_rt.builtins-x86_64.lib') -ErrorAction SilentlyContinue |
        Sort-Object { [int]($_.Directory.Parent.Parent.Name -replace '\D.*$', '') } | Select-Object -Last 1
    if ($builtinsLib) {
        # Bazel puts the linkopts unquoted into the lld-link params file, so a path with spaces (C:\Program Files)
        # would be split into several arguments. Use the 8.3 short path, which has no spaces.
        $builtinsLibDir = (New-Object -ComObject Scripting.FileSystemObject).GetFolder($builtinsLib.DirectoryName).ShortPath
        Write-Host "Using clang_rt.builtins from $builtinsLibDir"
    } else {
        Write-Warning "clang_rt.builtins-x86_64.lib was not found under $llvmDir; the final link may fail with an undefined symbol __cpu_model"
    }
}

$pythonBase = Find-PythonBase
if (-not $pythonBase) { throw 'python.exe was not found. Install Python 3.12 and make sure it is on PATH.' }
$env:PYTHON_BIN_PATH = Join-Path $pythonBase 'python.exe'
$env:PYTHON_LIB_PATH = Join-Path $pythonBase 'lib\site-packages'
Write-Host "PYTHON_BASE_PATH=$pythonBase"
Write-Host "PYTHON_BIN_PATH=$($env:PYTHON_BIN_PATH)"

# ---- Bazel output folders ------------------------------------------------------------------------------------------
$dockerFlags = @()
if ($Docker) {
    $dockerFlags = @('--define=EXECUTOR=remote', '--experimental_docker_verbose',
        '--experimental_enable_docker_sandbox', '--jobs=2')
    $outputUserRoot = 'c:\bazel_output_user_root'
    $outputBase = 'c:\bazel_output_base'
} else {
    $outputParent = $PSScriptRoot
    if ($OutputRoot) { $outputParent = $OutputRoot }
    $outputUserRoot = Join-Path $outputParent 'output_user_root'
    $outputBase = Join-Path $outputParent 'output_base'
}

# ---- Bazel command line ------------------------------------------------------------------------------------------
$bazel = 'bazel.exe'
if (Test-Path 'C:\msys64\usr\bin\bazel.exe') { $bazel = 'C:\msys64\usr\bin\bazel.exe' }

# TF 2.22.0 added patch_cmds to third_party/icu/workspace.bzl, which Bazel executes as
# ["bash", "-c", cmd] inside the repository rule, using the PATH set below. Windows ships a
# bash.exe shim under System32 that launches the Windows Subsystem for Linux installer instead
# of running the command; since System32 is on PATH ahead of Git's or MSYS2's real bash on
# GitHub-hosted runners, "bash" can resolve to that shim and fail every patch_cmds entry with a
# non-zero exit code and empty stderr. Prepend a directory with a real bash.exe, if one is
# installed, so it is found first.
$realBashDir = 'C:\Program Files\Git\bin', 'C:\Program Files\Git\usr\bin', 'C:\msys64\usr\bin' |
    Where-Object { Test-Path (Join-Path $_ 'bash.exe') } | Select-Object -First 1

$repoPath = "$pythonBase;$($env:PATH)"
if ($realBashDir) { $repoPath = "$realBashDir;$repoPath" }

$bazelArgs = @(
    "--output_base=$outputBase",
    "--output_user_root=$outputUserRoot",
    'build',
    "--repo_env=PATH=$repoPath",
    '//tensorflow/tfextern:libtfextern.so',
    '--verbose_failures'
) + $dockerFlags + @('--config=win_clang')

if ($Avx2) { $bazelArgs += '--copt=/arch:AVX2' }

if ($builtinsLibDir) {
    $bazelArgs += @("--linkopt=/libpath:$builtinsLibDir", '--linkopt=clang_rt.builtins-x86_64.lib')
}

if ($Fast) {
    Write-Warning '-Fast: building with reduced optimization. Do not ship the resulting tfextern.dll.'
    $bazelArgs += @(
        "--copt=/$FastOptLevel",                  # overrides the /O2 of the opt compilation mode
        '--copt=/clang:-w',                       # win_clang enables -Weverything; skip the diagnostics work
        '--linkopt=/DEBUG:NONE',
        '--local_ram_resources=HOST_RAM*.75',     # parallel clang-cl jobs of heavy kernels can run out of memory
        '--show_progress_rate_limit=30'
    )
    if ($FastOptLevel -eq 'Od') {
        # +regex,-regex@option: kernels in tensorflow/core/kernels except cwise_op*; later options override /Od
        $bazelArgs += '--per_file_copt=tensorflow/core/kernels/.*,-tensorflow/core/kernels/cwise_op.*@/O1'
    }
}

if ($NoXla) { $bazelArgs += '--define=with_xla_support=false' }

# Separate output trees, so that the cache of the normal build is not overwritten by these variants
$suffix = @()
if ($Fast) { $suffix += 'fast' }
if ($NoXla) { $suffix += 'noxla' }
if ($suffix.Count -gt 0) { $bazelArgs += "--platform_suffix=$($suffix -join '-')" }

if ($Fast -and -not $Jobs) {
    # Unoptimized compiles of the big kernels use 3-5 GB each
    $ramGb = (Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB
    $limit = [int][math]::Floor($ramGb / 5)
    if ($limit -lt 1) { $limit = 1 }
    if ($limit -lt [Environment]::ProcessorCount) { $Jobs = $limit }
}
if ($Jobs) { $bazelArgs += "--jobs=$Jobs" }

if ($DiskCache) { $bazelArgs += "--disk_cache=$DiskCache" }

if ($DryRun) {
    Write-Host ''
    Write-Host "Working directory: $(Join-Path $root 'tensorflow')"
    Write-Host "$bazel"
    $bazelArgs | ForEach-Object { Write-Host "  $_" }
    Write-Host ''
    foreach ($name in 'BAZEL_VS', 'BAZEL_VC', 'BAZEL_LLVM', 'PYTHON_BIN_PATH', 'PYTHON_LIB_PATH', 'HERMETIC_PYTHON_VERSION') {
        Write-Host ("  {0}={1}" -f $name, (Get-Item "env:$name" -ErrorAction SilentlyContinue).Value)
    }
    return
}

New-Item -ItemType Directory -Force -Path $outputUserRoot, $outputBase | Out-Null

# ---- Build -------------------------------------------------------------------------------------------------------
Push-Location (Join-Path $root 'tensorflow')
try {
    $attempt = 0
    while ($true) {
        & $bazel @bazelArgs
        if ($LASTEXITCODE -eq 0) { break }
        $attempt++
        if ($attempt -gt $Retries) { throw "Bazel failed with exit code $LASTEXITCODE" }
        Write-Warning "Bazel failed with exit code $LASTEXITCODE, running it again (retry $attempt of $Retries)"
    }
} finally {
    Pop-Location
}

# ---- Deploy ---------------------------------------------------------------------------------------------------------
$built = Join-Path $root 'tensorflow\bazel-bin\tensorflow\tfextern\libtfextern.so'
if (-not (Test-Path $built)) { throw "Bazel reported success but $built does not exist" }

# Windows cannot load a dll whose image is too large: LoadLibrary fails with 0x8007000B / error 193 (bad image format).
# Measured with padded test dlls: an image of 1.84 GiB loads, 1.88 GiB does not.
$maxImageSize = 1.85GB
$stream = [IO.File]::OpenRead($built)
try {
    $reader = New-Object IO.BinaryReader($stream)
    $stream.Position = 0x3C
    $peOffset = $reader.ReadInt32()
    $stream.Position = $peOffset + 24 + 56      # PE signature + COFF header + offset of SizeOfImage in the optional header
    $imageSize = [uint64]$reader.ReadUInt32()
} finally {
    $stream.Close()
}
Write-Host ("tfextern image size: {0:N2} GiB" -f ($imageSize / 1GB))
if ($imageSize -ge $maxImageSize) {
    throw ("The built dll is {0:N2} GiB, which is above the limit (about 1.85 GiB) of a loadable Windows dll. " -f ($imageSize / 1GB)) +
        "Use more optimization (for example -FastOptLevel O1) or build without -Fast."
}

New-Item -ItemType Directory -Force -Path $nativeRuntimeDir | Out-Null
# Copy to a temporary file first, so a failed copy (for example a full disk) does not destroy the previous dll.
$target = Join-Path $nativeRuntimeDir 'tfextern.dll'
$temp = "$target.tmp"
try {
    Copy-Item $built $temp -Force
    Move-Item $temp $target -Force
} finally {
    if (Test-Path $temp) { Remove-Item $temp -Force }
}
Write-Host "Copied tfextern.dll to $nativeRuntimeDir"

Copy-MsvcRedist -VcDir $env:BAZEL_VC -Destination $nativeRuntimeDir
