#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

VERSION="${1:-1.0.0}"
VERSION="${VERSION#v}"
if ! [[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "Invalid version: $VERSION (expected X.Y.Z)" >&2
  exit 1
fi

CSC="${CSC:-/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe}"
mkdir -p .build

cat > .build/VersionInfo.cs <<EOF
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("崩铁时停")]
[assembly: AssemblyDescription("将《崩坏：星穹铁道》手柄终结技预输入时停映射到键鼠")]
[assembly: AssemblyCompany("Dq8515")]
[assembly: AssemblyProduct("StarRailTimeStop")]
[assembly: AssemblyCopyright("Copyright (C) 2026 Dq8515")]
[assembly: AssemblyVersion("${VERSION}.0")]
[assembly: AssemblyFileVersion("${VERSION}.0")]
[assembly: AssemblyInformationalVersion("${VERSION}")]
[assembly: ComVisible(false)]
EOF

"$CSC" -nologo -codepage:65001 -target:winexe -platform:x64 -optimize+ -out:StarRailTimeStop.exe \
  -win32icon:'assets\herta.ico' \
  -win32manifest:'assets\app.manifest' \
  -resource:'assets\herta.png,StarRailTimeStop.herta.png' \
  -resource:'assets\herta.ico,StarRailTimeStop.herta.ico' \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Xml.dll -r:Microsoft.CSharp.dll \
  'src\Program.cs' 'src\MainForm.cs' 'src\Theme.cs' 'src\Controls.cs' 'src\InputHook.cs' 'src\Mapping.cs' 'src\VirtualPad.cs' 'src\AutoStart.cs' 'src\Elevation.cs' '.build\VersionInfo.cs'

cp -f vendor/ViGEmClient/ViGEmClient.dll ViGEmClient.dll
