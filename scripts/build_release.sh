#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."

TAG="${1:-v1.0.0}"
if [[ "$TAG" != v* ]]; then
  TAG="v${TAG}"
fi
VERSION="${TAG#v}"
if ! [[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
  echo "Invalid tag: $TAG (expected vX.Y.Z)" >&2
  exit 1
fi

CSC="${CSC:-/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe}"
mkdir -p .build dist

bash build.sh "$VERSION"

cat > .build/InstallerInfo.cs <<EOF
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("崩铁时停 安装程序")]
[assembly: AssemblyDescription("崩铁时停安装程序")]
[assembly: AssemblyCompany("Dq8515")]
[assembly: AssemblyProduct("StarRailTimeStop Setup")]
[assembly: AssemblyCopyright("Copyright (C) 2026 Dq8515")]
[assembly: AssemblyVersion("${VERSION}.0")]
[assembly: AssemblyFileVersion("${VERSION}.0")]
[assembly: AssemblyInformationalVersion("${VERSION}")]
[assembly: ComVisible(false)]

namespace StarRailTimeStop
{
    internal static class BuildInfo
    {
        public const string Version = "${VERSION}";
    }
}
EOF

"$CSC" -nologo -codepage:65001 -target:winexe -platform:x64 -optimize+ -out:'.build\Uninstall.exe' \
  -win32icon:'assets\herta.ico' \
  -win32manifest:'assets\app.manifest' \
  -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Windows.Forms.dll -r:Microsoft.CSharp.dll \
  'installer\Uninstaller.cs' 'installer\Installation.cs' 'installer\Maintenance.cs' 'src\AutoStart.cs' 'src\Elevation.cs'

"$CSC" -nologo -codepage:65001 -target:winexe -platform:x64 -optimize+ \
  -out:"dist\\StarRailTimeStop-${TAG}-Setup.exe" \
  -win32icon:'assets\herta.ico' \
  -win32manifest:'assets\app.manifest' \
  -resource:'assets\herta.png,StarRailTimeStop.herta.png' \
  -resource:'assets\herta.ico,StarRailTimeStop.herta.ico' \
  -resource:'StarRailTimeStop.exe,payload.app' \
  -resource:'vendor\ViGEmClient\ViGEmClient.dll,payload.vigemclient' \
  -resource:'.build\Uninstall.exe,payload.uninstall' \
  -resource:'vendor\ViGEmBus\ViGEmBus_1.22.0_x64_x86_arm64.exe,payload.vigembus' \
  -resource:'LICENSE,payload.license' \
  -resource:'THIRD-PARTY-NOTICES.md,payload.notices' \
  -resource:'assets\icon-source.txt,payload.iconsource' \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  'installer\Installer.cs' 'installer\Installation.cs' 'installer\Maintenance.cs' 'src\Elevation.cs' 'src\Theme.cs' '.build\InstallerInfo.cs'

PORTABLE_ROOT=".build/portable/StarRailTimeStop-${TAG}"
rm -rf .build/portable
mkdir -p "$PORTABLE_ROOT/licenses"
cp -f StarRailTimeStop.exe "$PORTABLE_ROOT/"
cp -f ViGEmClient.dll "$PORTABLE_ROOT/"
cp -f vendor/ViGEmBus/ViGEmBus_1.22.0_x64_x86_arm64.exe "$PORTABLE_ROOT/"
cp -f LICENSE THIRD-PARTY-NOTICES.md "$PORTABLE_ROOT/licenses/"
cp -f assets/icon-source.txt "$PORTABLE_ROOT/licenses/"
cp -f README.md "$PORTABLE_ROOT/"

"$CSC" -nologo -optimize+ -target:exe -platform:x64 -out:'.build\ZipBuilder.exe' \
  -r:System.dll -r:System.Core.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll \
  'tools\ZipBuilder.cs'

rm -f "dist/StarRailTimeStop-${TAG}-Portable.zip"
.build/ZipBuilder.exe ".build\portable\StarRailTimeStop-${TAG}" "dist\StarRailTimeStop-${TAG}-Portable.zip"

(
  cd dist
  sha256sum "StarRailTimeStop-${TAG}-Setup.exe" "StarRailTimeStop-${TAG}-Portable.zip" > SHA256SUMS.txt
)

echo "Release artifacts:"
ls -lh dist
cat dist/SHA256SUMS.txt
