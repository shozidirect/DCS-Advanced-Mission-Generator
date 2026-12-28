$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw "Classic .NET Framework C# compiler not found: $compiler" }
$source = Join-Path $projectRoot 'src\Program.cs'
$outputDir = Join-Path $projectRoot 'release'
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$output = Join-Path $outputDir 'DcsMissionGenerator.exe'
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /out:$output /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll $source
if ($LASTEXITCODE -ne 0) { throw "Compiler exited with code $LASTEXITCODE" }
Write-Host "Built $output"
$testSource = Join-Path $projectRoot 'tests\SmokeTest.cs'
$testOutput = Join-Path $outputDir 'SmokeTest.exe'
& $compiler /nologo /target:exe /platform:anycpu /optimize+ /out:$testOutput /reference:$output /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll $testSource
if ($LASTEXITCODE -ne 0) { throw "Smoke-test compiler exited with code $LASTEXITCODE" }
& $testOutput (Split-Path -Parent $projectRoot)
if ($LASTEXITCODE -ne 0) { throw "Smoke test failed with code $LASTEXITCODE" }
Remove-Item -LiteralPath $testOutput -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination (Join-Path $outputDir 'README.md') -Force
$package = Join-Path $outputDir 'DcsMissionGenerator-Portable.zip'
Compress-Archive -LiteralPath $output, (Join-Path $outputDir 'README.md') -DestinationPath $package -Force
Write-Host "Packaged $package"

