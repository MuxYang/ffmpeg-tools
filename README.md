# FFmpeg Tools

A comprehensive graphical user interface application for FFmpeg, providing intuitive tools for video and audio processing, format conversion, and batch operations.

## Overview

FFmpeg Tools is a cross-platform desktop application built with .NET 8 and Avalonia, designed to simplify multimedia processing tasks. It provides a user-friendly interface for complex FFmpeg operations without requiring command-line knowledge.

## Features

- **Video Conversion**: Convert videos between multiple formats with customizable encoding parameters
- **Audio Extraction and Conversion**: Extract audio from video files or convert audio between formats
- **Video Merging**: Combine multiple video files into a single output
- **Frame Extraction**: Extract individual frames from video files at specified intervals or timestamps
- **Media Information**: Display comprehensive information about multimedia files including codecs, bitrates, and streams
- **Batch Processing**: Process multiple files simultaneously with consistent settings
- **Intelligent Codec Selection**: Automatic codec selection based on output format compatibility
- **Advanced Parameters**: Fine-grained control over bitrate, frame rate, resolution, and encoding presets
- **Task Management**: Queue-based task system with progress tracking

## System Requirements

### Minimum Requirements

- .NET 8 Runtime or higher
- FFmpeg 4.0 or later
- FFprobe (included with FFmpeg)
- 512 MB RAM
- 100 MB available disk space

### Operating Systems

- Windows 7 or later (x86, x64, ARM64)
- Linux (x64, ARM 32-bit, ARM64)
- macOS 10.13 or later (Intel x64, Apple Silicon ARM64)

### FFmpeg Installation

Download FFmpeg from the official website: https://ffmpeg.org/download.html

**Windows**: Add FFmpeg to system PATH or configure the path in application settings
**Linux**: Install via package manager (apt, yum, pacman, etc.)
**macOS**: Install via Homebrew: `brew install ffmpeg`

## Installation

### Pre-built Releases

Download the latest release from the GitHub Releases page. Choose the binary package for your platform and operating system.

### Building from Source

#### Prerequisites

- .NET 8 SDK or later
- Git

#### Build Steps

1. Clone the repository:
```bash
git clone https://github.com/MuxYang/ffmpeg-tools.git
cd ffmpeg-tools
```

2. Build the application:
```bash
dotnet build FFmpegTools.csproj
```

3. Run the application:
```bash
dotnet run --project FFmpegTools.csproj
```

## Usage

### Video Conversion

1. Navigate to "Video Conversion" tab
2. Add video files using the file browser
3. Select output format
4. Configure encoding options:
   - Video codec (auto-select or manual)
   - Encoding preset (for quality/speed tradeoff)
   - Bitrate mode (CRF, CBR, or VBR)
   - Resolution and frame rate
5. Click "Add to Queue" to start processing

### Audio Processing

1. Navigate to "Audio Conversion" tab
2. Add audio files or video files with audio tracks
3. Select output audio format
4. Configure audio parameters:
   - Codec selection
   - Bitrate and sample rate
   - Channel configuration
5. Add to queue for processing

### Video Merging

1. Navigate to "Video Merge" tab
2. Add video files in the desired order
3. Files must have compatible formats
4. Click "Merge" to combine

### Frame Extraction

1. Navigate to "Frame Extraction" tab
2. Select a video file
3. Configure extraction parameters:
   - Time interval or frame rate
   - Output format (JPG, PNG, etc.)
4. Specify output directory
5. Start extraction

### Media Information

1. Navigate to "Media Information" tab
2. Select a multimedia file
3. View detailed information about:
   - Video streams (codec, resolution, bitrate, frame rate)
   - Audio streams (codec, sample rate, channels, bitrate)
   - Subtitles and other streams
   - Overall file information

### Task Management

1. Navigate to "Task List" tab
2. View all pending, running, or completed tasks
3. Monitor progress, elapsed time, and estimated time remaining
4. Cancel running tasks if needed

## Configuration

### FFmpeg Paths

Configure the paths to FFmpeg and FFprobe executables in the Settings:

1. Navigate to Settings
2. Enter the full path to FFmpeg executable
3. Enter the full path to FFprobe executable
4. Click "Check Availability" to verify configuration

The application will display status indicators showing whether both tools are available and functional.

## Build and Distribution

### Multi-Platform Builds

Use the provided build scripts to create self-contained packages for multiple platforms:

**Windows (PowerShell):**
```powershell
.\build.ps1 -Runtime all -Compress
```

**Windows (Batch):**
```cmd
build.cmd --runtime all --compress
```

**Linux/macOS (Bash):**
```bash
./build.sh --runtime all --compress
```

For detailed build instructions, see BUILD_GUIDE.md

### Output

Build artifacts are placed in the `publish/` directory, organized by runtime:

```
publish/
  win-x64/          Windows 64-bit
  win-x86/          Windows 32-bit
  win-arm64/        Windows ARM64
  linux-x64/        Linux 64-bit
  linux-arm/        Linux ARM 32-bit
  linux-arm64/      Linux ARM64
  osx-x64/          macOS Intel 64-bit
  osx-arm64/        macOS ARM64 (Apple Silicon)
```

## Project Structure

```
FFmpegTools/
  Models/           Data models and domain objects
  Services/         Business logic and FFmpeg integration
  Utils/            Utility functions and helpers
  Views/            XAML user interface pages
  ViewModels/       MVVM ViewModel classes
  App.axaml*        Application configuration and entry point
  FFmpegTools.csproj Project file
```

## Technology Stack

- **Framework**: .NET 8
- **UI Toolkit**: Avalonia 11.2.3
- **Fluent Design**: FluentAvalonia 2.2.0
- **MVVM**: CommunityToolkit.Mvvm 8.4.0
- **Core Engine**: FFmpeg and FFprobe

## Architecture

The application follows the MVVM (Model-View-ViewModel) architectural pattern:

- **Models**: Define data structures for conversion options, media information, and tasks
- **Services**: Provide interfaces to FFmpeg/FFprobe and manage conversion workflows
- **ViewModels**: Implement business logic and coordinate between UI and services
- **Views**: Present the user interface with data binding to ViewModels

Key services:
- `FFmpegService`: Executes FFmpeg operations
- `FFprobeService`: Retrieves media information
- `TaskManagerService`: Manages conversion task queue
- `CodecAutoSelector`: Intelligent codec selection based on format compatibility
- `FormatManager`: Dynamically loads supported formats from FFmpeg

## Troubleshooting

### FFmpeg Not Found

Ensure FFmpeg and FFprobe are installed and accessible:
- Verify the paths in Settings are correct
- Click "Check Availability" to test the configuration
- For Windows, ensure FFmpeg directory is in system PATH

### Conversion Errors

- Check that the input file format is supported
- Verify sufficient disk space for output files
- For video with multiple audio streams, ensure codec compatibility

### Performance Issues

- Use lower resolution or frame rate for faster processing
- Consider using copy mode if format conversion is not needed
- Process files sequentially rather than in large batches

For additional troubleshooting, check the application logs or consult FFmpeg documentation.

## Contributing

We welcome contributions from the community. To contribute:

1. Fork the repository
2. Create a feature branch
3. Implement your changes
4. Test thoroughly
5. Submit a pull request

## Known Limitations

- Requires FFmpeg installation (not bundled)
- Some advanced FFmpeg features not exposed in UI
- Subtitle processing has limited functionality
- Real-time preview not available

## License

This project is licensed under the terms specified in the LICENSE file. 

Copyright (c) 2026 MuxYang. All rights reserved.

## Acknowledgments

- FFmpeg project (https://ffmpeg.org/)
- Avalonia UI framework
- FluentAvalonia design system
- .NET Community Toolkit

## Support

For issues, feature requests, or questions:

- GitHub Issues: https://github.com/MuxYang/ffmpeg-tools/issues
- Documentation: See BUILD_GUIDE.md for build instructions

## Roadmap

Planned features for future releases:

- Real-time video preview
- Hardware acceleration support (NVIDIA, AMD, Intel)
- Advanced subtitle editing
- Video filters and effects UI
- Streaming output support
- Improved batch processing with templates

---

FFmpeg Tools v1.0.0 - A professional multimedia processing application
