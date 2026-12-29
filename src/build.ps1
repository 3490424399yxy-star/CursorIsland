param([switch]$QA)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot '..\outputs') -Force | Out-Null
$cc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$html=[IO.File]::ReadAllText("$PSScriptRoot\ui.html").Replace('/*JS*/',[IO.File]::ReadAllText("$PSScriptRoot\ui.js"))
$html=$html.Replace('/*CSS*/',[IO.File]::ReadAllText("$PSScriptRoot\mac.css"))
[IO.File]::WriteAllText("$PSScriptRoot\index.html",$html)
$opts=@('/nologo','/nowarn:0649','/codepage:65001','/platform:x64','/t:winexe','/optimize+','/r:System.Web.Extensions.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Net.Http.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll','/resource:index.html,ui','/resource:web\runtimes\win-x64\native\WebView2Loader.dll,loader')
foreach($mod in 'Core','WinForms'){
 $file="Microsoft.Web.WebView2.$mod.dll"
 $opts+="/r:web\lib\net462\$file"
 $opts+="/resource:web\lib\net462\$file,$file"
}
if(Test-Path icon.ico){$opts+='/win32icon:icon.ico'}
if($QA){$opts+='/define:QA';$opts+='/out:QA.exe'}else{$opts+='/out:..\outputs\光标岛.exe'}
& $cc @opts App.cs Engine.cs SystemSkin.cs
if($LASTEXITCODE -ne 0){throw 'build failed'}
