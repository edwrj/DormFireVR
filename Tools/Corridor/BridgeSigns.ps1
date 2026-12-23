# Rebuild the small type atlas in an isolated Unity project.
# Original, simplified signs, no photographic textures or personal information.
#requires -Version 7.0
param([Parameter(Mandatory)][string]$Project)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$target=(Resolve-Path "$Project/Assets/DormFire/Building").Path
if($target -notlike '*\.utmp\*'){throw 'Use a working project under .utmp'}
$texture=[Drawing.Bitmap]::new(2048,1024)
$g=[Drawing.Graphics]::FromImage($texture)
$g.SmoothingMode='AntiAlias'
$g.TextRenderingHint='AntiAliasGridFit'
$fmt=[Drawing.StringFormat]::new()
$fmt.Alignment='Center'
$fmt.LineAlignment='Center'
$brush=@{}
function Get-BridgeInk([string]$hex) {
    if(!$brush.ContainsKey($hex)){$brush[$hex]=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$hex))}
    $brush[$hex]
}
function Add-BridgeRect($x,$y,$width,$height,$hex) {
    $g.FillRectangle((Get-BridgeInk $hex),$x,$y,$width,$height)
}
function Set-BridgePanel($id,$hex) {
    $g.ResetTransform()
    $g.TranslateTransform(512*($id%4),256*[Math]::Floor($id/4))
    Add-BridgeRect 0 0 512 256 $hex
}
function Add-BridgeText([string]$words,$x,$y,$w,$h,$hex){
    $save=$g.Save()
    $g.TranslateTransform($x,$y)
    $font=[Drawing.Font]::new('Microsoft YaHei',100,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
    $size=$g.MeasureString($words,$font)
    $g.ScaleTransform($w/$size.Width,$h/$size.Height)
    $g.DrawString($words,$font,(Get-BridgeInk $hex),[Drawing.PointF]::new(0,-1),$fmt)
    $font.Dispose()
    $g.Restore($save)
}
Set-BridgePanel 0 '252d3b'
Add-BridgeRect 389 0 125 256 'efb94d'
Add-BridgeText '浙大宁波理工学院校园快递服务中心' 201 126 364 154 'fffdf4'
Add-BridgeRect 24 208 350 7 'da6b62'
Add-BridgeText '驿收发' 449 125 107 174 '232f3b'
Set-BridgePanel 1 'bbc1c5'
foreach($i in 0..84){Add-BridgeRect (6*$i) 0 2 256 '98a1a7'}
Add-BridgeText 'MT-TOMORROW造型' 256 128 452 126 '182532'
Set-BridgePanel 2 'f4f3e8'
Add-BridgeText '开物20舍' 256 130 465 169 '28323b'
Set-BridgePanel 3 'f4f3e8'
Add-BridgeText '开物21舍' 256 130 465 169 '28323b'
Set-BridgePanel 4 'f5f5ef'
Add-BridgeText '洗 衣' 256 89 425 187 '21508b'
Add-BridgeText '到店交取' 256 198 381 83 '315991'
Set-BridgePanel 5 'f7f9f8'
Add-BridgeText 'MT-TOMORROW造型' 256 129 439 95 '368c91'
Set-BridgePanel 6 '172d4b'
Add-BridgeText '公  告  栏' 256 39 275 58 'f1f2df'
Add-BridgeRect 15 67 482 173 'bd9b72'
foreach($j in 0..3){
    $x=25+119*$j
    Add-BridgeRect $x 78 101 151 'f8f8ee'
    Add-BridgeRect ($x+7) 89 85 10 '658499'
    foreach($k in 1..8){Add-BridgeRect ($x+9) (103+13*$k) (75-($k%3)*5) 4 'a2a6a2'}
}
Set-BridgePanel 7 'f2e3c6'
Add-BridgeText '文明寝室   美好生活' 239 37 397 60 '283950'
foreach($j in 0..2){
    $x=24+157*$j
    Add-BridgeRect $x 71 145 160 'fdfbf2'
    Add-BridgeRect ($x+4) 75 137 98 @('8aadb0','d39f76','46668a')[$j]
    Add-BridgeText @('共建','共享','共守')[$j] ($x+72) 122 102 55 'ffffff'
    foreach($k in 1..3){Add-BridgeRect ($x+14) (173+12*$k) (111-($k%2)*17) 3 '9d9b92'}
}
Set-BridgePanel 8 '133526'
Add-BridgeText '安全' 86 123 126 127 '74f9a4'
Add-BridgeText '出口' 428 123 126 127 '74f9a4'
Add-BridgeRect 173 31 165 193 '8affad'
Add-BridgeRect 188 46 135 182 '113023'
$g.FillEllipse((Get-BridgeInk '9cffac'),247,58,30,30)
$pen=[Drawing.Pen]::new((Get-BridgeInk '9cffac'),15)
$g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(205,115),[Drawing.Point]::new(248,100),[Drawing.Point]::new(274,123),[Drawing.Point]::new(308,123)))
$g.DrawLine($pen,253,97,237,148)
$g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(197,187),[Drawing.Point]::new(237,146),[Drawing.Point]::new(270,158),[Drawing.Point]::new(289,207)))
$pen.Dispose()
Set-BridgePanel 9 'efebe1'
Add-BridgeRect 0 0 512 41 '224672'
Add-BridgeText '校园文明公约' 256 23 326 43 'ffffff'
foreach($k in 1..11){Add-BridgeRect 46 (47+$k*16) (408-$k%3*23) 4 '8b97a0'}
Set-BridgePanel 10 'fcfbf4'
Add-BridgeText '消火栓' 256 118 441 157 'b52d2b'
Add-BridgeText '119' 256 206 128 62 'ab3129'
Set-BridgePanel 11 '143f46'
Add-BridgeText '宿舍服务中心' 256 123 464 173 'f0f6ed'
$g.Dispose()
$fmt.Dispose()
foreach($b in $brush.Values){$b.Dispose()}
$texture.Save("$target/BridgeSigns.png",[Drawing.Imaging.ImageFormat]::Png)
$texture.Dispose()
