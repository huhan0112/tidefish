$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = if ([Environment]::Is64BitOperatingSystem) { 'Framework64' } else { 'Framework' }
    $compiler = Join-Path $env:WINDIR "Microsoft.NET\$framework\v4.0.30319\csc.exe"
    & $compiler /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:tide.ico /out:TideCat-v2.exe *.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    Get-Item -LiteralPath .\TideCat-v2.exe
}
finally { Pop-Location }
