Add-Type -AssemblyName System.Drawing
$img=[Drawing.Bitmap]::new(2048,2048)
$g=[Drawing.Graphics]::FromImage($img)
$g.SmoothingMode='AntiAlias'
$g.TextRenderingHint='AntiAliasGridFit'
$fmt=[Drawing.StringFormat]::new()
$fmt.Alignment='Center'
$fmt.LineAlignment='Center'
function New-Paint($color){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#'+$color))}
function Add-Panel($x,$y,$w,$h,$color){$g.FillRectangle((New-Paint $color),$x,$y,$w,$h)}
function Add-Copy($s,$x,$y,$size,$color='ffffff'){
 $font=[Drawing.Font]::new('Microsoft YaHei',$size,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString([string]$s,$font,(New-Paint $color),[Drawing.PointF]::new($x,$y),$fmt)
 $font.Dispose()
}
$blue='174883';$sky='198cca';$white='ffffff'
foreach($i in 1..24){
 $g.ResetTransform()
 $g.TranslateTransform(256*($i%8),256*[math]::Floor($i/8))
 if($i -le 13){
   $g.FillEllipse((New-Paint $blue),10,10,236,236)
   Add-Copy $i 128 123 133
 }elseif($i -le 15){
   Add-Panel 0 0 256 256 $blue
   $g.ScaleTransform(1,2.25)
   Add-Copy "$($i-13) 号机" 128 57 55
 }elseif($i -eq 16){
   Add-Panel 0 0 256 256 $blue
   $g.ScaleTransform(1,.42)
   Add-Copy '洗衣使用指南' 128 50 30
   Add-Panel 10 100 236 197 $sky
   Add-Copy '分类    投放    启动' 128 135 22
   foreach($x in 49,128,207){
    Add-Panel ($x-23) 173 46 44 $white
    Add-Panel ($x-18) 173 36 22 $sky
   }
   Add-Copy '洗完请及时取走' 128 260 21
   foreach($y in 327,411,495){Add-Panel 15 $y 226 69 $white}
   Add-Copy '洗涤模式' 128 362 22 $blue
   Add-Copy '标准   快洗   单脱水' 128 447 20 $blue
   Add-Copy '服务指引' 128 530 22 $blue
 }elseif($i -eq 17 -or $i -eq 22){
   Add-Panel 0 0 256 256 $white
   Add-Panel 0 54 256 189 $sky
   Add-Copy '温馨提示' 128 26 27 $blue
   Add-Copy '请节约用水' 128 101 23
   Add-Copy '用后关好水龙头' 128 149 23
   Add-Copy '保持地面整洁' 128 197 23
 }elseif($i -eq 20){
   Add-Panel 0 0 256 256 '216164'
   $g.ScaleTransform(1,3)
   Add-Copy '公 共 洗 浴 区' 128 42 31
 }elseif($i -eq 23){
   Add-Panel 0 0 256 256 '39bada'
   Add-Panel 0 133 256 123 'e4f1ef'
   Add-Copy '洁 净' 128 69 46
   Add-Copy '洗衣液' 128 164 26 $blue
   Add-Panel 51 195 154 4 $sky
   Add-Panel 51 207 127 4 $sky
 }elseif($i -eq 24){
   Add-Panel 0 0 256 256 'f5f6f7'
   Add-Copy '清洁记录' 128 22 24 $blue
   foreach($y in 1..12){Add-Panel 19 (27+$y*16) 218 2 'aab3be'}
 }else{
   Add-Panel 0 0 256 256 'f9f9f9'
   Add-Panel 0 0 256 31 $blue
   Add-Panel 0 224 256 32 $sky
   $g.ScaleTransform(1,2.3)
   Add-Copy $(if($i -eq 18){'小 心 地 滑'}else{'请 保 持 清 洁'}) 128 55 31 $blue
 }
}
$g.Dispose()
$img.Save((Join-Path (Get-Location) 'Assets/DormFire/Building/WetSigns.png'))
$img.Dispose()
