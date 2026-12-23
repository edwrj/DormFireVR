from pathlib import Path
out=Path(__file__).resolve().parents[1]/'Plans'
out.mkdir(exist_ok=True)
ink='#153443'; rust='#bc5a3c'; green='#13736a'; pale='#d4e8df'; stone='#ccd5d8'; sand='#f5dfac'
def rect(x,y,w,h,c,stroke=ink):
 a.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{c}" stroke="{stroke}" stroke-width="1.6"/>')
def line(x,y,u,v,c=ink,w=2):
 a.append(f'<path d="M{x} {y} L{u} {v}" fill="none" stroke="{c}" stroke-width="{w}"/>')
def text(x,y,s,size=19,c=ink,align="middle"):
 a.append(f'<text x="{x}" y="{y}" fill="{c}" text-anchor="{align}" font-size="{size}" font-family="Microsoft YaHei, sans-serif">{s}</text>')
def start(n,title,sub):
 global a
 a=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1440 900" width="1440" height="900">']
 rect(0,0,1440,900,'#faf9f4','none')
 text(64,54,'DORM FIRE    /    011     +     DESIGN     /     '+str(n),17,green,'start')
 text(64,110,title,37,ink,'start')
 text(1370,106,sub,19,rust,'end')
 line(64,141,1376,141)
def save(name):
 line(64,817,1376,817)
 text(64,861,'建筑设计图    /    尺寸单位 m    /    场景 +X 向右，平面 +Z 向上',18,green,'start')
 text(1376,861,'2026.12.13    ·    游戏空间推定，非现场测绘或疏散指引',17,ink,'end')
 (out/(name+'.svg')).write_text('\n'.join(a+['</svg>']),encoding='utf8')
def floor(f,y):
 x=90;w=90
 for i,n in enumerate(['淋浴','西梯','盥洗',7,9,11,13,15,17,19,'值班','卫生间','东梯','清洁']):
  l=x+w*i
  for k in [0,1]:
   t=y+222*k
   title=2*i+2 if k==0 else ('连廊' if f==1 and i==10 else n)
   dorm=type(title)==int
   stair=not dorm and '梯' in title
   c=pale if not dorm else '#f2e7d7'
   if stair:c=stone
   if title=='连廊' or (f==4 and title==16):c=sand
   rect(l,t,w,166,c)
   if dorm:rect(l,t+134*k,w,32,'#e8c3b2')
   if stair:
    for j in range(11):line(l+6,t+42+8*j,l+84,t+42+8*j,'#849194',1)
    line(l+45,t+42,l+45,t+122)
   text(l+45,t+(150 if stair else 89),f'{f}{title:02}' if dorm else title,20)
   line(l+33,t+166*(1-k),l+57,t+166*(1-k),green,6)
 rect(x,y+166,1260,56,'#fff7df')
 text(720,y+201,'中央走廊    ·    2.44 净宽    /    两端'+('窗' if f else '封闭门'),19)
 for i in (1,12):rect(x+90*i+73,y+216,15,6,rust)
for f,n in [(4,2),(1,3),(0,4)]:
 start(n,['地面层与共用大厅','仅 1F 连接两栋楼','标准层与 416'][min(f,2)],f'21 栋    /    {f}F    +{3.4*f:.2f}')
 floor(f,192)
 text(720,178,'14 × 4.20  =  58.80',17)
 if f==4:
  text(90,658,'偶数侧为宿舍，416 位于 4F，即从地面层算起的第 5 层。',23,green,'start')
  text(90,716,'2F、3F、5F、6F 延续编号。20 栋沿连廊中点南北镜像，416 为封闭门面。',20,ink,'start')
  text(90,765,'灰色为折返梯，红色小块为消防柜。封闭公共房间保留独立开间。',20,ink,'start')
 else:
  rect(990,613,72,175,sand if f else stone)
  rect(1062,613,270,175,'#f1ebdc')
  for y in (627,749):
   rect(1062,y,147,28,stone)
   text(1135,y+21,'大厅楼梯',16)
  text(1026,708,'连廊' if f else '底层',16)
  text(1184,708,'挑空' if f else '前台',20)
  text(1290,708,'入口' if not f else '高窗',16)
  text(90,659,'局部示意    /    右图为两栋之间的大厅',22,green,'start')
  text(90,712,'从值班室对应位置进入，直行接 20 栋 1F。' if f else '两栋 0F 与大厅之间无直接开口。楼梯底为锁门。',20,ink,'start')
  text(90,764,'两座内部楼梯均独立于大厅两侧的直跑楼梯。',19,ink,'start')
 save(f'Floor{f}')
start(1,'楼群与室外终点','总图    /    两条走廊轴距 40.00')
def site(x,z,w,d,c,title):
 rect(563+x*10,472-z*10,w*10,d*10,c)
 text(563+(x+w/2)*10,479-(z-d/2)*10,title,19)
site(-31.5,29.06,58.8,18.12,'#edcdb8','21 栋    /    主楼')
site(-31.5,-10.94,58.8,18.12,'#edcdb8','20 栋')
site(11,10,16,20,pale,'大厅')
site(-27,8,33,5,pale,'庭院')
site(-27,-3,33,5,pale,'庭院')
site(35,30,8,60,stone,'道路')
site(44,3,8,6,sand,'终点')
line(689,362,689,582,green,6)
text(719,343,'1F',17,green)
text(1170,350,'东侧校园',22,green)
text(1170,395,'入口 X = 27',18)
text(1170,547,'终点 X = 46',18)
save('Site')
start(5,'楼梯与大厅剖面','折返梯为展开投影    /    大厅沿直梯剖切')
for j in range(7):
 y=740-85*j
 text(78,y+6,f'{j}F',18)
 text(152,y+6,f'+{j*3.4:.2f}',16,green)
 line(205,y,295,y,ink,5)
 if j<6:
  line(295,y,465,y-42.5,rust,4)
  line(465,y-42.5,550,y-42.5,ink,5)
  line(550,y-42.5,295,y-85,rust,4)
text(395,792,'每跑 10 级    /    中间平台 +1.70',19)
line(715,740,1335,740,ink,7)
line(715,470,1335,470,ink,7)
line(715,470,715,740)
line(715,605,843,605,green,8)
line(843,605,1163,740,rust,6)
line(843,562,1163,697,ink,3)
line(843,562,843,605)
line(1335,470,1335,620)
text(775,580,'连廊',19)
text(1090,535,'两层挑空',23,green)
text(1220,691,'0F',18)
text(1040,790,'20 级 × 0.17    /    水平投影 8.00',18)
text(715,239,'宿舍楼层高 3.40，净高 3.20',24,green,'start')
text(715,311,'楼梯井两侧分别为上行和返回梯段。',19,ink,'start')
text(715,365,'大厅两侧对称，均从 1F 接到地面。',19,ink,'start')
save('Section')
