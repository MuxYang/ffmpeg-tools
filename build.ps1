# Multi-platform build script for FFmpeg Tools
# Builds and packages the application for multiple platforms

param(
    [ValidateSet('win-x64', 'win-x86', 'win-arm64', 'linux-x64', 'linux-arm', 'linux-arm64', 'osx-x64', 'osx-arm64', 'all')]
    [string]$Runtime = 'all',
    
    [string]$Configuration = 'Release',
    [string]$OutputDir = './publish',
    [switch]$Compress,
    [switch]$CompressAll
)

# Color output
function Write-Info { Write-Host -ForegroundColor Cyan "[INFO] $args" }
function Write-Success { Write-Host -ForegroundColor Green "[SUCCESS] $args" }
function Write-Error { Write-Host -ForegroundColor Red "[ERROR] $args" }

# Ensure output directory exists
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

# Define runtimes and their display names
$runtimes = @{
    'win-x64' = 'Windows 64-bit'
    'win-x86' = 'Windows 32-bit'
    'win-arm64' = 'Windows ARM64'
    'linux-x64' = 'Linux 64-bit'
    'linux-arm' = 'Linux ARM (32-bit)'
    'linux-arm64' = 'Linux ARM64'
    'osx-x64' = 'macOS 64-bit'
    'osx-arm64' = 'macOS ARM64 (Apple Silicon)'
}

# Select runtimes to build
$buildRuntimes = if ($Runtime -eq 'all') {
    $runtimes.Keys | Sort-Object
} else {
    @($Runtime)
}

Write-Info "FFmpeg Tools Multi-Platform Build Script"
Write-Info "Configuration: $Configuration"
Write-Info "Output Directory: $OutputDir"
Write-Info "Compress individual builds: $Compress"
Write-Info "Compress all builds: $CompressAll"
Write-Info ""
Write-Info "Selected Runtimes:"
foreach ($rt in $buildRuntimes) {
    Write-Info "  - $($runtimes[$rt]) ($rt)"
}
Write-Info ""

# Build for each runtime
$successCount = 0
$failureCount = 0

foreach ($rt in $buildRuntimes) {
    $displayName = $runtimes[$rt]
    Write-Info "Building for $displayName..."
    
    $outputPath = Join-Path $OutputDir $rt
    
    # Clean previous build
    if (Test-Path $outputPath) {
        Remove-Item $outputPath -Recurse -Force
    }
    
    # Run dotnet publish
    $publishArgs = @(
        'publish',
        'FFmpegTools.csproj',
        '-c', $Configuration,
        '-r', $rt,
        '-o', $outputPath,
        '--self-contained'
    )
    
    try {
        & dotnet $publishArgs
        
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Built successfully for $displayName"
            
            # Get build size
            $dirSize = (Get-ChildItem -Path $outputPath -Recurse | Measure-Object -Property Length -Sum).Sum / 1MB
            Write-Info "  Output size: $([Math]::Round($dirSize, 2)) MB"
            
            # Create zip if requested
            if ($Compress) {
                $zipPath = Join-Path $OutputDir "FFmpegTools-$rt.zip"
                if (Test-Path $zipPath) {
                    Remove-Item $zipPath
                }
                
                Write-Info "  Compressing to $zipPath..."
                Compress-Archive -Path $outputPath -DestinationPath $zipPath -CompressionLevel Optimal
                
                $zipSize = (Get-Item $zipPath).Length / 1MB
                Write-Success "  Compressed: $([Math]::Round($zipSize, 2)) MB"
            }
            
            $successCount++
        } else {
            Write-Error "Failed to build for $displayName"
            $failureCount++
        }
    } catch {
        Write-Error ("Error building for {0}: {1}" -f $displayName, $_.Exception.Message)
        $failureCount++
    }
    
    Write-Info ""
}

# Summary
Write-Info "Build Summary:"
Write-Success "Successful: $successCount"
if ($failureCount -gt 0) {
    Write-Error "Failed: $failureCount"
}

# Compress all builds into a single archive if requested
if ($CompressAll) {
    Write-Info ""
    Write-Info "Compressing all builds into single archive..."
    
    $mainZipPath = Join-Path (Get-Location).Path "FFmpegTools-all.zip"
    if (Test-Path $mainZipPath) {
        Remove-Item $mainZipPath
    }
    
    if (Test-Path $OutputDir) {
        Compress-Archive -Path $OutputDir -DestinationPath $mainZipPath -CompressionLevel Optimal
        $zipSize = (Get-Item $mainZipPath).Length / 1MB
        Write-Success "Created archive: FFmpegTools-all.zip ($([Math]::Round($zipSize, 2)) MB)"
    } else {
        Write-Error "Output directory not found: $OutputDir"
    }
}

Write-Info "Output location: $OutputDir"
Write-Info "Build complete!"

exit $failureCount
