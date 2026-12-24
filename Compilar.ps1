$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$opts=@('/nologo','/codepage:65001','/win32icon:Onda.ico','/resource:Main.xaml','/resource:Onda.ico',"/r:$f\WPF\PresentationFramework.dll","/r:$f\WPF\PresentationCore.dll","/r:$f\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll','Onda.cs')
& "$f\csc.exe" /out:Instalar-Onda.exe /target:winexe @opts
if($LASTEXITCODE -ne 0){throw 'Error de compilación'}
} finally { Pop-Location }
