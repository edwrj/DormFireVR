"""In-world labels for the 606 exterior, using the room's existing cue style."""
from pathlib import Path
from PIL import Image, ImageFont, ImageDraw
import sys

labels=['左键右拖 · 转 90°','右拖开门 · 下滚拔出','握住 · 向右转 90°','右旋开门 · 后拉拔出',
        '已锁 · 先转钥匙','右键 · 插回锁孔','已开 · 松手回正','按住左键 · 上推',
        '对准锁孔按右键','插入钥匙后开门']
image=Image.new('RGBA',(512,128*len(labels)))
draw=ImageDraw.Draw(image)
font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',38)
for i,label in enumerate(labels):
    y=128*i+64
    w=round(font.getlength(label)/2)
    draw.rounded_rectangle((194-w,y-48,318+w,y+48),46,fill='#183342',outline='#b6e6dc',width=3)
    draw.ellipse((226-w,y-10,246-w,y+10),fill='#ffcd7c' if i in [1,3,4] else '#78e8c9')
    draw.text((278,y-3),label,font=font,anchor='mm',fill='#fffaf0')
image.save(Path(sys.argv[1])/'Assets/DormFire/Building/KeyHints.png')
