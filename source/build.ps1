$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$package = Join-Path $PSScriptRoot 'dist/PdfCompressor-1.0'
if (Test-Path -LiteralPath (Join-Path $PSScriptRoot '../engine/gswin64c.exe')) {
    $package = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
}
New-Item -ItemType Directory -Force -Path $package | Out-Null
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:app.manifest /win32icon:app.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/out:$package/PdfCompressor.exe" Core.cs Program.cs
if ($LASTEXITCODE -ne 0) { throw 'Application compilation failed' }
Copy-Item -LiteralPath 'PdfCompressor.exe.config' -Destination $package
Write-Output 'Build succeeded'

