from PIL import Image,ImageDraw,ImageFont
import sys
atlas=Image.new("RGBA",(1024,1024),"white")
for i in range(64):
 im=Image.new("RGBA",(128,128),"white")
 g=ImageDraw.Draw(im)
 b=g.rectangle
 def txt(t,y=64,s=30,c="white"):
  g.text((64,y),t,font=ImageFont.truetype("msyhbd.ttc",s),fill=c,anchor="mm")
 ink="#233844"
 if i<10: txt(str(i),59,114,ink)
 elif i==10: txt("F",59,114,ink)
 elif i==11:
  b((0,0,127,127),ink);b((6,4,121,26),"#98acaf")
  for x in range(24,122,20): b((x,4,x+3,26),ink)
  b((6,31,121,126),"#435265");b((10,33,117,124),"#354353")
  b((95,79,105,89),"#b0babc");b((79,81,104,82),"white")
 elif i==12:
  b((0,0,127,127),"#ab3023");b((6,4,121,124),"#ede4cf")
  b((10,9,117,74),"#73382c")
  for j in range(6):g.ellipse((19+j*4,13+j*4,89-j*4,71-j*4),outline="#ebd9b0",width=3)
  b((95,17,103,68),"#d93626");txt("消火栓",94,29,"#b4271a");txt("119",116,14,ink)
 elif i in [13,14]:
  b((0,0,127,127),["#187f83","#ab492e"][i-13]);txt(["公 告 栏","校园生活"][i-13],15,19)
  for j in range(3):
   x=5+j*40;b((x,30,x+36,121),"#fff3d6");b((x+4,35,x+32,42),ink)
   for k in range(49,112,6):b((x+4,k,x+29+k%5,k+1),"#768383")
   b((x+3,74-j*9,x+33,97-j*9),["#ecab57","#70bba2","#6a9fbe"][j])
 elif i==15:
  b((0,0,127,127),(0,0,0,0))
  for j in range(0,128,16):b((j,0,j+3,127),ink)
  for j in [0,23,101,121]:b((0,j,127,j+5),ink)
 elif i==16:
  b((0,0,127,127),"#8fa9af")
  for j in range(128):g.line((0,j,127,j),(144-j//2,178-j//2,193-j//2))
  for x in (0,32,63,94,124):b((x,0,x+3,127),ink)
  for y in (0,30,122):b((0,y,127,y+5),ink)
 elif i==17:
  b((0,0,127,127),"#eae4d4");g.ellipse((7,9,103,119),fill=ink)
  for y in range(17,116,6):b((4,y,106,y+2),"#c1c7c4")
  b((108,14,124,23),"#45829a")
 elif i>=18 and i<36:
  t=["楼梯间","淋浴室","盥洗室","卫生间","值班室","清洁间","已上锁","宿舍服务中心","学生公寓","出口","连廊","室外终点","20 栋","21 栋","公共区","安全出口","门卫","器材室"][i-18]
  b((0,0,127,127),"#087451" if i in (27,33) else ink)
  txt(t,62,110//len(t))
  height=round(180/len(t))
  im=im.crop((0,62-height//2,128,62+height//2)).resize((128,128),Image.Resampling.LANCZOS)
 elif i==36:
  b((0,0,127,127),"#374753");b((6,4,121,124),"#536471")
  for x in (18,76):b((x,20,x+32,55),"#afc4ca")
  b((62,0,65,127),ink);b((46,68,81,71),"#cad3cc")
 atlas.paste(im,(128*(i%8),128*(i//8)))
atlas.save(sys.argv[1])
