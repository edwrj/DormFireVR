"""Room 416 model source. Metres, Y up, entrance looking along +Z."""
from math import pi, sin, cos, sqrt
import json, os, sys, time
from pathlib import Path
import numpy as np
from numpy.linalg import norm

V=lambda *v:np.array(v,dtype=float)
X,Y,Z=np.eye(3)
TAU=2*pi
def unit(p): return p/max(norm(p),1e-9)
def yaw(a):
    c,s=cos(a),sin(a)
    return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def frame(p=(0,0,0),m=np.eye(3)):
    global origin,M,reverse
    origin,M,reverse=np.array(p),m,np.linalg.det(m)<0
def world(p):return origin+M@p
frame()
nodes={}
faces=[]
hits=[]
def group(name,p=(0,0,0)):
    global g
    g=name
    if g not in nodes:nodes[g]=world(p).tolist()
def hit(name,p,size,a=0):
    d=M@yaw(a)@X
    hits.append([g,name,world(p).tolist(),list(size),float(np.degrees(np.arctan2(-d[2],d[0])))])
def quad(col,a,b,c,d,style=0):
    pts=np.array([a,b,c,d])@M.T+origin
    if reverse:
        pts=pts[[2,1,0,3]] if (pts[3]==pts[0]).all() else pts[[0,3,2,1]]
    faces.append((g,col,style,pts))
def box(col,p,size,style=0,solid=None,R=None):
    if solid:hit(solid,p,size)
    x,y,z=(np.eye(3) if R is None else R).T*(np.array(size)*.5)[:,None]
    for a,b,c in ((x,y,z),(y,z,x),(z,x,y)):
        for s in (-1,1):
            t=p+s*a
            quad(col,t-b-s*c,t+b-s*c,t+b+s*c,t-b+s*c,style)
def B(col,x,y,z,w,h,d,*args,**kw):box(col,(x,y,z),(w,h,d),*args,**kw)
def cylinder(col,a,b,r,n=10,r2=None,style=0):
    a,b=np.array(a),np.array(b)
    axis=unit(b-a)
    u=unit(np.cross(axis,Y if abs(axis[1])<.92 else Z))
    v=np.cross(axis,u)
    ends=[u*cos(i*TAU/n)+v*sin(i*TAU/n) for i in range(n)]
    r2=r if r2==None else r2
    for i,e in enumerate(ends):
        f=ends[i-1]
        quad(col,a+r*f,a+r*e,b+r2*e,b+r2*f,style)
        quad(col,a,a+r*e,a+r*f,a,style)
        quad(col,b,b+r2*f,b+r2*e,b,style)
def pipe(col,ps,r,n=8):
    ps=np.array(ps)
    prev=None
    v=None
    for i,p in enumerate(ps):
        t=unit(ps[min(i+1,len(ps)-1)]-ps[max(0,i-1)])
        u=unit(np.cross(t,v if v is not None else (Y if abs(t[1])<.92 else X)))
        v=np.cross(u,t)
        ring=[p+r*(u*cos(j*TAU/n)-v*sin(j*TAU/n)) for j in range(n)]
        if i:
            for j in range(n):quad(col,prev[j-1],prev[j],ring[j],ring[j-1])
        prev=ring
def hoop(col,p,R,r,axis=Y,N=24):
    a=unit(np.cross(axis,X if abs(axis[0])<.5 else Y))
    b=np.cross(axis,a)
    pipe(col,[p+R*(a*cos(i*TAU/N)+b*sin(i*TAU/N)) for i in range(N+1)],r,5)
def slab(col,pts,y,h,style=0):
    # Convex xz footprint, positive signed area
    pts=[V(x,y-h/2,z) for x,z in pts]
    c=np.mean(pts,axis=0)
    d=Y*h
    for i,b in enumerate(pts):
        a=pts[i-1]
        quad(col,a,a+d,b+d,b,style)
        quad(col,c,a,b,c,style)
        quad(col,c+d,b+d,a+d,c+d,style)
def soft(col,p,size,r):
    # Chamfered corners and edge bands for cloth, paper, small appliances
    cx,cy,cz=p
    w,h,d=np.array(size)/2
    t=min(w*.7,d*.7,r*1.45)
    for j,(off,dy) in enumerate([(r,-h),(0,-h+r),(0,h-r),(r,h)]):
        a,b=w-off,d-off
        f=t-off*.58
        ring=[V(cx+x,cy+dy,cz+z) for x,z in [(-a+f,-b),(a-f,-b),(a,-b+f),(a,b-f),(a-f,b),(-a+f,b),(-a,b-f),(-a,-b+f)]]
        if j:
            for k in range(8):quad(col,old[k-1],ring[k-1],ring[k],old[k])
        if j==0 or j==3:
            c=V(cx,cy+dy,cz)
            for k in range(8):
                u,v=ring[k-1],ring[k]
                if j: u,v=v,u
                quad(col,c,u,v,c)
        old=ring

wall=0xfff9ed
ivory=0xfff4dd
milk=0xfffcf6
birch=0xe9bf91
maple=0xf1cc9e
edge=0xffdfa8
back=0xcd946d
oak=0xbc7951
seam=0x82543f
steel=0x26344a
ink=0x1b2735
alum=0xb7c6ca
silver=0xe1e8e6
brass=0xd99a51
jade=0x227e79
jadeD=0x19565c
jadeL=0x459e91
sea=0x68b8b0
honey=0xf4b954
blue=0x4876af
coral=0xe57d5f
green=0x609379
colors=[sea,blue,honey,coral]
def knob(p,a=X,r=.012):
    p=np.array(p)
    cylinder(brass,p,p+.014*a,r*.65)
    cylinder(ink,p+.011*a,p+.025*a,r,10,r*.88)
def plant(x,y,z,scale=1,pot=ivory):
    p=V(x,y,z)
    s=scale
    cylinder(pot,p,p+Y*.10*s,.048*s,10,.064*s)
    cylinder(pot,p+Y*.09*s,p+Y*.11*s,.067*s,10)
    cylinder(0x603c35,p+Y*.11*s,p+Y*.112*s,.056*s)
    for i in range(11):
        t=i*2.40
        v=V(sin(t),0,cos(t))
        a=p+Y*.112*s
        b=a+(v*(.102-.005*i)+Y*(.055+.012*i))*s
        c=(a+b)/2+Y*.024*s
        w=np.cross(v,Y)*s*.026
        for sg in (1,-1):
            left=c+sg*w
            right=c-sg*w
            quad([0x368373,0x78b86d,0x87bc8b,0x448862][i%4],a,left,b,right)
def books(x,y,z,n,seed=0):
    for i in range(n):
        h=.177+.019*((i*7+seed)%5)
        c=[blue,coral,ivory,sea,steel,brass,green][(i+seed)%7]
        B(c,x,y+h/2,z+i*.04,.152,h,.038)
        B(ivory,x,y+h+.0002,z+i*.04,.136,.001,.029)
        for dy in (.025,h-.04): B(edge if c!=ivory else sea,x+.0764,y+dy,z+i*.04,.001,.007,.028)
def notebook(x,y,z,color,angle=0):
    R=yaw(angle)
    p=V(x,y,z)
    for off,h,c in [(.002,.004,color),(.015,.022,ivory),(.028,.004,color)]:
        box(c,p+Y*off,(.221,h,.157),R=R)
    box(steel,p+R@V(0,.0308,.052),(.222,.002,.006),R=R)
    box(ivory,p+R@V(-.037,.0306,-.015),(.054,.0015,.085),R=R)
    for dz in (-.032,-.006,.02):
        box(color,p+R@V(-.035,.0317,dz),(.029,.0018,.003),R=R)
def deskProps(seed):
    c=colors[seed]
    books(.147,1.265,.595,5+seed,seed)
    if seed%2==0:
        plant(.20,1.265,1.58,.82)
        B(c,.16,1.265+.071,1.20,.20,.14,.255)
        B(ivory,.262,1.34,1.2,.004,.045,.091)
        B(steel,.265,1.34,1.2,.004,.009,.041)
    else:
        books(.143,.773,.645,4,seed+3)
        B(ivory,.154,1.34,1.54,.226,.15,.32)
        B(steel,.27,1.34,1.54,.005,.035,.09)
    for j in range([2,1,3,2][seed]):
        z=1.04+j*.135+(.142 if seed==1 else 0)
        B([ivory,0xffdc90,0xb6dcd7][(j+seed+1)%3],1*.049,1.08+(j%2)*.03,z,.003,.133,.114,R=np.array([[1,0,0],[0,cos(.08*j),sin(.08*j)],[0,-sin(.08*j),cos(.08*j)]]))
        B(c,.052,1.135+(j%2)*.03,z,.003,.021,.048)
        for l in range(3):B(back,.052,1.09-l*.019+(j%2)*.03,z,.004,.003,.065-l*.009)
    if seed!=1:
        # Desk lamp with a bent arm and a spun shade
        cylinder(c,(.34,.775,1.69),(.34,.8,1.69),.079,16)
        pipe(steel,[(.34,.8,1.69),(.32,1.04,1.71),(.35,1.175,1.57),(.385,1.181,1.537)],.011)
        cylinder(brass,(.317,1.04,1.71),(.343,1.04,1.71),.023)
        q=V(.39,1.18,1.53)
        d=V(.042,-.069,-.054)
        cylinder(c,q,q+d,.034,14,.076)
        cylinder(ivory,q+d,q+d*1.04,.07,14)
    if seed in (0,2):
        # Enamel shell with an open rim and a recessed base for the water surface.
        for j in range(12):
            a,b=[V(cos(k*TAU/12),0,sin(k*TAU/12)) for k in (j,j+1)]
            p=V(.43,.774,.78)
            lo,hi=p+.008*Y,p+.113*Y
            quad(ivory,p+.045*a,hi+.048*a,hi+.048*b,p+.045*b)
            quad(milk,hi+.048*a,hi+.043*a,hi+.043*b,hi+.048*b)
            quad(0xebe1cd,hi+.043*a,lo+.040*a,lo+.040*b,hi+.043*b)
            quad(ivory,lo,lo+.04*b,lo+.04*a,lo)
            quad(ivory,p,p+.045*a,p+.045*b,p)
        pipe(ivory,[V(.43,.833+.03*cos(a),.824+.033*sin(a)) for a in np.linspace(0,pi,13)],.007,5)
    elif seed==3:plant(.40,.775,1.48,.87,c)
    else:
        cylinder(sea,(.383,.774,1.56),(.383,.892,1.56),.048,10)
        for j in range(5):
            cylinder([brass,coral,steel,blue,milk][j],(.383,.89,1.54+.011*j),(.363+.011*j,.95+.019*(j%3),1.514+.02*j),.005,6)
        notebook(.491,.774,1.16,green,-.08)
    if seed==2:
        group('Bed3/Journal',(.493,.775,1.21))
        notebook(.493,.775,1.21,coral,-.18)
        hit('Book',(.493,.79,1.21),(.221,.03,.157),-.18)
    elif seed!=1:notebook(.5,.775,1.18,c,.13)
def doorPanel(name,y,z,h,w,x=.64,hinge=1):
    group(name,(x,y,z+hinge*w/2))
    B(maple,x,y,z,.022,h,w,1,'Panel')
    knob((x+.011,1.707 if y>2 else y+.07,z-hinge*(w/2-.035)))
    for s in [-1,1]:
        cylinder(seam,(x+.007,y+s*h*.33-.024,z+hinge*w/2),(x+.007,y+s*h*.33+.024,z+hinge*w/2),.006)
def drawer(name,x,y,z,h,w):
    group(name,(x,y,z))
    B(birch,x,y,z,.025,h,w,1,'Front')
    B(maple,x-.237,y-h/2+.012,z,.45,.018,w-.032,1,'Base')
    for s in [-1,1]:B(maple,x-.237,y,z+s*(w/2-.022),.45,h-.016,.014,1,'Side')
    B(maple,x-.453,y,z,.016,h-.016,w-.04,1,'Back')
    B(seam,x+.014,y+h*.27,z,.007,.018,.082)
    B(brass,x+.025,y+h*.29,z,.027,.012,.097)


def loft(side,end,num):
    frame((side*1.86,0,3.47-end*2.11),np.diag([-side,1,end]))
    root='Bed'+str(num)
    group(root+'/Frame')
    # upper bed
    for x in (.052,.927):
        B(steel,x,1.808,.965,.048,.084,1.908)
        for z in (.026,1.9):
            base=1.813 if x>.8 and z>1 else 0
            cylinder(steel,(x,base,z),(x,2.319,z),.023,10)
            cylinder(ink,(x,2.318,z),(x,2.33,z),.025,10,.019)
            hit('Upright',(x,(2.31+base)*.5,z),(.046,2.31-base,.046))
            if x<.1:
                cylinder(ink,(x,2.32,z),(x,3.063,z),.012)
                cylinder(ink,(x,3.063,z),(.925,3.063,z),.009)
        cylinder(ink,(x,3.063,.026),(x,3.063,1.9),.008)
    for z in (.026,1.9):
        B(steel,.49,1.81,z,.88,.078,.041)
        for y in (2.035,2.26):cylinder(steel,(.052,y,z),(.927,y,z),.015)
        for x in (.31,.61):cylinder(steel,(x,1.84,z),(x,2.26,z),.011)
    for i in range(14):B(oak,.49,1.836,.091+i*.134,.848,.034,.129,1)
    for y in (2.055,2.24):
        cylinder(steel,(.927,y,.026),(.927,y,1.536),.016)
    for z in (.414,.80,1.18,1.536):cylinder(steel,(.927,1.85,z),(.927,2.25,z),.012)
    pipe(steel,[(.927,2.26,.026),(.927,1.83,.026),(.91,1.75,.026),(.862,1.696,.026),(.785,1.676,.026),(.62,1.676,.026)],.021)
    hit('Bed',(.49,1.857,.96),(.93,.183,1.91))
    hit('Rail',(.93,2.05,.78),(.04,.42,1.54))
    # stencilled bed numbers
    for i,(y,z,h,d) in enumerate([(.022,0,.006,.027),(.011,.013,.023,.006),(-.011,.013,.023,.006),(-.022,0,.006,.027),(-.011,-.013,.023,.006),(.011,-.013,.023,.006),(0,0,.006,.027)]):
        if str(i) in ['12','01643','01623','5612'][num-1]:B(ivory,.9518,1.809+y,.152-z*side*end,.002,h,d)
    group(root+'/Linen')
    soft(milk,(.49,1.90,.96),(.82,.093,1.803),.028)
    c=colors[num-1]
    soft(c,(.49,1.988,1.212),(.833,.11,1.244),.048)
    soft([0xaddecf,0x99bee1,0xffdd9b,0xfba988][num-1],(.49,2.035,.745),(.838,.074,.272),.034)
    soft(ivory,(.493,2.01,.292),(.643,.142,.361),.065)
    for z in (1.51,1.555,1.60):B(ivory,.49,2.044,z,.73,.002,.014)
    group(root+'/Woodwork')
    # wardrobe with storage and base drawers
    for z in (.056,.542):
        B(birch,.335,.91,z,.60,1.70,.021,1,'Side')
    B(back,.04,.91,.30,.018,1.70,.47,1,'Back')
    for y in (.07,.441,1.743):
        B(birch,.335,y,.3,.594,.025,.469,1,'Shelf')
    B(seam,.33,.035,.30,.532,.07,.47)
    cylinder(alum,(.32,1.61,.064),(.32,1.61,.54),.011)
    B(back,.037,1.24,1.228,.02,1.004,1.35,1,'Backing')
    B(birch,.171,1.252,1.211,.309,.024,1.314,1,'Shelf')
    B(edge,.328,1.25,1.211,.008,.029,1.314)
    B(birch,.17,1.258,.898,.314,.986,.019,1,'Divider')
    B(maple,.179,1.004,.72,.295,.02,.344,1,'Cubby')
    B(maple,.167,1.735,1.22,.30,.022,1.34,1)
    for z in (.565,.875,1.844):B(birch,.327,.396,z,.618,.687,.023,1,'Side')
    B(seam,.32,.04,.72,.56,.08,.315)
    for y in (.074,.616):B(birch,.324,y,.72,.60,.018,.288,1,'Shelf')
    # recessed writing edge
    pts=[(.01,.554),(.66,.554),(.66,.82),(.64,1.1),(.644,1.25),(.686,1.49),(.745,1.69),(.745,1.819),(.721,1.855),(.01,1.855)]
    slab(maple,pts,.758,.03,1)
    slab(edge,pts,.74,.006)
    hit('Worktop',(.335,.756,1.205),(.65,.034,1.3))
    hit('Corner',(.692,.756,1.736),(.092,.034,.219))
    B(steel,.11,.774,1.399,.058,.002,.077)
    soft(edge,(.431,.685,1.252),(.441,.034,.645),.009)
    for z in (.94,1.567):B(alum,.352,.707,z,.488,.048,.013)
    doorPanel(root+'/Wardrobe',1.092,.30,1.274,.479,.647,-1)
    drawer(root+'/Lower',.647,.168,.30,.17,.478)
    drawer(root+'/Upper',.647,.352,.30,.167,.478)
    drawer(root+'/Drawer',.645,.678,.718,.106,.297)
    doorPanel(root+'/Cupboard',.343,.718,.515,.298,.645,-1)
    group(root+'/Chair',(.844,0,1.253))
    col=[oak,ivory,0xc78956,0x9aaab8][num-1]
    metal=steel if num%2 else silver
    for z in (1.089,1.416):
        pipe(metal,[(.583,.013,z),(.64,.414,z),(.655,.428,z),(.916,.428,z),(.939,.414,z),(1.017,.013,z)],.014)
        pipe(metal,[(.925,.403,z),(.95,.53,z),(1.011,.811,z)],.013)
        for x in (.584,1.016):cylinder(ink,(x,0,z),(x,.027,z),.016)
    soft(col,(.782,.456,1.252),(.391,.041,.383),.016)
    for y,h in ((.611,.064),(.78,.068),(.836,.037)):
        soft(col,(.959+(y-.55)*.204,y,1.252),(.032,h,.389),.009)
    for z in (1.083,1.145,1.25,1.355,1.421):
        B(col,.987,.696,z,.026,.115,.047 if z!=1.25 else .115,R=yaw(0))
    hit('Seat',(.792,.24,1.252),(.449,.48,.396))
    hit('Back',(.991,.66,1.252),(.085,.4,.396))
    group(root+'/Study')
    deskProps(num-1)

def ladder(side):
    frame((side*1.86,0,3.47),np.diag([-side,1,1]))
    group(('Left' if side<0 else 'Right')+'Ladder')
    for z in (-.21,.21):
        pipe(steel,[(1.133,.009,z),(.716,1.292,z),(.706,1.339,z),(.720,1.38,z),(.747,1.416,z),(.871,1.515,z),(.906,1.567,z),(.923,1.622,z),(.927,1.685,z),(.927,1.85,z)],.023,10)
        cylinder(ink,(1.13,0,z),(1.124,.028,z),.025)
    for i in range(4):
        y=.328*(i+1)
        x=1.133-.325*y
        B(steel,x,y,0,.088,.026,.421)
        for j in (-1,0,1):B(0x536270,x+j*.018,y+.014,0,.006,.002,.411)
    B(steel,.912,1.806,0,.046,.045,.417)
    for s in (-1,1):cylinder(alum,(.935,1.804,s*.166),(.941,1.804,s*.166),.009,6)
    hit('Base',(1.035,.31,0),(.205,.62,.45))
    hit('Slope',(.861,.973,0),(.245,.733,.45))
    hit('Bend',(.82,1.58,0),(.261,.517,.45))
    B(ivory,.013,1.196,0,.026,.085,.085)
    B(silver,.013,2.12,0,.026,1.76,.018)
    for z in (-.016,.016):B(ink,.027,1.201,z,.003,.02,.02)
for side in (-1,1):
    loft(side,1,1 if side>0 else 4)
    loft(side,-1,2 if side>0 else 3)
    ladder(side)
frame()

# Keep the window wall at the R2 room depth.
INSET=.42
DEPTH=6.42-INSET
TERRACE_EXTENSION=.43  # one exterior tile in Light.shader (style 3)

def entrance():
    group('Shell')
    B(0xeab69b,0,-.055,3.206-INSET/2,3.82,.11,6.46-INSET,2,'Floor')
    B(wall,0,3.236,3.235-INSET/2,3.88,.112,6.65-INSET,0,'Ceiling')
    for s in (-1,1):
        B(wall,s*1.915,1.59,DEPTH/2,.11,3.18,DEPTH,0,'Wall')
        B(0x655550,s*1.849,.047,DEPTH/2,.019,.094,DEPTH)
        B(ivory,s*1.846,3.153,DEPTH/2,.028,.05,DEPTH)
    # entrance, opening for the silvered wall mirror
    for l,r,b,t in [(-1.90,-1.03,0,3.18),(.09,.468,0,3.18),(1.208,1.90,0,3.18),(.468,1.208,0,.404),(.468,1.208,2.147,3.18),(-1.03,.09,2.702,3.18)]:
        B(wall,(r+l)/2,(b+t)/2,-.067,r-l,t-b,.134,0,'Entrance')
    B(ink,.976,.048,.01,1.77,.096,.019)
    group('Entry/Mirror')
    hit('Wall',(.838,1.275,-.052),(.75,1.75,.103))
    for x in (.462,1.214):B(silver,x,1.275,.013,.022,1.775,.025)
    for y in (.401,2.15):
        B(alum,.838,y,.013,.756,.021,.025)
        for x in (.489,1.187):cylinder(steel,(x,y,.021),(x,y,.029),.008)
    group('Entry/Surround')
    for x in (-1.005,.065):B(steel,x,1.353,-.015,.05,2.706,.104,0,'Jamb')
    for y in (2.096,2.678):B(steel,-.47,y,-.015,1.041,.052,.104,0,'Jamb')
    for x in np.linspace(-.87,-.07,6):cylinder(ink,(x,2.116,-.018),(x,2.664,-.018),.009)
    B(0xe6f5ff,-.47,2.386,-.075,1.029,.539,.01,5,'Light')
    for x,s in [(-.97,1),(.03,-1)]:
        R=yaw(-s*1.29)
        p=V(x,2.387,.035)
        for y in (-.242,.242):box(steel,p+R@V(.245*s,y,0),(.492,.04,.034),R=R)
        for u in (.01,.478):box(steel,p+R@V(u*s,0,0),(.031,.466,.034),R=R)
        box(0xbce8e9,p+R@V(s*.246,0,0),(.458,.448,.008),4,R=R)
        cylinder(alum,p+V(.16*s,-.265,-.01),p+R@V(.26*s,-.25,0),.005)
    for x in (-.973,.031):B(steel,x,1.041,-.038,.042,2.079,.016)
    B(steel,-.47,2.062,-.038,1.044,.025,.016)
    group('Entry/Door',(-.978,0,.012))
    B(0x515e70,-.47,1.039,-.002,1.011,2.058,.044,0,'Leaf')
    for y in (.175,1.025,1.899):cylinder(ink,(-.977,y,.022),(-.977,y+.095,.022),.01)
    B(0x275aa5,-.445,1.55,.022,.254,.36,.003)
    B(milk,-.445,1.52,.024,.228,.275,.002)
    for i in range(11):
        length=.124+(i*7%5)*.017
        B(steel,-.353-length/2,1.628-i*.021,.026,length,.004,.001)
        B(coral,-.342,1.628-i*.021,.026,.007,.007,.001)
    for j in (-1,1):
        B(ivory,-.445+j*.065,1.688,.025,.073,.007,.002)
    B(honey,-.445,1.694,.025,.028,.023,.003)
    B(honey,-.445,1.708,.025,.015,.012,.003)
    B(0x86939b,-.036,.943,.041,.141,.084,.041,0,'Lock')
    B(silver,-.036,.943,.064,.129,.072,.01)
    for dx in (-.052,.052):
        for dy in (-.026,.026): cylinder(ink,(-.036+dx,.943+dy,.068),(-.036+dx,.943+dy,.072),.004,6)
    group('Entry/Surround')
    B(alum,.055,.944,.046,.034,.076,.041)
    group('Entry/Door/Turn',(-.052,.943,.07))
    cylinder(seam,(-.052,.943,.069),(-.052,.943,.109),.026,12,.031)
    B(0x493539,-.052,.943,.112,.014,.051,.012,0,'Grip',yaw(.21))
    group('Entry/Utilities')
    for x,y,z,w,h in [(1.567,1.656,.048,.364,.211),(.756,2.418,.042,.393,.244),(.272,1.61,.018,.091,.092),(.37,1.61,.018,.091,.092),(.884,.32,.02,.086,.086)]:
        B(ivory,x,y,z/2,w,h,z)
        B(alum if z>.02 else milk,x,y,z,w*.9,h*.81,.012)
    for x in (.868,.9):B(ink,x,.326,.027,.005,.016,.004)
    B(steel,1.573,1.66,.055,.119,.015,.004)
    B(0xcabda3,.756,2.469,.052,.35,.112,.014)
    B(ivory,1.565,2.08,.008,.018,.647,.015)
    B(ivory,1.26,2.396,.008,.616,.014,.015)
    for i,x in enumerate((.272,.37)):
        group('Entry/Switch'+str(i+1),(x,1.61,.029))
        soft(milk,(x,1.61,.031),(.065,.072,.013),.004)
        B(sea,x,1.63,.038,.026,.005,.002)
    # tall entry cupboard with open shoe shelf below
    frame((-1.86,0,.028))
    group('Entry/ShoeCabinet')
    for z in (.022,.64,1.253):B(birch,.253,1.405,z,.494,2.8,.028,1,'Side')
    B(back,.02,1.41,.64,.025,2.78,1.257,1,'Back')
    for y in (.062,.353,1.559,2.796):
        B(maple,.266,y,.64,.507,.029,1.26,1,'Shelf')
    for j in range(6):B(oak,.083+j*.077,.206,.64,.051,.018,1.23,1)
    for i in range(4):
        doorPanel('Entry/Locker'+str(i+1),.96+1.227*(i//2),.333+.612*(i%2),1.171 if i<2 else 1.204,.601,.518,2*(i%2)-1)
    frame()
    group('Entry/Sideboard')
    B(back,1.838,.391,.752,.020,.74,1.189,1,'Backing')
    for z in (.172,.752,1.332):B(birch,1.534,.391,z,.614,.74,.026,1,'Side')
    for y in (.052,.40,.742):B(birch,1.535,y,.752,.608,.028,1.16,1,'Shelf')
    B(edge,1.534,.773,.752,.643,.03,1.214,1)
    plant(1.50,.789,1.124,1.1,sea)
    for i,z in enumerate((.463,1.044)):
        # Two bypass tracks keep the doors clear of the adjacent dispenser.
        x=1.195 if i==0 else 1.217
        grip=z+(.238 if i==0 else .188)
        group('Entry/Sideboard/Front'+str(i+1),(x,.399,z))
        B(maple,x,.399,z,.018,.683,.567,1,'Panel')
        B(seam,x-.010,.505,grip,.002,.108,.038)
        B(brass,x-.012,.505,grip,.003,.101,.032)
        B(steel,x-.014,.505,grip,.002,.086,.023)
    import cooler416
    cooler416.build(sys.modules[__name__])

def ceiling():
    group('Shell/Lighting')
    for z in (1.78,4.962):
        B(silver,0,3.136,z,.182,.077,1.231)
        for x in (-.049,.049):cylinder(milk,(x,3.087,z-.589),(x,3.087,z+.589),.022,10,style=5)
    cylinder(alum,(0,2.79,3.41),(0,3.18,3.41),.031)
    cylinder(silver,(0,2.826,3.41),(0,3.052,3.41),.104,16)
    p=V(0,2.777,3.41)
    for r in (.118,.195,.25):hoop(alum,p-Y*(.108-r*.35),r,.005,Y,28)
    for j in range(14):
        a=TAU*j/14
        d=V(cos(a),0,sin(a))
        pipe(alum,[p-Y*.104,p+d*.245-Y*.041,p+d*.253+Y*.043,p+Y*.086],.004,5)
    for j in range(3):
        R=yaw(j*TAU/3)
        box(0x88b1ad,p+R@V(.132,0,0),(.183,.014,.09),R=R)
    cylinder(steel,p-Y*.114,p,.062,16)
entrance()
ceiling()

def balcony():
    frame((0,0,-INSET))
    group('Balcony/WindowWall')
    for s in (-1,1):
        B(wall,1.196*s,.394,6.42,1.328,.788,.147,0,'Knee wall')
        B(wall,1.669*s,1.717,6.42,.382,1.881,.147,0,'Pier')
        B(ivory,1.013*s,.781,6.42,.963,.038,.21)
        B(0x67504c,1.21*s,.047,6.342,1.302,.092,.02)
        for x in (.556,1.45):
            if s==-1 or x!=.556:
                B(jadeD,x*s,1.698,6.421,.057,1.82,.09,0,'Post')
                continue
            # A blind, chamfered mortise cut into the green post itself.
            # The bolt centre is y=.915, z=6.421. No surface plate or keeper.
            def rim(x,y0,y1,z0,z1):
                return [V(x,y0,z0),V(x,y1,z0),V(x,y1,z1),V(x,y0,z1)]
            near=rim(.5275,.788,2.608,6.376,6.466)
            far=rim(.5845,.788,2.608,6.376,6.466)
            mouth=rim(.5275,.900,.930,6.406,6.436)
            throat=rim(.530,.902,.928,6.408,6.434)
            stop=rim(.5655,.902,.928,6.408,6.434)
            for i in range(4):
                j=(i+1)%4
                quad(jadeD,near[i],near[j],far[j],far[i])
                quad(jadeD,near[i],mouth[i],mouth[j],near[j])
                quad(0x397775 if i in (0,1) else 0x124249,mouth[i],throat[i],throat[j],mouth[j])
                quad(0x0e333a,throat[i],stop[i],stop[j],throat[j])
            quad(jadeD,*far)
            quad(0x0a242b,*stop[::-1])
            # Collision remains solid above/below, on both faces and behind the socket.
            for tag,a,b,c,d,e,f in [
                ('Lower',.5275,.5845,.788,.902,6.376,6.466),
                ('Upper',.5275,.5845,.928,2.608,6.376,6.466),
                ('Inside',.5275,.5845,.902,.928,6.376,6.408),
                ('Outside',.5275,.5845,.902,.928,6.434,6.466),
                ('Stop',.5655,.5845,.902,.928,6.408,6.434)]:
                hit('Post_'+tag,((a+b)/2,(c+d)/2,(e+f)/2),(b-a,d-c,f-e))
        B(jadeD,.556*s,.395,6.421,.052,.79,.09,0,'Jamb')
        for y in (.839,1.436):B(jadeD,1.004*s,y,6.414,.887,.056,.083)
        for y,h in ((1.136,.546),(1.785,.644)):B(0xacdae4,1.004*s,y,6.425,.854,h,.008,4)
        hit('Window',(1.004*s,1.469,6.42),(.86,1.33,.047))
    B(wall,0,2.887,6.42,3.725,.586,.147,0,'Header')
    for y in (2.128,2.576):B(jadeD,0,y,6.419,2.95,.071,.104)
    B(0xb4e0f2,0,2.351,6.425,2.9,.38,.008,4,'Glass')
    for x in (-.556,.556):B(ink,x,2.324,6.355,.021,.06,.039)
    B(jadeD,0,.016,6.414,1.07,.032,.128,0,'Sill')
    B(alum,0,2.653,6.279,3.17,.033,.061)
    # tied curtain folds with a weighted hem
    for s in (-1,1):
        for j in range(8):
            cylinder(alum,(s*(.916+j*.083),2.59,6.278),(s*(.916+j*.083),2.646,6.278),.009,6)
        for i,(y,mid,w,d) in enumerate([(2.62,1.202,.69,.09),(2.46,1.204,.663,.10),(1.98,1.244,.564,.111),(1.54,1.34,.356,.068),(1.471,1.352,.264,.041),(1.31,1.31,.369,.08),(.833,1.253,.538,.103),(.803,1.254,.537,.103)]):
            pts=[V(s*(mid+w*(j/32-.5)),y+.013*cos(j*1.5),6.21+d*cos(j*pi*.5)+.012*sin(i+j)) for j in range(33)]
            if i:
                for k in range(32):
                    a,b,c,e=prev[k],prev[k+1],pts[k+1],pts[k]
                    color=0xf4d39c if i in (4,7) else (0xe4dbc1 if k%4 in (0,3) else 0xffedcc)
                    quad(color,a,b,c,e,7);quad(color,c,b,a,e,7)
            prev=pts
    group('Balcony/AirConditioner')
    soft(milk,(-.369,2.941,6.241),(1.133,.314,.274),.039)
    B(steel,-.369,2.833,6.107,1.014,.045,.019)
    B(silver,-.369,2.819,6.089,1.014,.013,.05)
    B(sea,-.823,3.005,6.103,.077,.117,.004)
    for j in range(4):B(ivory,-.825,2.969+j*.022,6.10,.048,.009,.004)
    B(alum,-.365,2.91,6.102,.12,.014,.004)
    pipe(ivory,[(-.89,2.874,6.26),(-1.10,2.803,6.26),(-1.33,2.79,6.36)],.024)
    # Single outward opening leaf, hinge on the left as seen from indoors
    frame((-.516,0,6.469-INSET))
    group('Balcony/GreenDoor')
    for x in (.036,.997):B(jade,x,1.058,0,.07,2.041,.052)
    for y in (.086,.911,2.035):B(jade,.516,y,0,.912,.087,.054)
    for i in range(16):B(jadeL if i%2 else jade,.099+i*.05559,.503,0,.054,.742,.032)
    B(jadeD,.515,.51,0,.9,.739,.014)
    B(0xc3edec,.516,1.482,0,.896,1.026,.008,4)
    hit('Door',(.516,1.056,0),(1.035,2.041,.055))
    for y in (.24,1.03,1.85):cylinder(steel,(0,y,.018),(0,y+.10,.018),.012)
    # Low zinc slide bolt fixed to the indoor face of the centre rail.
    # The moving rod sits in two hollow rolled guides. Only its dark thumb
    # button projects towards the user; no separate pull handles on either face.
    zinc,edgeZ,shadowZ=0xa9a8a0,0xd5d1c4,0x66686a
    soft(shadowZ,(.925,.915,-.028),(.193,.072,.004),.0011)
    soft(zinc,(.925,.915,-.0305),(.191,.070,.004),.0011)
    for y in (.8825,.9475):
        B(edgeZ if y>.915 else 0x89877e,.925,y,-.0329,.178,.0018,.001)
    for x in (.840,1.009):
        for y in (.892,.938):
            cylinder(0x5b5753,(x,y,-.0324),(x,y,-.0335),.0054,10)
            cylinder(0x827a6f,(x,y,-.0335),(x,y,-.0352),.0045,10,.0037)
            B(0x3c3b39,x,y,-.0353,.0053,.0011,.0003)
    for x,w in ((.863,.023),(.984,.038)):
        # Cross-section in YZ; axis and rod centreline shared with frame opening.
        def ring(u,r):
            return [V(u,.915+r*cos(i*TAU/12),-.048+r*sin(i*TAU/12)) for i in range(12)]
        a,b=x-.5*w,x+.5*w
        r0,r1=ring(a,.0128),ring(b,.0128)
        t0,t1=ring(a,.0091),ring(b,.0091)
        for j in range(12):
            k=(j+1)%12
            quad(edgeZ if j in (9,10) else zinc,r0[j],r0[k],r1[k],r1[j])
            quad(0x626366,t0[j],t1[j],t1[k],t0[k])
            quad(0x858581,r0[j],t0[j],t0[k],r0[k])
            quad(0x96958c,r1[j],r1[k],t1[k],t1[j])
        for y in (.905,.925):
            B(zinc,x,y,-.039,w,.0055,.014)
    group('Balcony/GreenDoor/Bolt',(.897,.915,-.048))
    cylinder(0x888a86,(.822,.915,-.048),(.824,.915,-.048),.0065,12,.0080)
    cylinder(0xbebdb5,(.824,.915,-.048),(1.016,.915,-.048),.008,12)
    cylinder(0x999993,(1.016,.915,-.048),(1.019,.915,-.048),.008,12,.0058)
    cylinder(0x635d58,(.897,.915,-.053),(.897,.907,-.072),.0055,10)
    cylinder(0x71564a,(.897,.907,-.069),(.897,.907,-.073),.0085,12,.012)
    cylinder(0x59473f,(.897,.907,-.073),(.897,.907,-.082),.012,12)
    cylinder(0x796053,(.897,.907,-.082),(.897,.907,-.085),.012,12,.0098)
    hit('Thumb',(.897,.907,-.078),(.024,.024,.016))
    # Alignment datum only; the opening and all five contact solids are in WindowWall.
    group('Balcony/Socket',(1.073,.915,-.048))
    frame((0,0,-INSET))
    group('Balcony/Terrace')
    extra=TERRACE_EXTENSION
    B(0xe3ddd0,0,-.06,7.268+extra/2,3.811,.12,1.706+extra,3,'Floor')
    B(wall,0,3.241,7.25+extra/2,3.83,.124,1.55+extra)
    for s in (-1,1):
        frame((0,0,-INSET))
        B(0xfff5d9,s*1.931,1.582,7.241+extra/2,.142,3.224,1.65+extra,6,'Brick pier')
        # Move the outer profile as a unit, including the projecting centre and rail stops.
        frame((0,0,extra-INSET))
        B(0xfff4de,1.421*s,.314,7.841,.938,.628,.153,6,'Parapet')
        B(milk,1.421*s,.625,7.837,.938,.056,.212)
        B(wall,1.76*s,.748,7.841,.201,.298,.15,6)
        B(milk,1.76*s,.9,7.841,.203,.033,.178)
        B(0xfff5e3,.945*s,.264,7.996,.145,.528,.449,6,'Return')
        B(milk,.945*s,.545,7.982,.179,.043,.349)
        for y in (.76,.944,1.125,1.306):
            B(jade,1.34*s,y,7.841,.827,.048 if y==1.306 else .03,.055)
            B(jade,.945*s,y,8.011,.051,.048 if y==1.306 else .03,.375)
        for x in (.945,1.636):
            B(jade,x*s,.982,7.841,.048,.699,.046)
            B(jadeD,x*s,.671,7.841,.097,.045,.088)
        hit('Rail',(1.421*s,.983,7.84),(.938,.675,.068))
        hit('Return',(.945*s,.932,7.999),(.069,.764,.411))
        B(wall,.84*s,-.056,8.142,.29,.108,.188,3)
    B(0xf0ebda,0,-.06,8.178,1.805,.12,.118,3,'Step')
    B(0xfff4de,0,.265,8.173,1.811,.53,.127,6,'Parapet')
    B(milk,0,.543,8.17,1.84,.042,.175)
    for x in (-.945,-.272,.272,.945):
        B(jade,x,.93,8.173,.046,.765,.046)
        B(jadeD,x,.583,8.173,.098,.037,.087)
    for y in (.663,.817,.976,1.135,1.306):
        if y in (.663,1.306):B(jade,0,y,8.172,1.935,.051,.058)
        else:
            for s in (-1,1):B(jade,s*.605,y,8.172,.661,.032,.034)
    for s in (-1,1):box(jade,(0,.98,8.173),(.036,.759,.035),R=np.array([[.793,s*.609,0],[-s*.609,.793,0],[0,0,1]]))
    hit('Rail',(0,.943,8.173),(1.901,.776,.067))
    frame((0,0,-INSET))
    group('Balcony/Condenser')
    soft(milk,(-1.667,2.286,7.126),(.366,.588,.877),.026)
    hit('Body',(-1.667,2.286,7.126),(.366,.588,.877))
    p=V(-1.474,2.285,7.024)
    cylinder(steel,p-X*.013,p,.244,32)
    for j in range(5):
        a=j*TAU/5
        q=V(0,cos(a),sin(a))
        quad(0x506171,p+X*.005,p+.182*q+X*.005,p+.196*q+.086*np.cross(X,q)+X*.005,p+.072*q+.051*np.cross(X,q)+X*.005)
    for j in range(1,9):hoop(alum,p+X*.012,j*.03,.003,X,26)
    for i in range(5):
        a=i*pi/5
        d=V(0,sin(a),cos(a))*.246
        cylinder(alum,p+X*.016-d,p+X*.016+d,.004,5)
    cylinder(alum,p+X*.009,p+X*.025,.048,12)
    B(blue,-1.479,2.469,7.397,.014,.09,.131)
    for z in (6.851,7.412):
        B(alum,-1.658,1.968,z,.423,.043,.034)
        pipe(alum,[(-1.479,1.96,z),(-1.837,1.73,z),(-1.837,2.032,z)],.014)
    cylinder(ivory,(-1.774,0,7.613),(-1.774,3.2,7.613),.058)
    for y in (.456,2.556):cylinder(alum,(-1.774,y,7.613),(-1.774,y+.054,7.613),.065)
    frame()
balcony()

# Shared by the light baker, geometry exporter and mirror extraction.
moving={key for key in nodes if key.split('/')[-1] in
        {'Chair','Wardrobe','Cupboard','Lower','Upper','Drawer','GreenDoor','Bolt',
         'Switch1','Switch2','Front1','Front2','Locker1','Locker2','Locker3','Locker4'}}
moving.update({'Entry/Door','Entry/Door/Turn','Bed3/Journal'})

moving.update({'Entry/WaterCooler/ValveCold','Entry/WaterCooler/ValveHot'})
