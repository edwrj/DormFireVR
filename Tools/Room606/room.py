"""Natural606 geometry, in room metres. Read only the verified FlightStick export.
Usage: python room.py path/to/isolated-unity-project path/to/linen-workdir [samples]
"""
import sys,struct
from pathlib import Path
from collections import defaultdict
from math import sin,cos,pi,sqrt,exp
import numpy as np
from numpy.linalg import norm
from light import finish

project,work=map(Path,sys.argv[1:3])
samples=int(sys.argv[3]) if len(sys.argv)>3 else 96
base={}
with (project/'existing.bin').open('rb') as f:
    while key:=f.readline().decode().strip():
        nv,ni=struct.unpack('<ii',f.read(8))
        data=np.fromfile(f,[('v','6f'),('c','4u1')],nv)
        base[key]=(data['v'][:,:3].copy().astype(float),data['v'][:,3:].copy(),data['c'],np.fromfile(f,'i',ni).reshape(-1,3))
geo=defaultdict(list)
move={}
X,Y,Z=np.eye(3)
def vec(*args):return np.array(args,float)
def unit(v):return np.asarray(v)/np.maximum(1e-9,norm(v,axis=-1,keepdims=True))
def group(name,org=(0,0,0),sign=(1,1,1)):
    global key,O,S
    key=name;O=np.array(org);S=np.array(sign)
def surface(p,n,tri,col,style,uv=None,atlas=False):
    p,n=np.asarray(p),np.asarray(n)
    if uv is None:
        major=np.argmax(abs(n[0]))
        a,b=((2,1),(2,0),(0,1))[major]
        if style==1 and major==1 and np.ptp(p[:,a])>np.ptp(p[:,b]):a,b=b,a
        if style==1 and major!=1 and np.ptp(p[:,a])>np.ptp(p[:,b])*1.6:a,b=b,a
        uv=p[:,[a,b]]
    tri=np.asarray(tri)
    if np.prod(S)<0:tri=tri[:,::-1]
    geo[key].append((p*S+O,n*S,tri,col,style,uv,atlas))
def face(p,col,style,atlas=True,normal=None,uv=None):
    p=np.array(p)
    n=unit(np.cross(p[1]-p[0],p[2]-p[0]))
    if norm(n)<.5:return
    if normal is None:normal=np.tile(n,(len(p),1))
    t=[[0,i,i+1] for i in range(1,len(p)-1)]
    surface(p,normal,t,col,style,uv,atlas and len(p)==4)
def panel(p,size,col,style=1,r=.002,rot=None):
    # Straight sides with a separate chamfer strip and mitred corner triangles.
    p=np.array(p);half=np.array(size)*.5
    axes=np.eye(3) if rot is None else rot.T
    r=min(r,min(half)*.67)
    u=axes*(half-r)[:,None]
    for j in range(3):
        a,b,c=np.roll(axes,-j,axis=0)
        A,B,C=np.roll(u,-j,axis=0)
        for s in (-1,1):
            m=p+s*(A+r*a)
            face([m-B-s*C,m+B-s*C,m+B+s*C,m-B+s*C],col,style)
            if r:
                for h in (-1,1):
                    mid=p+s*A+h*B
                    v=C*s*h
                    face([mid+s*r*a-v,mid+h*r*b-v,mid+h*r*b+v,mid+s*r*a+v],col,style,False)
    if r:
        for x in (-1,1):
            for y in (-1,1):
                for z in (-1,1):
                    d=np.array([x,y,z]);corner=p+d@u
                    pts=corner+axes*(r*d[:,None])
                    face(pts[::x*y*z],col,style,False)
def tube(points,r,col,style=10,seg=10,caps=True):
    points=np.array(points,float)
    dirs=unit(np.diff(points,axis=0))
    ts=unit(np.vstack((dirs[0],dirs[1:]+dirs[:-1],dirs[-1])))
    b=Y if abs(ts[0,1])<.94 else Z
    v=[];n=[];tri=[]
    theta=np.arange(seg)*2*pi/seg
    for i,(p,t) in enumerate(zip(points,ts)):
        a=unit(np.cross(b,t));b=np.cross(t,a)
        circle=np.outer(np.cos(theta),a)+np.outer(np.sin(theta),b)
        v.extend(p+circle*(r if np.isscalar(r) else r[i]));n.extend(circle)
        if i:
            for k in range(seg):
                u=(i-1)*seg+k;w=(i-1)*seg+(k+1)%seg
                tri.extend([[u,w,u+seg],[w,w+seg,u+seg]])
    surface(v,n,tri,col,style)
    if caps:
        face(v[:seg][::-1],col,style,False)
        face(v[-seg:],col,style,False)
def post(a,b,r,col,style=10,seg=10):tube([a,b],r,col,style,seg)

steel=0x485761; dark=0x30383d; iron=0x949698; satin=0x93918a
ash=0xd9bea0; birch=0xd6b996; edge=0xc6ac8e; back=0xcbb194
white=0xe9e6df;black=0x292c2b
linen=np.load(work/'linen.npz')
for k in linen.files:
    if k.endswith('_faces'):continue
    bed,label,col,style=k.split('_')
    group(bed+'/Linen')
    a=linen[k]
    surface(a[:,:3],a[:,3:6],linen[k+'_faces'],int(col,16),int(style),a[:,6:])
def rail(p,q,width,depth):
    a=np.array(p);b=np.array(q)
    n=unit(b-a);m=unit(np.cross(Z,n))
    panel(.5*(a+b),(width,norm(b-a)+.001,depth),steel,10,.002,np.stack([m,n,-Z],axis=1))
def frame():
    for x in (.052,.927):
        panel((x,1.808,.965),(.048,.084,1.908),steel,10,.003)
        for z in (.026,1.9):
            low=1.813 if x>.8 and z>1 else 0
            panel((x,(low+2.32)*.5,z),(.042,2.32-low,.042),steel,10,.003)
            panel((x,2.321,z),(.043,.012,.043),dark,10,.002)
            if low==0:panel((x,.022,z),(.046,.044,.046),black,10,.002)
            if x<.1:
                post((x,2.32,z),(x,3.063,z),.0105,iron,10,8)
                post((x,3.063,z),(.925,3.063,z),.008,iron,10,8)
        post((x,3.063,.026),(x,3.063,1.9),.0075,iron,10,8)
    for z in (.026,1.9):
        panel((.49,1.81,z),(.88,.078,.041),steel,10)
        for y in (2.035,2.26):panel((.49,y,z),(.84,.026,.025),steel,10)
        for x in (.31,.61):panel((x,2.05,z),(.019,.409,.019),steel,10)
    for j in range(14):panel((.49,1.836,.091+j*.134),(.848,.034,.13),0xb39575,1,.001)
    for y in (2.045,2.243):panel((.927,y,.778),(.027,.032,1.502),steel,10,.003)
    for z in (.407,.787,1.166,1.536):
        panel((.927,2.05,z),(.021,.412,.022),steel,10,.002)
        for y in (1.82,2.045):
            post((.938,y,z),(.954 if y<2 else .943,y,z),.0068,iron,11,8)
    for z in (.09,1.848):
        for y in (1.786,1.83):post((.951,y,z),(.955,y,z),.007,satin,11,6)
    tube([(.927,1.766,.026),(.923,1.734,.026),(.89,1.698,.026),(.844,1.676,.026),(.62,1.676,.026)],.016,steel)
def ladder():
    for z in (-.21,.21):
        pts=[(1.133,.012,z),(.716,1.292,z),(.709,1.32,z),(.707,1.345,z),(.712,1.365,z),(.725,1.391,z),(.75,1.417,z),(.871,1.515,z),(.894,1.54,z),(.91,1.565,z),(.921,1.596,z),(.927,1.625,z),(.927,1.85,z)]
        # Continuous rectangular bent steel tubing, radius on the exposed edges.
        for i,(x,y,_) in enumerate(pts):
            f=unit(np.array(pts[min(len(pts)-1,i+1)])-pts[max(0,i-1)])
            h=np.cross(f,Z)
            ring=[np.array(pts[i])+a*h+b*Z for a,b in [(-.020,-.015),(-.017,-.018),(.017,-.018),(.020,-.015),(.020,.015),(.017,.018),(-.017,.018),(-.020,.015)]]
            if i:
                for j in range(8):face([prev[j-1],ring[j-1],ring[j],prev[j]],steel,10)
            prev=ring
        panel((1.127,.021,z),(.048,.041,.043),black,10,.003)
        for j in (1.787,1.825):post((.946,j,z),(.955,j,z),.007,satin,11,6)
    for i in range(4):
        y=.328*(i+1);x=1.133-.325*y
        panel((x,y,0),(.083,.026,.40),steel,10,.003)
        for j in range(-2,3):panel((x+j*.013,y+.014,0),(.006,.0025,.369),0x656c70,10,0)
        for z in (-.185,.185):panel((x-.01,y-.024,z),(.04,.022,.012),steel,10,.001)
    panel((.912,1.806,0),(.046,.045,.417),steel,10)
    panel((.013,1.196,0),(.026,.085,.085),white,0)
    panel((.013,2.12,0),(.026,1.76,.018),0xd2cfc5,0)
    for z in (-.016,.016):panel((.027,1.201,z),(.003,.02,.008),dark,0,0)
def chair(i):
    paint=[0xb59a7b,0x9d9b8f,0xb99a74,0x8594a0][i-1]
    metal=0x858a88
    for z in (1.089,1.416):
        tube([(.583,.013,z),(.64,.397,z),(.646,.415,z),(.661,.426,z),(.677,.428,z),(.906,.428,z),(.925,.424,z),(.939,.409,z),(1.017,.013,z)],.0135,metal)
        tube([(.926,.403,z),(.95,.53,z),(1.011,.811,z)],.013,metal)
        post((1.011,.805,z),(1.012,.818,z),.0135,dark)
        for x in (.584,1.016):post((x,0,z),(x,.031,z),.016,black)
    for x in (.67,.905):post((x,.426,1.09),(x,.426,1.416),.012,metal)
    panel((.783,.455,1.252),(.396,.028,.393),paint,1,.009)
    # Pressed plywood back with rounded corners, riveted to the steel uprights.
    profile=[]
    for z,y,a in [(1.408,.795,0),(1.096,.795,pi/2),(1.096,.67,pi),(1.408,.67,pi*1.5)]:
        for t in np.linspace(a,a+pi/2,5):profile.append([z+.039*cos(t),y+.039*sin(t)])
    def at(z,y,t):
        return [.95+.211*(y-.55)-.64*(z-1.252)**2+t,y,z]
    rings=[[at(z,y,t) for z,y in profile] for t in (-.011,.011)]
    for j in range(len(profile)):
        a,b=rings
        face([a[j-1],b[j-1],b[j],a[j]],paint,1,False)
        for s,side in ((-1,a),(1,b)):
            q=np.array([at(1.252,.73,s*.011),side[j],side[j-1]])[::s]
            ns=unit(np.column_stack((np.ones(3),np.full(3,-.211),1.28*(q[:,2]-1.252))))*s
            face(q,paint,1,normal=ns,uv=q[:,[1,2]])
    for z in (1.089,1.416):
        for y in (.678,.79):
            x=at(z,y,-.011)[0]
            post((x-.003,y,z),(x+.053,y,z),.006,iron,11,8)
            post((x+.013,y,z),(x+.034,y,z),.011,metal,11,8)

def woodwork():
    for z in (.056,.542):panel((.335,.91,z),(.60,1.70,.021),birch)
    panel((.04,.91,.30),(.018,1.70,.47),back)
    for y in (.07,.441,1.743):panel((.335,y,.3),(.594,.025,.469),ash)
    panel((.33,.035,.30),(.532,.07,.47),edge)
    post((.32,1.61,.064),(.32,1.61,.54),.011,satin,11)
    panel((.037,1.24,1.228),(.02,1.004,1.35),back)
    panel((.171,1.252,1.211),(.309,.024,1.314),ash)
    panel((.328,1.25,1.211),(.008,.028,1.314),birch)
    panel((.17,1.258,.898),(.314,.986,.019),birch)
    panel((.179,1.004,.72),(.295,.02,.344),ash)
    panel((.167,1.735,1.22),(.30,.022,1.34),ash)
    for z in (.565,.875,1.844):panel((.327,.396,z),(.618,.687,.023),birch)
    panel((.32,.04,.72),(.56,.08,.315),edge)
    for y in (.074,.616):panel((.324,y,.72),(.60,.018,.288),birch)
    # Preserve the two original desktop collider footprints and the 773 mm support plane.
    panel((.335,.756,1.205),(.65,.034,1.30),ash,1,0)
    # Small curved return over the separately modelled corner support.
    contour=[(.660,1.37),(.682,1.49),(.718,1.60),(.741,1.68),(.741,1.82),(.735,1.84),(.718,1.855),(.660,1.855)]
    top=[vec(x,.773,z) for x,z in contour]
    bottom=[p-.034*Y for p in top]
    for j in range(1,len(top)):
        face([top[j-1],top[j],bottom[j],bottom[j-1]],edge,1)
    # Fan around the end of the return rather than its concave inner corner.
    for j in range(1,len(top)-1):
        for q,up in ((top,True),(bottom,False)):
            pts=[q[-1],q[j-1],q[j]]
            if np.cross(pts[1]-pts[0],pts[2]-pts[0])[1]<0:pts.reverse()
            if not up:pts.reverse()
            face(pts,ash,1,False,uv=np.array(pts)[:,[0,2]])
    panel((.437,.688,1.252),(.441,.023,.645),birch,1,.003)
    for z in (.94,1.567):panel((.352,.707,z),(.488,.048,.013),iron,11,.001)
    # Recessed cable guide and outlet strip are fixed parts of the carcase.
    post((.14,.772,1.675),(.14,.7745,1.675),.031,0x676764,10,16)
    panel((.14,.775,1.675),(.026,.0015,.012),dark,0,0)
    panel((.056,.93,1.585),(.018,.087,.182),0xe7e3db,0,.003)
    for z in (1.54,1.63):
        for u,v in [(-.013,.018),(.013,.018),(-.012,-.015),(.012,-.015),(0,-.004)]:
            panel((.066,.93+v,z+u),(.002,.009,.004),dark,0,0)
    for z in (.946,1.803):
        for y in (1.22,1.302,1.618):post((.046,y,z),(.049,y,z),.004,iron,11,8)
def leaf(name,x,y,z,h,w):
    panel((x,y,z),(.022,h,w),ash)
    front=x+.011
    for a,b,r,col in [(0,.004,.017,iron),(.004,.02,.009,dark),(.019,.029,.014,steel),(.029,.032,.012,iron)]:
        post((front+a,y+.07,z+w*.5-.035),(front+b,y+.07,z+w*.5-.035),r,col,11,14)
    for s in (-1,1):
        post((x+.007,y+s*h*.33-.025,z-w/2),(x+.007,y+s*h*.33+.025,z-w/2),.006,iron,11)
def drawer(name,x,y,z,h,w):
    panel((x,y,z),(.025,h,w),birch)
    panel((x-.237,y-h/2+.012,z),(.45,.018,w-.032),ash)
    for s in [-1,1]:
        panel((x-.237,y,z+s*(w/2-.022)),(.45,h-.016,.014),ash)
        panel((x-.237,y-.006,z+s*(w/2-.011)),(.416,.024,.006),iron,11,.001)
    panel((x-.453,y,z),(.016,h-.016,w-.04),ash)
    yc=y+(.026 if name=='Drawer' else .29*h)
    depth=.047 if key=='Bed3/Drawer' else .039
    panel((x+depth,yc,z),(.014,.014,.124),satin,11,.002)
    for s in (-1,1):
        panel((x+depth*.5+.006,yc,z+s*.052),(depth-.011,.012,.012),iron,11,.001)
        post((x+.012,yc,z+s*.052),(x+.016,yc,z+s*.052),.011,iron,11,10)
def books(i):
    # A small secondary book group kept clear of the free journal and mug.
    if i in (2,4):
        x=.18
        row=[0x667872,0xb0a596,0x64656a,0x7a5247,0xcac5b6]
        for j in range(4 if i==4 else 5):
            z=1.374+j*.031
            c=row[j]
            h=.244-.021*((i+j)%4)
            panel((x,1.264+h/2,z),(.162,h,.03),c,0,.0013)
            panel((x-.002,1.264+h,z),(.15,.001,.025),0xe8e0cb,0,0)
            for v in (.023,.027,h-.058,h-.039):
                panel((x+.0814,1.264+v,z),(.001,.002,.017),0xd1cbb8,0,0)
    # Fixed row occupies the original shelf collider. Outermost volume remains a rigidbody.
    palette=[0x566879,0xc3b49b,0x7d897a,0xe0ddd2,0x805e54,0x484f56,0xb9bcb4]
    for j in range(i+3):
        z=.635+j*.04;h=.183+.012*((j*3+i)%6);x=.151+.01*sin(9*j)
        c=palette[(j+2*i)%7]
        panel((x,1.264+h/2,z),(.143,h-.003,.032),0xe1dacc,0,.0005)
        for side in (-1,1):panel((x,1.264+h/2,z+.0175*side),(.152,h,.002),c,0,0)
        panel((x+.075,1.264+h/2,z),(.005,h,.037),c,0,.001)
        for v in (.022,.031,h-.028):panel((x+.0778,1.264+v,z),(.0009,.002,.027),0xb3976e,11,0)
        for k in range(3+j%3):
            panel((x+.0779,1.264+h-.048-k*.012,z),(.001,.007,.008),white if c!=0xe0ddd2 else dark,0,0)
def plant(size):
    # Raised lip, soil, arcing petioles and double-sided folded heart-shaped leaves.
    s=size
    def at(y):return (0,s*y,0)
    tube([at(y) for y in (-.055,-.051,.034,.041,.052,.055)],[s*u for u in (.046,.049,.061,.065,.065,.060)],0xd8d3c5,12,20)
    post(at(.054),at(.056),.054*s,0x483a2c,0,18)
    for h in (.038,.046):
        post(at(h),at(h+.0016),.0655*s,0x958d7d,12,20)
    for j in range(19):
        a=j*2.39996
        axis=vec(cos(a),0,sin(a));across=np.cross(axis,Y)
        r=(.074-.0032*j)
        h=.05+.0068*j+.021*sin(5*a)
        start=axis*r+Y*(h+.053)
        tube([s*(axis*.018+Y*.054),s*(axis*r*.45+Y*(.053+h*.71)),s*start],.0018*s,0x596c38,0,5)
        color=[0x49602c,0x607a43,0x384e2f,0x748043,0x415d31][j%5]
        length=.091+.022*sin(a)
        bend=1.31-.068*j
        for k,t in enumerate([0,.13,.29,.48,.68,.84,1]):
            mid=start+axis*length*t+Y*(.025*sin(t*pi)-bend*length*t*t+.016*t)
            width=.041*[.15,.81,1,.90,.66,.39,.026][k]
            row=[s*(mid+across*width*u+Y*width*(.31*abs(u)+.27*u*sin(a))) for u in (-1,0,1)]
            if k:
                for l in (0,1):
                    q=[old[l],old[l+1],row[l+1],row[l]]
                    face(q,color,17,False);face(q[::-1],color,17,False)
            old=row

for i in range(1,5):
    side=1 if i<=2 else -1
    end=1 if i in (1,4) else -1
    name='Bed%d/'%i
    def part(k):group(name+k,(side*1.86,0,3.47-end*2.11),(-side,1,end))
    part('Frame');frame()
    part('Woodwork');woodwork()
    part('Chair');chair(i)
    part('Study');books(i)
    for k,x,y,z,h,w in [('Wardrobe',.647,1.092,.30,1.274,.479),('Cupboard',.645,.343,.718,.515,.298)]:
        part(k);leaf(k,x,y,z,h,w)
    for k,y,z,h,w in [('Lower',.168,.30,.17,.478),('Upper',.352,.30,.167,.478),('Drawer',.678,.718,.106,.297)]:
        part(k);drawer(k,.645 if k=='Drawer' else .647,y,z,h,w)
    def slot(k,x,y,z):
        n=name+('R7_%d_'%i if k not in ('Journal','Cup','StorageBox') else '')+k
        move[n]=vec(side*(1.86-x),y,3.47+end*(z-2.11))
        return n
    slot('Archive',.25,.456+(.075 if i%2==0 else .070),.30)
    if i==3:
        slot('Journal',.195,1.266,1.21)
        slot('Cup',.206,1.309,.995)
        slot('StorageBox',.30,.121,.71)
    else:slot('Notebook',.186,1.281,1.22)
    if i==1:slot('Mug',.196,1.322,.982)
    if i==2:slot('Pencils',.37,.145,.72)
    if i!=2:
        s=.87 if i==4 else .82
        k=slot('Aloe',.174,1.266+.055*s,1.67 if i==4 else 1.59)
        group(k,move[k]);plant(s)
for s in (-1,1):
    group('LeftLadder' if s<0 else 'RightLadder',(1.86*s,0,3.47),(-s,1,1));ladder()
group('Entry/R7_Entry_Aloe',[1.50,.8495,1.124]);plant(1.1)

def curtain():
    # Woven double-sided pleats gathered just below the window crossbar.
    for side in [-1,1]:
        for i in range(26):
            t=i/25
            tie=exp(-((t-.624)/.112)**2)
            mid=1.205+.132*tie+.037*t
            w=.65-.161*t-.223*tie
            row=[]
            for j in range(49):
                u=j/48
                a=u*pi*15+.54*sin(u*11+t*3)+t*.42
                x=side*(mid+w*(u-.5)+.011*sin(4*t+u*12))
                z=5.767+(.053-.028*tie)*cos(a)+.01*sin(u*14+t*8)
                row.append(vec(x,2.616-t*1.81+.01*t*sin(u*20),z))
            if i:
                for k in range(48):
                    q=[old[k],old[k+1],row[k+1],row[k]]
                    col=0xc9bda9 if i in [15,16,25] else 0xe9e3d7
                    face(q,col,7,False);face(q[::-1],col,7,False)
            old=row

# Retain the surveyed shell and all mechanical pivots. Re-finish the source geometry.
sourceColors={0x26344a:steel,0x1b2735:dark,0xe9bf91:ash,0xf1cc9e:ash,0xffdfa8:edge,0xcd946d:back,0xbc7951:birch,
              0xfff9ed:0xedece8,0x19565c:0x486568,0x227e79:0x57716c,0x459e91:0x607874}
def rgb(c):
    v=np.array([(c>>16)&255,(c>>8)&255,c&255])/255.
    return np.round(np.where(v<.04045,v/12.92,((v+.055)/1.055)**2.4)*255).astype(int)
palette={tuple(rgb(k)):v for k,v in sourceColors.items()}
def tint(c):
    r,g,b=np.round(np.clip(1.055*(np.array(c)/255.)**(1/2.4)-.055,0,1)*255)
    col=.52*np.array([r,g,b])+.48*(.3*r+.57*g+.13*b)
    return palette.get(tuple(c),int(col[0])*65536+int(col[1])*256+int(col[2]))
def mug(k,scale,direction):
    group(k,move[k],(1,1,direction))
    steps=24
    profile=[(0,-.056),(.038,-.056),(.043,-.053),(.045,-.047),(.047,.052),(.046,.056),(.043,.056),(.042,.052),(.040,-.042),(.037,-.046),(0,-.046)]
    angles=np.arange(steps)*2*pi/steps
    ring=np.stack((np.cos(angles),np.zeros(steps),np.sin(angles)),axis=1)
    for i in range(1,len(profile)):
        r0,y0=profile[i-1];r1,y1=profile[i]
        normal=unit(ring*(y1-y0)+Y*(r0-r1))
        for j in range(steps):
            a,b=ring[j-1],ring[j]
            p=[a*r0+Y*y0,a*r1+Y*y1,b*r1+Y*y1,b*r0+Y*y0]
            ns=[normal[j-1],normal[j-1],normal[j],normal[j]]
            col=0x687477 if 5<=i<=6 else 0xe6e2d7
            if not r0:p.pop();ns=[-Y]*3
            if not r1:p.pop(1);ns=[Y]*3
            face(np.array(p)*scale,col,12,False,ns)
    handle=[vec(0,.003+.031*cos(a),.044+.034*sin(a))*scale for a in np.linspace(0,pi,13)]
    tube(handle,.007*scale,0xe6e2d7,12,9)
mug('Bed3/Cup',.76,-1)
mug('Bed1/R7_1_Mug',1,1)
for k,(v,n,c,tri) in base.items():
    if k in geo:continue
    group(k)
    assert len(v)%4==0,k
    if k=='Balcony/WindowWall':curtain()
    if np.any(np.ptp(tri//4,axis=1)):
        for t in tri:
            st=int(c[t[0],3])
            if k in ('Bed3/Cup','Entry/WaterCooler/SpareCup'):st=12
            surface(v[t],n[t],[[0,1,2]],tint(c[t[0],:3]),st)
        continue
    idx=tri[:,0]//4
    order=np.argsort(idx);offsets=np.r_[0,np.bincount(idx,minlength=len(v)//4).cumsum()]
    for j in range(len(v)//4):
        sub=tri[order[offsets[j]:offsets[j+1]]]-4*j
        if not len(sub):continue
        assert sub.max()<4 and sub.min()>=0,k
        sel=slice(j*4,j*4+4)
        col=tint(c[j*4,:3]);st=int(c[j*4,3]);q=v[sel]
        if st==7:continue
        if st==2:col=0xb5aea5
        if st==3:col=0xc5c4bd
        if k.endswith('Journal') and col not in [white] and c[j*4,0]>140 and c[j*4,1]<130:col=0x965346
        if k.startswith('Balcony/GreenDoor') and st==0:st=10
        if k in ('Bed1/R7_1_Mug','Bed3/Cup','Entry/WaterCooler/SpareCup'):st=12
        if k in ('Shell','Balcony/WindowWall') and st==0 and c[j*4,0]>225:st=13
        surface(q,n[sel],sub,col,st,atlas=len(sub)==2)
assert set(geo)==set(base),set(geo)^set(base)
finish(geo,move,project,samples)
