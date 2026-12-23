"""Typeset the short in-world cues at 4x display size."""
from PIL import Image, ImageDraw, ImageFont
import sys
from pathlib import Path
rows=['握住 · 轻转','轻转手腕','往回拉','推拉 · 松手停','握住 · 推拉','握住 · 拿起','移到抽屉上方','松手收好','松手放回','先拉开抽屉','后退一点',
      '按住左键 · 横拖','左右轻拖','往下拖开门','上下拖动','按住左键 · 上下拖','按住左键 · 拿起','对准抽屉','松开收好','松开放回','先拉开抽屉','后退一点']
atlas=Image.new('RGBA',(1024,128*24))
draw=ImageDraw.Draw(atlas)
font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',42)
for i,label in enumerate(rows):
    y=128*i+64
    w=round(font.getlength(label)/2)
    draw.rounded_rectangle((194-w,y-48,318+w,y+48),46,fill='#183342',outline='#b6e6dc',width=3)
    draw.ellipse((226-w,y-10,246-w,y+10),fill='#ffcd7c' if i%11 in [1,9,10] else '#78e8c9')
    draw.text((278,y-3),label,font=font,anchor='mm',fill='#fffaf0')
y=128*len(rows)+64
draw.rounded_rectangle((6,y-53,506,y+53),37,fill='#183342',outline='#b6e6dc',width=3)
small=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',28)
draw.text((256,y-22),'滚轮 调距    Q/E 转向    F 投掷',font=small,fill='#fffaf0',anchor='mm')
draw.text((256,y+19),'Z/X 翻转    C/V 侧转    松手放下',font=small,fill='#98eee0',anchor='mm')
y+=128
draw.ellipse((239,y-17,273,y+17),fill='#183342ba')
draw.ellipse((243,y-13,269,y+13),fill='#fffef1e6')
draw.ellipse((249,y-7,263,y+7),fill='#183342c8')
extra=['按住 · 上下拖','上推开门 · 右滑锁','往左滑 · 解锁','推门 · 右滑上锁','已锁 · 左滑门栓','关灯','左键搬 · 空格坐','握把搬 · 扳机坐','空格起身','扳机起身','先拉出椅子','有阻挡','右键 · 开关水阀','接水中','水已满','搬动 · Q/E 转向','已上锁','已解锁','开灯','左右滑动','按住向下拉','按住向上推','按下 · 开阀','按下 · 关阀']
for i,label in enumerate(extra):
    y=128*i+64
    w=round(font.getlength(label)/2)
    draw.rounded_rectangle((706-w,y-48,830+w,y+48),46,fill='#183342',outline='#b6e6dc',width=3)
    draw.ellipse((738-w,y-10,758-w,y+10),fill='#ffcd7c' if i in [3,4,10,11,16] else '#78e8c9')
    draw.text((790,y-3),label,font=font,anchor='mm',fill='#fffaf0')
atlas.save(Path(sys.argv[1])/'Assets/DormFire/Room416/Interaction/Cues.png')
