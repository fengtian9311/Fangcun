$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$ide='C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\Common7\IDE'
$core="$ide\PrivateAssemblies\Microsoft.Web.WebView2.Core.dll"
$loader="$ide\CommonExtensions\Microsoft\Markdown\runtimes\win-x64\native\WebView2Loader.dll"
Add-Type -AssemblyName System.Drawing
# Render the four quadrants at each Windows icon size.
function PaintTile($graphics,$x,$y,$side,$radius,$fill){
 $path=New-Object Drawing.Drawing2D.GraphicsPath
 $d=2*$radius
 $path.AddArc($x,$y,$d,$d,180,90)
 $path.AddArc(($x+$side-$d),$y,$d,$d,270,90)
 $path.AddArc(($x+$side-$d),($y+$side-$d),$d,$d,0,90)
 $path.AddArc($x,($y+$side-$d),$d,$d,90,90)
 $path.CloseFigure()
 $graphics.FillPath($fill,$path)
 $path.Dispose()
}
$sizes=16,20,24,32,40,48,64,96,128,256
$writer=New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\app.ico"))
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Length)
$offset=6+16*$sizes.Length
$frames=@()
foreach($size in $sizes){
 $b=New-Object Drawing.Bitmap $size,$size
 $g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.PixelOffsetMode='Half'
 $g.ScaleTransform(($size/64),($size/64))
 $base=New-Object Drawing.Drawing2D.LinearGradientBrush ([Drawing.Point]::new(0,0)),([Drawing.Point]::new(64,64)),([Drawing.ColorTranslator]::FromHtml('#39488E')),([Drawing.ColorTranslator]::FromHtml('#172044'))
 $mint=New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#63E6C2'))
 PaintTile $g 0 0 64 15 $base
 PaintTile $g 12 12 18 5 ([Drawing.Brushes]::White)
 PaintTile $g 34 12 18 5 ([Drawing.Brushes]::White)
 PaintTile $g 12 34 18 5 ([Drawing.Brushes]::White)
 PaintTile $g 34 34 18 5 $mint
 if($size -ge 24){
 $pen=New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#162147')),3
 $pen.StartCap='Round';$pen.EndCap='Round';$pen.LineJoin='Round'
 $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(38,43),[Drawing.Point]::new(42,47),[Drawing.Point]::new(48,39)))
 $pen.Dispose()
 }
 $g.Dispose();$base.Dispose();$mint.Dispose()
 $buf=New-Object IO.MemoryStream
 $b.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
 $data=$buf.ToArray()
 $frames+=,$data
 $writer.Write([byte]($size%256));$writer.Write([byte]($size%256));$writer.Write([uint16]0)
 $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([int]$data.Length);$writer.Write([int]$offset)
 $offset+=$data.Length
 $buf.Dispose();$b.Dispose()
}
foreach($frame in $frames){$writer.Write([byte[]]$frame)}
$writer.Close()
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /reference:System.Web.Extensions.dll /target:winexe /optimize+ /platform:x64 /win32icon:app.ico /win32manifest:app.manifest /out:Fangcun.exe "/reference:$core" "/resource:$core,core" "/resource:$loader,loader" /resource:index.html,html App.cs
if($LASTEXITCODE){throw 'Build failed'}
