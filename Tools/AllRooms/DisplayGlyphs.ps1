# Rasterize the fixed HUD labels once on Windows. No font file ships in the app.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$room=(Resolve-Path "$PSScriptRoot/../../Assets/DormFire/Room416").Path
$glyphs=[regex]::Match((Get-Content "$room/Interaction/DisplayPanel416.cs" -Raw -Encoding utf8),'const string Glyphs="([^"]+)"').Groups[1].Value
if(!$glyphs -or $glyphs.Length -gt 255){throw 'Check glyph count'}
$sheet=[System.Drawing.Bitmap]::new(1024,1024)
$g=[System.Drawing.Graphics]::FromImage($sheet)
$font=[System.Drawing.Font]::new('Microsoft YaHei UI',48,[System.Drawing.FontStyle]::Regular,[System.Drawing.GraphicsUnit]::Pixel)
$format=[System.Drawing.StringFormat]::new()
$format.Alignment=$format.LineAlignment=[System.Drawing.StringAlignment]::Center
$g.TextRenderingHint=[System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$white=[System.Drawing.Brushes]::White
for($i=0;$i -lt $glyphs.Length;$i++){
    $x=($i%16)*64
    $y=[math]::Floor($i/16)*64
    $g.DrawString([string]$glyphs[$i],$font,$white,[System.Drawing.RectangleF]::new($x,$y,64,64),$format)
}
$g.FillRectangle($white,960,960,64,64)
$sheet.Save("$room/Resources/RoomGlyphs.png",[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$sheet.Dispose()
$font.Dispose()
$format.Dispose()
