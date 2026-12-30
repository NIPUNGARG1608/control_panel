param([switch]$Test,[switch]$Browser)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $base="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
 $refs=@('/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll',"/r:$base\WPF\UIAutomationClient.dll","/r:$base\WPF\UIAutomationTypes.dll","/r:$base\WPF\WindowsBase.dll")
 $opt=@('/nologo','/optimize+','/resource:pad.html,pad.html','/win32manifest:control.manifest','Host.cs','Qr.cs','Link.cs','Desk.cs','WebApps.cs','Live.cs','Practice.cs','/r:Microsoft.CSharp.dll')
 if ($Test) {
   $testPath=Join-Path $env:TEMP ("PadCheck-"+[guid]::NewGuid()+".exe")
   & "$base\csc.exe" @refs /target:exe /define:TEST /main:Tests /out:$testPath @opt Tests.cs
   if ($LASTEXITCODE) { throw 'Test build failed' }
   try {
     if ($Browser) {node check.cjs $testPath} else {node loopback.cjs $testPath}
     if ($LASTEXITCODE) { throw 'Tests failed' }
   } finally { Remove-Item -LiteralPath $testPath -ErrorAction SilentlyContinue }
 } else {
   & "$base\csc.exe" @refs /target:winexe /out:..\ControlPad.exe @opt
   if ($LASTEXITCODE) { throw 'Build failed' }
 }
} finally { Pop-Location }



