#!/bin/bash

# Multi-platform build script for FFmpeg Tools (Bash version)
# Builds and packages the application for multiple platforms

set -e

# Color codes
RED='\033[0;31m'
GREEN='\033[0;32m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Functions for colored output
info() {
    echo -e "${CYAN}[INFO]${NC} $@"
}

success() {
    echo -e "${GREEN}[SUCCESS]${NC} $@"
}

error() {
    echo -e "${RED}[ERROR]${NC} $@"
}

# Default arguments
RUNTIME="all"
CONFIGURATION="Release"
OUTPUT_DIR="./publish"
COMPRESS=false

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --runtime)
            RUNTIME="$2"
            shift 2
            ;;
        --config)
            CONFIGURATION="$2"
            shift 2
            ;;
        --output)
            OUTPUT_DIR="$2"
            shift 2
            ;;
        --compress)
            COMPRESS=true
            shift
            ;;
        -h|--help)
            echo "FFmpeg Tools Multi-Platform Build Script"
            echo ""
            echo "Usage: $0 [options]"
            echo ""
            echo "Options:"
            echo "  --runtime RUNTIME      Target runtime: win-x64, win-x86, win-arm64, linux-x64, linux-arm, linux-arm64, osx-x64, osx-arm64, or all (default: all)"
            echo "  --config CONFIG        Build configuration: Debug or Release (default: Release)"
            echo "  --output DIR           Output directory (default: ./publish)"
            echo "  --compress             Create TAR.GZ archives for each build"
            echo ""
            echo "Examples:"
            echo "  $0"
            echo "  $0 --runtime linux-x64"
            echo "  $0 --runtime all --compress"
            exit 0
            ;;
        *)
            error "Unknown option: $1"
            exit 1
            ;;
    esac
done

# Ensure output directory exists
mkdir -p "$OUTPUT_DIR"

echo ""
echo "========================================"
echo "FFmpeg Tools Multi-Platform Build Script"
echo "========================================"
echo "Configuration: $CONFIGURATION"
echo "Output Directory: $OUTPUT_DIR"
echo ""

# Determine which runtimes to build
if [ "$RUNTIME" = "all" ]; then
    RUNTIMES=("win-x64" "win-x86" "win-arm64" "linux-x64" "linux-arm" "linux-arm64" "osx-x64" "osx-arm64")
else
    RUNTIMES=("$RUNTIME")
fi

echo "Selected Runtimes:"
for rt in "${RUNTIMES[@]}"; do
    echo "  - $rt"
done
echo ""

SUCCESS_COUNT=0
FAILURE_COUNT=0

# Build for each runtime
for rt in "${RUNTIMES[@]}"; do
    info "Building for $rt..."
    
    OUTPUT_PATH="$OUTPUT_DIR/$rt"
    
    # Remove previous build directory
    if [ -d "$OUTPUT_PATH" ]; then
        rm -rf "$OUTPUT_PATH"
    fi
    
    # Run dotnet publish
    if dotnet publish FFmpegTools.csproj \
        -c "$CONFIGURATION" \
        -r "$rt" \
        -o "$OUTPUT_PATH" \
        --self-contained; then
        
        success "Built successfully for $rt"
        
        # Get build size
        SIZE=$(du -sh "$OUTPUT_PATH" | cut -f1)
        info "  Output size: $SIZE"
        
        # Create archive if requested
        if [ "$COMPRESS" = true ]; then
            ARCHIVE_PATH="$OUTPUT_DIR/FFmpegTools-$rt.tar.gz"
            info "  Compressing to $ARCHIVE_PATH..."
            
            tar -czf "$ARCHIVE_PATH" -C "$OUTPUT_DIR" "$rt"
            
            if [ $? -eq 0 ]; then
                ARCHIVE_SIZE=$(du -sh "$ARCHIVE_PATH" | cut -f1)
                success "  Compressed: $ARCHIVE_SIZE"
            fi
        fi
        
        ((SUCCESS_COUNT++))
    else
        error "Failed to build for $rt"
        ((FAILURE_COUNT++))
    fi
    
    echo ""
done

# Summary
echo "========================================"
echo "Build Summary:"
success "  Successful: $SUCCESS_COUNT"
if [ $FAILURE_COUNT -gt 0 ]; then
    error "  Failed: $FAILURE_COUNT"
fi
info "Output location: $OUTPUT_DIR"
info "Build complete!"
echo "========================================"
echo ""

if [ $FAILURE_COUNT -gt 0 ]; then
    exit 1
fi

exit 0
