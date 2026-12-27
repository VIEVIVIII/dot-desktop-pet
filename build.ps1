$ErrorActionPreference = "Stop"
Set-Location -LiteralPath $PSScriptRoot
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (!(Test-Path -LiteralPath $csc)) { throw ".NET Framework C# compiler not found." }
$outDir = Join-Path $PSScriptRoot "build"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exe = Join-Path $outDir "Dot Pet.exe"
$png = Join-Path $PSScriptRoot "MicEmoji.png"
$cs = Join-Path $PSScriptRoot "DotPet.cs"
& $csc /nologo /target:winexe /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll "/resource:$png,MicEmoji.png" "/out:$exe" "$cs"
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }
Write-Host "Built: $exe"