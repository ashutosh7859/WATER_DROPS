# 🌊 Surface Flow Paths (Waterdrop Analysis)

[![AutoCAD Civil 3D 2026](https://img.shields.io/badge/Civil_3D-2026-blue.svg)](https://www.autodesk.com/products/civil-3d/overview)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/download/dotnet/8.0)

A powerful AutoCAD Civil 3D plugin designed to automate and analyze surface water runoff. This tool calculates waterdrop flow paths across TIN surfaces to identify drainage patterns, accumulation points, and potential sinks.

---

## ✨ Features

- **Automated Analysis**: Calculate flow paths from triangle centroids or surface vertices.
- **Sink Detection**: Identify where water pools (sinks) and mark them automatically in Model Space.
- **Flow Filtering**:
    - **Top N Paths**: Keep only the most significant longest flow paths.
    - **Major Paths**: Filter paths based on a length ratio relative to the longest path.
- **Forge Ready**: Includes non-interactive commands optimized for Forge Design Automation.

---

## 🚀 Commands

| Command | Description |
| :--- | :--- |
| `CDS_CalculateWaterdrops` | Interactive analysis from triangle centroids. Marks sinks. |
| `CDS_CalculatedWaterdropsForAllSurfaces` | Batch analysis for all surfaces (No UI). |
| `CDS_GetAllFlowPaths` | Generates paths from every vertex on the surface. |
| `CDS_GetTop10FlowPaths` | Generates vertex paths and keeps the top 30 longest. |
| `CDS_GetMajorFlowPaths` | Keeps paths >= 10% of the maximum flow length. |

---

## 🛠️ Installation & Setup

### Prerequisites
- **Autodesk Civil 3D 2026**
- **.NET 8.0 SDK** (for building from source)

### Building the Project
1. Open `SURFACE FLOW PATHS.sln` in Visual Studio 2022.
2. Ensure the AutoCAD/Civil 3D references are correctly pointed in the `.csproj`.
3. Build the solution (Release/x64).

### Loading into Civil 3D
1. Launch Civil 3D.
2. Type `NETLOAD` in the command line.
3. Select `SURFACE FLOW PATHS.dll` from the `bin` or `backups` folder.

---

## 📂 Project Structure

```bash
.
├── backups/             # Archive of compiled DLLs
├── Resources/           # Sample data and ZIP archives
├── CalculateWaterdrops.cs # Core logic and commands
├── SURFACE FLOW PATHS.csproj # Project configuration
└── README.md            # You are here!
```

---

## 📄 License
Copyright © 2025 by Autodesk, Inc. 
Provided "AS IS" for demonstration purposes.

---
*Created with ❤️ for Civil 3D Developers*
