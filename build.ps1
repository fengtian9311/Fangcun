$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$ide='C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\Common7\IDE'
$core="$ide\PrivateAssemblies\Microsoft.Web.WebView2.Core.dll"
$loader="$ide\CommonExtensions\Microsoft\Markdown\runtimes\win-x64\native\WebView2Loader.dll"
Add-Type -AssemblyName System.Drawing
$b=New-Object Drawing.Bitmap 64,64
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'
$i=0
foreach($hex in '#DC867C','#364364','#364364','#75AA99'){
$x=3+31*($i%2);$y=3+31*[math]::Floor($i/2)
$brush=New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex))
$g.FillRectangle($brush,$x+5,$y,17,27);$g.FillRectangle($brush,$x,$y+5,27,17)
foreach($a in 0,17){foreach($c in 0,17){$g.FillEllipse($brush,$x+$a,$y+$c,10,10)}}
$i++
}
$stream=[IO.File]::Create("$PSScriptRoot\app.ico");[Drawing.Icon]::FromHandle($b.GetHicon()).Save($stream);$stream.Close()
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /platform:x64 /win32icon:app.ico /win32manifest:app.manifest /out:Fangcun.exe "/reference:$core" "/resource:$core,core" "/resource:$loader,loader" /resource:index.html,html App.cs
if($LASTEXITCODE){throw 'Build failed'}
