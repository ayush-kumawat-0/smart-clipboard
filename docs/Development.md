# Build and verify Smart Clipboard

[Overview](../README.md) · [Verification notes](Verification.md) · [User guide](Guide.md)

Install the .NET 8 SDK and .NET Framework 4.8 targeting pack on Windows. Open PowerShell at the repository root, where SmartClipboard.csproj lives. Build the app and tests together, run the suite, then check the built application.

~~~powershell
dotnet build .\tests\SmartClipboard.Tests.csproj -c Release
.\tests\bin\Release\net48\SmartClipboard.Tests.exe --ui --ocr
.\bin\Release\net48\SmartClipboard.exe --check
~~~

The tests use synthetic samples. The runtime folder contains the native x64 libraries and English and Hindi models copied into the output folder by the project file. Keep those files together when moving a build. The native listener and layered-window checks run on Windows. Run the full test command in a normal interactive desktop session. For packaging, use wixl from msitools in the source root after building the Release output.

~~~bash
wixl -a x64 -o SmartClipboard-1.0.1.msi packaging/SmartClipboard.wxs
~~~

The SDK normally appends a Git commit ID to builds from a clone. For the 1.0.1 release, build with SDK 8.0.416 and the following switches before running wixl to omit local commit metadata. Rebuilding the MSI can change package identifiers and timestamps.

~~~powershell
dotnet build SmartClipboard.csproj -c Release -p:EnableSourceControlManagerQueries=false -p:EnableSourceLink=false -p:IncludeSourceRevisionInInformationalVersion=false
~~~

A new published version needs a new Product Id and version. Keep the UpgradeCode stable. See [verification notes](Verification.md) and [automated results](TestResults.txt).

## Components

The x64 binaries are from [TesseractOCR 5.5.11](https://www.nuget.org/packages/TesseractOCR/5.5.11), which supplies Tesseract 5.5.5 and Leptonica 1.87.0. The app calls the native API directly. The English and Hindi language files are from [tessdata_fast](https://github.com/tesseract-ocr/tessdata_fast), distributed by Debian. Third-party notices are included in [runtime/notices](../runtime/notices) and installed with the app.

Smart Clipboard © 2026 Ayush Kumawat. Third-party components retain their own licences.
