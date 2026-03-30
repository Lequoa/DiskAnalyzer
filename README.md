# DiskAnalyzer — C# Console App

A fast, cross-platform CLI tool that scans a directory (or all drives) and identifies 
the files responsible for **80% of disk usage**, ranked by size.

---

## Features

| Feature | Details |
|---|---|
| 80% coverage finder | Lists only the fewest files that account for 80% of total scanned space |
| Drive overview | Shows total / used / free with a visual usage bar per drive |
| By-extension breakdown | Top 15 file types by total size |
| By-directory breakdown | Top 20 subdirectories by total size |
| Graceful error handling | Skips inaccessible paths (system/protected dirs) without crashing |
| Cross-platform | Runs on Windows, macOS, and Linux |

---

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download) or later

---

## Build & Run

```bash
# Clone / copy the project, then:
cd DiskAnalyzer

# Build
dotnet build -c Release

# Run — scan a specific directory
dotnet run --project DiskAnalyzer.csproj -- "C:\Users\YourName"
dotnet run --project DiskAnalyzer.csproj -- "/home/username"

# Run — interactive mode (choose drive or directory at startup)
dotnet run --project DiskAnalyzer.csproj
```

### Publish a self-contained executable

```bash
# Windows x64
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish/win

# macOS arm64 (Apple Silicon)
dotnet publish -c Release -r osx-arm64 --self-contained true -o ./publish/mac

# Linux x64
dotnet publish -c Release -r linux-x64 --self-contained true -o ./publish/linux
```

Then run the binary directly:
```bash
./publish/win/DiskAnalyzer.exe "C:\Users\YourName"
./publish/linux/DiskAnalyzer /home/username/Downloads
```

---

## Output Sections

### 1. Drive Info (when scanning all drives)
```
  Drive: C:\  (Fixed)
  Label      : Windows
  Format     : NTFS
  Total Size : 476.84 GB
  Used Space : 312.10 GB  (65.5%)
  Free Space : 164.74 GB
  Usage: [████████████████████████████░░░░░░░░░░░] 65.5%
```

### 2. Files Accounting for Top 80% of Usage
```
  Rank  Size          % Total   Cumulative  File
  ----- ------------- --------- ----------- --------------------------------------------------
  1     14.23 GB      8.45%     8.45%       …\pagefile.sys
  2     8.01 GB       4.76%     13.21%      …\hiberfil.sys
  ...
```
- **Red** = top 10 contributors
- **Yellow** = ranks 11–30
- **White** = remaining

### 3. Usage by File Extension (Top 15)
Groups all files by extension and shows which types consume the most space.

### 4. Usage by Top-Level Subdirectory (Top 20)
Shows which immediate subdirectories under the scanned root are the biggest consumers.

---

## Project Structure

```
DiskAnalyzer/
├── Program.cs              # Entry point, path selection
├── DiskAnalyzerEngine.cs   # Core scanning + reporting logic
├── FileEntry.cs            # Data model for scanned files
├── DiskAnalyzer.csproj     # Project configuration
└── README.md
```

---

## Notes

- **Administrator/root privileges** are recommended for scanning system drives to minimize skipped paths.
- On Windows, run the terminal as Administrator.
- On Linux/macOS, prefix with `sudo` if scanning `/` or `/System`.
- Large drives (500 GB+) may take 1–5 minutes to scan depending on file count and drive speed.
