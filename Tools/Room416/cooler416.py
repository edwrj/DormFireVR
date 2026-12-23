"""416: moulded dispenser, in metres. Front is +Z, viewer's left is +X."""
from math import pi,sin,cos
import numpy as np


def build(m):
    v,quad,box,cyl,hit=m.V,m.quad,m.B,m.cylinder,m.hit
    X,Y,Z=m.X,m.Y,m.Z
    shell,trim,ceramic=0xfffbf1,0xe8e3d7,0xfffcf5
    inner,stone,graphite=0xf7f5ee,0xc6ccc9,0x404851
    path='Entry/WaterCooler'
    m.frame((1.006,0,0))
    m.group(path)

    # Counter-clockwise XZ and XY cross sections. Every reveal and lip is physical.
    def arc(x,z,r,first,last,n=3):
        return [(x+r*cos(a),z+r*sin(a)) for a in np.linspace(first*pi/180,last*pi/180,n+1)]
    def rounded(a,b,c,d,r,n=3):
        return (arc(b-r,c+r,r,-90,0,n)+arc(b-r,d-r,r,0,90,n)
                +arc(a+r,d-r,r,90,180,n)+arc(a+r,c+r,r,180,270,n))
    def loft(col,rings,front=False,bottom=True,top=True):
        last=None
        for j,(h,contour) in enumerate(rings):
            ring=[v(x,z,h) if front else v(x,h,z) for x,z in contour]
            if front:ring.reverse()
            if j:
                for i in range(len(ring)):
                    quad(col,last[i-1],ring[i-1],ring[i],last[i])
            if (not j and bottom) or (j==len(rings)-1 and top):
                c=np.mean(ring,axis=0)
                for i in range(len(ring)):
                    a,b=ring[i-1],ring[i]
                    if j:a,b=b,a
                    quad(col,c,a,b,c)
            last=ring
    def shape(col,rings,n=3):
        loft(col,[(y,rounded(-hw,hw,back,front,r,n)) for y,hw,back,front,r in rings])
    def plaque(col,x,y,z,w,h,d,r):
        p=rounded(x-w*.5,x+w*.5,y-h*.5,y+h*.5,r,3)
        loft(col,[(z,p),(z+d,p)],True,False)
    def spin(p,sections,n=16):
        # A continuous turned profile, without overlapping caps between steps.
        prev=None
        for h,r,c in sections:
            ring=[p+v(r*cos(2*pi*j/n),h,r*sin(2*pi*j/n)) for j in range(n)]
            if prev is not None:
                for k in range(n):
                    quad(c,prev[k-1],ring[k-1],ring[k],prev[k])
            prev=ring
        center=p+Y*sections[-1][0]
        for k in range(n):
            quad(c,center,prev[k],prev[k-1],center)

    # Low recessed foot, dry storage door and its finger recess beneath the tray.
    shape(graphite,[(.003,.152,.119,.510,.012),(.025,.155,.116,.516,.014)],2)
    shape(trim,[(.022,.159,.108,.523,.018),(.032,.170,.099,.530,.022),
                (.503,.170,.099,.530,.022),(.509,.168,.102,.529,.019)])
    shape(shell,[(.034,.143,.518,.533,.006),(.042,.152,.508,.539,.012),
                 (.486,.152,.508,.539,.012),(.491,.148,.512,.535,.010)])
    shape(0xd3cec1,[(.472,.084,.532,.540,.003),(.483,.091,.531,.542,.004)],2)
    shape(0xfffcf4,[(.481,.091,.531,.545,.006),(.489,.093,.530,.546,.007)],2)
    hit('Body',(0,.253,.313),(.339,.501,.435))

    # U-shaped tub. The front wall ends at z=535 mm; the back is 127 mm inside.
    # Side rails roll into the back of the niche; roof rounds down at both ends.
    def u(w,back):
        t=.009
        return (arc(.149,.119,.021,-90,0)
                +arc(.149,.516,.021,0,90)
                +arc(w+t,.528,t,90,180)
                +arc(w-.022,back+.022,.022,0,-90)
                +arc(-w+.022,back+.022,.022,-90,-180)
                +arc(-w-t,.528,t,0,90)
                +arc(-.149,.516,.021,90,180)
                +arc(-.149,.119,.021,180,270))
    loft(inner,[(y,u(w,b)) for y,w,b in
        [(.505,.141,.410),(.544,.141,.410),(.788,.141,.410),
         (.800,.139,.413),(.811,.133,.421),(.818,.123,.431),(.822,.111,.447)]],bottom=False,top=False)
    hit('Recess',(0,.667,.254),(.338,.318,.312))
    for s in (-1,1):
        hit('Side',(s*.1555,.667,.469),(.029,.305,.118))
        # A shallow inset and a short bank of recessed ventilation ribs on each side.
        for z in (.190,.300):
            for j in range(9):
                y=.578+j*.011
                box(0xb8b6ae,s*.1704,y,z,.0015,.005,.075)
                box(0xfffcf7,s*.1712,y+.0038,z,.0023,.0033,.077)
    # The upper moulding is deliberately wider than the inset. Slightly aged lid.
    shape(shell,[(.821,.166,.103,.526,.019),(.831,.170,.098,.539,.021),
                 (.916,.170,.098,.539,.021),(.922,.169,.099,.538,.021)])
    shape(0xc1bfb7,[(.922,.168,.100,.537,.020),(.924,.168,.100,.537,.020)],2)
    shape(0xf5eddc,[(.924,.170,.098,.539,.021),(.930,.172,.096,.541,.022),
                     (.949,.172,.096,.541,.022),(.958,.164,.103,.535,.019)])
    hit('Hood',(0,.890,.318),(.34,.137,.44))
    plaque(0xd5d5ce,0,.874,.537,.300,.069,.003,.014)
    plaque(0x202936,0,.874,.540,.294,.063,.0035,.012)
    # Small lozenge power windows under fine heat / cool symbols.
    for i,(x,c) in enumerate([(-.117,0x6fe9bc),(-.085,0x798c95)]):
        cyl(0x0d151e,(x,.866,.543),(x,.866,.544),.005,10)
        cyl(c,(x,.866,.544),(x,.866,.545),.0027,10,style=5)
        for k in (-1,0,1):
            p=v(x,.882,.544)
            d=v(.004*cos(k*pi/3),.004*sin(k*pi/3),0)
            if i: d=v(.0006,.0032,0);p+=.0029*k*X
            cyl(0x96a6a7,p-d,p+d,.00055,4)
    # Cast a water-drop emblem in the dark bezel rather than a fake text texture.
    for x,y,k,c in [(.094,.872,.010,0x95b8c5),(.090,.871,.004,0xc9dfe6)]:
        p=v(x,y,.544+(k<.009)*.0006)
        ring=[p+v(k*cos(a),k*sin(a),0) for a in np.linspace(.18*pi,-1.18*pi,10)]
        pts=[p+v(0,1.64*k,0)]+ring
        for j in range(len(pts)):quad(c,p,pts[j],pts[j-1],p)

    # Small proud tray, contrasting lower basin and actual open drainage slots.
    shape(trim,[(.498,.146,.41,.542,.010),(.510,.163,.400,.578,.018),
                (.526,.163,.400,.580,.018),(.530,.160,.403,.579,.017)])
    shape(0x6d7776,[(.530,.146,.422,.567,.014),(.531,.146,.422,.567,.014)])
    for i in range(11):
        box(0xede9de,0,.532,.433+i*.012,.276,.004,.004)
    for x in (-.138,-.003,.138):
        box(0xd8d6cc,x,.532,.493,.004,.004,.127)
    for x in (-.075,.075):
        cyl(0x697778,(x,.5338,.501),(x,.535,.501),.017,14)
        m.hoop(0xe2e1d8,v(x,.535,.501),.017,.00155,Y,14)
    hit('Tray',(0,.516,.495),(.314,.036,.175))

    # Valve barrels on real cradles. The white paddle and pin rotate as one part.
    for x,name,accent in [(-.075,'ValveCold',0x8a96de),(.075,'ValveHot',0xec929d)]:
        m.group(path)
        cyl(0xdfded3,(x,.743,.407),(x,.743,.424),.030,16,.026)
        cyl(0xfffcf3,(x,.743,.421),(x,.743,.506),.019,12,.015)
        spin(v(x,.702,.501),[
             (0,.008,stone),(.004,.009,stone),(.006,.009,0x959f9f),
             (.020,.019,ceramic),(.032,.022,ceramic),(.034,.023,ceramic),
             (.044,.0235,accent),(.049,.021,accent),(.052,.019,ceramic),
             (.058,.014,ceramic)],14)
        cyl(0x495861,(x,.7018,.501),(x,.703,.501),.006,10)
        cyl(0xfaf6ea,(x,.755,.501),(x,.767,.501),.008,12)
        hit(name+'Base',(x,.738,.496),(.041,.068,.047))
        m.group(path+'/'+name,(x,.767,.501))
        cyl(0xebe9dd,(x-.012,.767,.501),(x+.012,.767,.501),.009,12)
        cyl(0x64747a,(x-.0127,.767,.501),(x+.0127,.767,.501),.0028,10)
        # Side view: round knuckle, low swan-neck, broad flat finger pad.
        stations=[(-.006,.004,.009),(.005,.015,.010),(.016,.016,.012),
                  (.038,.009,.015),(.058,.008,.016),(.067,.011,.014),(.071,.012,.010)]
        for j,(z,h,w) in enumerate(stations):
            y=.767+h;z+=.501
            pts=[v(x+off,y+dy,z) for off,dy in
                 [(-w+.002,-.0035),(w-.002,-.0035),(w,-.0015),(w,.002),
                  (w-.002,.0035),(-w+.002,.0035),(-w,.002),(-w,-.0015)]]
            for i in range(len(pts)):
                if j:quad(ceramic,old[i-1],old[i],pts[i],pts[i-1])
                if j in (0,len(stations)-1):
                    a,b=pts[i-1],pts[i]
                    if not j:a,b=b,a
                    mid=v(x,y,z)
                    quad(ceramic,mid,a,b,mid)
            old=pts

    m.group(path)
    cyl(0xd3cfc6,(0,.956,.307),(0,.965,.307),.135,24,.128)
    cyl(shell,(0,.965,.307),(0,.980,.307),.128,24,.117)
    cyl(0x82a5af,(0,.980,.307),(0,.981,.307),.085,24)
    # A faceted, ribbed reusable water carboy. Smooth colour breaks on stepped PET.
    m.group(path+'/Bottle',(0,.970,.307))
    bottle=v(0,.971,.307)
    spin(bottle,[(0,.066,0x558a9f),(.023,.066,0x5f9eb1),(.038,.072,0x70adbf),
                 (.069,.115,0x70b4c7),(.091,.138,0x88c9d7),(.109,.146,0x90d1e0),
                 (.119,.149,0xb3e2ed),(.133,.149,0x85c3d5),(.141,.145,0xaddef0),
                 (.151,.145,0x6ba9c5),(.160,.151,0x81bad1),(.175,.151,0x83c3d7),
                 (.183,.147,0xb0dfeb),(.322,.147,0x6aa8c2),(.331,.151,0x77bbd3),
                 (.347,.151,0x99d1de),(.352,.146,0xb5e6eb),(.364,.146,0x69aaca),
                 (.369,.150,0x85c4d3),(.390,.150,0x96cbdc),(.398,.146,0xafdce5),
                 (.406,.145,0x80b8d0),(.419,.134,0xa6d7e7),(.421,.112,0xc2e3e8)],24)
    # Thin seal label and reference tick marks to preserve the room's graphic style.
    spin(bottle,[(.19,.148,0xbcdfe7),(.201,.148,0x4897a4),(.255,.148,0xe1f0ee),
                 (.259,.148,0x72afa9)],24)
    hit('Bottle',(0,1.191,.307),(.28,.427,.28))
    m.frame()

