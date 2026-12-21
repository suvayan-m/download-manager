#!/bin/sh
# Build LocalIDM.exe with the C# compiler that ships with Windows.
set -e
cd "$(dirname "$0")"
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
cd src
"$CSC" -nologo -target:winexe -out:../LocalIDM.exe \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Xml.dll \
  Models.cs Icons.cs Controls.cs DownloadEngine.cs Forms.cs Program.cs
echo "Built LocalIDM.exe"
