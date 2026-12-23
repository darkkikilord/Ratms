from lib import *
random.seed(5)
img=Image.new("RGBA",(W,H)); d=ImageDraw.Draw(img)
G=84  # suelo
# cielo de noche
n=noise(W,H,40,3); px=img.load()
cols=[(17,16,44),(27,24,64),(44,34,84),(72,48,100),(112,66,106)]
b=bay(H,W)
for y in range(G+14):
    for x in range(W):
        v=min(3.99,max(0,(y/(G+10))**1.3*4+b[y,x]*0.9-0.3)); px[x,y]=cols[int(v)]+(255,)
for _ in range(110):
    x,y=random.randrange(W),random.randrange(60); px[x,y]=random.choice([(230,225,250),(160,150,200),(255,240,200)])+(255,)
# colinas y árboles en silueta
for x in range(W):
    y=int(64+7*math.sin(x/47)+4*math.sin(x/17+1)); d.line((x,y,x,G+16),fill=(46,32,70))
    y=int(74+5*math.sin(x/31+2)+2*math.sin(x/9)); d.line((x,y,x,G+16),fill=(32,24,54))
def tree(x,y,h):
    def br(x,y,a,l,w):
        if l<3: return
        x2,y2=x+math.cos(a)*l,y-math.sin(a)*l; d.line((x,y,x2,y2),fill=(20,15,34),width=w)
        br(x2,y2,a+random.uniform(.25,.6),l*.68,max(1,w-1)); br(x2,y2,a-random.uniform(.25,.6),l*.68,max(1,w-1))
    br(x,y,math.pi/2,h,3)
tree(30,82,17); tree(452,80,15); tree(345,80,12)
# tierra
surf=[int(G+3*math.sin(x/38)+2*math.sin(x/13+2)) for x in range(W)]
n1,n2=noise(W,H,26,8),noise(W,H,7,9)
E=[(66,40,24),(84,51,30),(103,64,36),(120,77,43)]
for x in range(W):
    for y in range(surf[x],H):
        v=n1[y,x]*2.6+n2[y,x]*1.2-(y-G)/190+b[y,x]*0.55; px[x,y]=E[max(0,min(3,int(v)))]+(255,)
    for k in range(4): px[x,surf[x]+k]=[(150,214,84),(98,168,58),(70,130,48),(50,96,40)][k]+(255,)
    if random.random()<.45:
        for k in range(random.randint(1,4)): px[x,surf[x]-1-k]=(98,168,58,255)
    if random.random()<.3: px[x,surf[x]+4]=(50,96,40,255)
def rock(x,y,r):
    d.ellipse((x-r-1,y-r*.7-1,x+r+1,y+r*.7+1),fill=(38,24,18)); d.ellipse((x-r,y-r*.7,x+r,y+r*.7),fill=(104,100,102)); d.ellipse((x-r*.7,y-r*.6,x+r*.3,y),fill=(142,138,136))
for _ in range(34): rock(random.randrange(W),random.randrange(G+14,H),random.choice([2,3,3,4,5]))
for _ in range(9):  # huesos y raíces
    x,y=random.randrange(W),random.randrange(G+12,H-6); d.line((x,y,x+7,y+2),fill=(214,204,176)); px[x,y-1]=px[min(W-1,x+7),y+1]=(214,204,176,255)
# cuartos
R=dict(jugar=(18,104,250,180),multi=(272,100,462,176),opciones=(150,198,318,258),salir=(340,196,462,258),vestir=(18,198,132,258))
MASK=np.zeros((H,W),bool)
def room(r,back):
    x0,y0,x1,y1=r
    for y in range(y0-3,y1+3):
        for x in range(x0-3,x1+3):
            rx=max(x0+10-x,x-(x1-11),0); ry=max(y0+10-y,0)
            q=math.hypot(rx,ry)+ (n2[min(H-1,y),x]-.5)*2.4
            if q<=10: MASK[min(H-1,y),x]=True
            if q<=10: px[x,y]=back[int(min(2,max(0,n1[y,x]*2.2+b[y,x]*.8)))]+(255,)
            elif q<=12.4: px[x,y]=(34,20,14,255)
    for x in range(x0-1,x1+1):   # suelo de tablas
        for k in range(5): px[x,y1-4+k]=[(176,122,66),(140,92,48),(140,92,48),(104,66,34),(42,24,12)][k]+(255,)
        if x%19==0:
            for k in range(4): px[x,y1-4+k]=(60,36,18,255)
    for x in (x0+5,x1-9):        # puntales
        d.rectangle((x,y0+7,x+3,y1-5),fill=(122,80,42)); d.line((x,y0+7,x,y1-5),fill=(160,110,60)); d.line((x+4,y0+7,x+4,y1-5),fill=(42,24,12))
    d.rectangle((x0+3,y0+4,x1-4,y0+8),fill=(122,80,42)); d.line((x0+3,y0+4,x1-4,y0+4),fill=(168,116,62)); d.line((x0+3,y0+9,x1-4,y0+9),fill=(42,24,12))
B1=[(52,34,26),(62,41,30),(72,48,34)]
for k,r in R.items(): room(r,B1)
def tunnel(x0,y0,x1,y1):  # hueco con escalera
    d.rectangle((x0,y0,x1,y1),fill=(44,29,23)); d.line((x0-1,y0,x0-1,y1),fill=(34,20,14)); d.line((x1+1,y0,x1+1,y1),fill=(34,20,14))
    d.line((x0+2,y0-5,x0+2,y1),fill=(168,116,62)); d.line((x1-2,y0-5,x1-2,y1),fill=(122,80,42))
    for y in range(y0-3,y1,5): d.line((x0+2,y,x1-2,y),fill=(150,100,54))
tunnel(214,84,228,175); tunnel(290,175,304,253);
d.rectangle((130,234,152,253),fill=(44,29,23)); d.rectangle((130,254,152,257),fill=(140,92,48))
d.rectangle((250,150,274,171),fill=(44,29,23)); d.rectangle((250,172,274,175),fill=(140,92,48)); d.rectangle((318,234,342,253),fill=(44,29,23)); d.rectangle((318,254,342,257),fill=(140,92,48))
def box(x,y,w,h,c=(140,92,48),l=None):
    d.rectangle((x,y,x+w,y+h),fill=(42,24,12)); d.rectangle((x+1,y+1,x+w-1,y+h-1),fill=c); hi=tuple(min(255,int(v*1.3)) for v in c); d.line((x+1,y+1,x+w-1,y+1),fill=hi)
    if l: l(x,y,w,h)
def wood(x,y,w,h):
    for yy in range(y+4,y+h,4): d.line((x+1,yy,x+w-1,yy),fill=(104,66,34))
# JUGAR: armería y escuadra lista
fl=176
box(32,118,96,30,(88,58,36))
for i,a in enumerate(["Shotgun","Bazooka","Bat","MachineGun"]): img.alpha_composite(arma(a).resize((24,24),0),(34+i*23,121))
for i in range(4): box(134+0,fl-10-10*i if i<2 else fl-10-10*(i-2),14,9,(150,54,42) if i%2 else (92,104,58)) if i<2 else box(149,fl-10-10*(i-2),14,9,(92,104,58) if i%2 else (150,54,42))
img.alpha_composite(arma("Dynamite").resize((20,20),0),(140,137))
for x in range(176,214,13): d.ellipse((x,fl-9,x+14,fl),fill=(42,30,20)); d.ellipse((x+1,fl-8,x+13,fl-1),fill=(196,172,116)); d.line((x+3,fl-7,x+10,fl-7),fill=(224,204,150))
for x in range(182,208,13): d.ellipse((x,fl-16,x+14,fl-7),fill=(42,30,20)); d.ellipse((x+1,fl-15,x+13,fl-8),fill=(196,172,116)); d.line((x+3,fl-14,x+10,fl-14),fill=(224,204,150))
# MULTI: radio, mapa, antena
fl=172
box(286,114,52,32,(206,190,146)); d.line((290,136,304,122),fill=(196,48,38)); d.line((304,122,318,132),fill=(196,48,38)); d.line((318,132,332,120),fill=(196,48,38))
for p in ((290,136),(304,122),(318,132),(332,120)): d.rectangle((p[0]-1,p[1]-1,p[0]+1,p[1]+1),fill=(120,20,20))
d.line((292,126,330,142),fill=(120,150,150))
box(368,fl-16,62,4,(150,100,54)); d.rectangle((371,fl-12,374,fl),fill=(104,66,34)); d.rectangle((424,fl-12,427,fl),fill=(104,66,34))
box(376,fl-42,46,26,(78,92,66))
for k in range(3): d.ellipse((380+k*9,fl-25,386+k*9,fl-19),fill=(210,200,170)); d.point((383+k*9,fl-24),fill=(40,30,20))
d.rectangle((380,fl-38,404,fl-29),fill=(255,206,92)); d.line((392,fl-30,398,fl-37),fill=(150,30,20)); 
for y in range(fl-38,fl-28,2): d.line((408,y,418,y),fill=(36,42,30))
d.line((414,fl-43,414,60),fill=(96,96,104)); d.line((405,64,423,64),fill=(140,140,150)); d.line((408,70,420,70),fill=(140,140,150)); d.ellipse((412,56,416,60),fill=(255,80,60))
# OPCIONES: taller
fl=254
box(166,fl-18,58,5,(150,100,54)); d.rectangle((170,fl-13,173,fl),fill=(104,66,34)); d.rectangle((217,fl-13,220,fl),fill=(104,66,34))
def gear(cx,cy,r,c):
    for k in range(8):
        a=k*math.pi/4+.2; x,y=cx+math.cos(a)*(r+2),cy+math.sin(a)*(r+2); d.rectangle((x-2,y-2,x+2,y+2),fill=c)
    d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=c); d.ellipse((cx-r+2,cy-r+2,cx+r-4,cy+r-4),fill=tuple(min(255,v+28) for v in c)); d.ellipse((cx-2,cy-2,cx+2,cy+2),fill=(42,28,24))
gear(272,222,10,(150,146,140)); gear(254,232,6,(188,142,60)); 
for i,a in enumerate(["Blowtorch","Drill","Plunger"]): img.alpha_composite(arma(a).resize((20,20),0),(170+i*19,fl-37))
box(236,fl-9,20,9,(176,52,40)); 
# SALIR: puerta de tubería
d.ellipse((410,208,450,252),fill=(40,36,40)); d.ellipse((412,210,448,250),fill=(128,126,130)); d.ellipse((417,215,443,245),fill=(20,22,30))
for x in range(421,442,6): d.line((x,216,x,245),fill=(92,92,98),width=2)
d.arc((412,210,448,250),180,280,fill=(180,178,180))
for x in range(412,449,4): d.line((x,248,x+1,253),fill=(94,150,60))
# PERSONALIZACIÓN: vestuario con espejo de camerino
fl=254
R0,R1=(196,48,60),(122,26,42)
# papel pintado a rayas en la pared del fondo
for x in range(29,118):
    for y in range(210,fl):
        if (x//5)%2==0: c=img.getpixel((x,y)); img.putpixel((x,y),(min(255,c[0]+16),c[1]+4,c[2]+10,255))
# alfombra
d.rectangle((30,fl-1,118,fl),fill=R1); d.line((30,fl-1,118,fl-1),fill=R0)
for x in range(30,119,3): d.point((x,fl),fill=(240,190,90))
# perchero con ropa
d.line((31,222,57,222),fill=(200,200,206)); d.line((31,223,57,223),fill=(110,108,116))
for x in (31,57): d.line((x,222,x,fl-2),fill=(170,168,176)); d.line((x-2,fl-2,x+2,fl-2),fill=(110,108,116))
def shirt(x,c,l,stripe=None):
    dk=tuple(int(v*.68) for v in c); d.line((x+3,223,x+3,224),fill=(220,220,224))
    d.polygon([(x,227),(x+2,225),(x+5,225),(x+7,227),(x+7,230),(x+6,230),(x+6,225+l),(x+1,225+l),(x+1,230),(x,230)],fill=c)
    d.line((x+6,227,x+6,225+l),fill=dk); d.line((x+1,225+l,x+6,225+l),fill=dk)
    if stripe:
        for y in range(229,225+l,3): d.line((x+1,y,x+5,y),fill=stripe)
shirt(32,(214,72,58),14); shirt(38,(240,236,222),13,(52,84,160)); shirt(44,(92,122,62),17); shirt(50,(246,186,60),14,(150,90,30))
# botas debajo
for x,c in ((34,(96,58,34)),(42,(60,60,72)),(50,(150,44,60))):
    d.rectangle((x,fl-7,x+2,fl-2),fill=c); d.rectangle((x,fl-3,x+4,fl-2),fill=c); d.line((x,fl-7,x,fl-3),fill=tuple(min(255,v+40) for v in c))
# estante con sombreros
d.rectangle((62,221,90,223),fill=(140,92,48)); d.line((62,221,90,221),fill=(176,122,66)); d.line((62,224,90,224),fill=(42,24,12))
d.rectangle((66,212,71,219),fill=(34,32,42)); d.line((64,220,73,220),fill=(34,32,42)); d.line((66,217,71,217),fill=R0); d.line((67,212,67,216),fill=(84,80,100))          # chistera
d.pieslice((75,213,84,226),180,360,fill=(92,122,62)); d.line((74,220,85,220),fill=(62,86,42)); d.line((77,215,79,214),fill=(146,176,100))                                 # casco
d.polygon([(87,220),(89,212),(91,220)],fill=(250,120,170)); d.point((89,212),fill=(255,240,140)); d.line((87,218,91,218),fill=(255,240,140))                             # gorrito de fiesta
# espejo de camerino: marco dorado con bombillas
d.rectangle((97,214,117,252),fill=(74,42,20)); d.rectangle((98,215,116,251),fill=(222,164,66)); d.line((98,215,116,215),fill=(255,220,130)); d.rectangle((100,217,114,249),fill=(74,42,20))
for y in range(218,249):
    for x in range(101,114):
        k=(x+y)%22; v=(96,122,146) if k in(4,5,6,9) else (62,84,108); img.putpixel((x,y),v+(255,))
BULB=[(99,218+7*k) for k in range(5)]+[(115,218+7*k) for k in range(5)]
# botes de pintura (el editor de dibujo)
for x,c in ((88,(74,156,226)),(92,(238,92,132))): d.rectangle((x,fl-6,x+3,fl-2),fill=(150,150,158)); d.line((x,fl-6,x+3,fl-6),fill=c); d.line((x+1,fl-5,x+1,fl-4),fill=c)
def lamp(x,y): d.line((x,y,x,y+6),fill=(30,20,14)); d.rectangle((x-3,y+6,x+3,y+7),fill=(90,80,70)); d.rectangle((x-2,y+8,x+2,y+12),fill=(255,226,130)); d.rectangle((x-3,y+13,x+3,y+13),fill=(90,80,70))
LA=dict(jugar=[(80,113),(170,113)],multi=[(352,109),(440,109)],opciones=[(236,207)],salir=[(390,205)],vestir=[(60,207)])
for l in LA.values():
    for x,y in l: lamp(x,y)
base=img
# ratas de decorado fijas (las que andan van aparte)
def scene(im):
    put(im,rat(13),36,176); put(im,rat(4),66,176); put(im,rat(24),98,176); put(im,rat(12,0,True),168,176-0)
    put(im,rat(21),344,172); put(im,rat(25,0,True),424,172)
    put(im,rat(17),196+0,254)
    put(im,rat(26),366,254)
    return im

warm=(1.25,.92,.52)
def lights(on):
    out=[]
    for k,l in LA.items():
        r=R[k]; bx=(r[0]-1,r[1]-1,r[2]+2,r[3]+2); f=1.15 if on else .34
        for x,y in l: out.append((x,y+10,92 if on else 60,warm,f,bx))
        if on: out.append(((r[0]+r[2])//2,(r[1]+r[3])//2,130,(1,.8,.55),.35,bx))
    out.append((412,26,190,(.7,.7,1.0),.75,(0,0,W,G+8)))
    out.append((414,58,14,(1.6,.4,.3),1.0,(395,44,434,76)))
    return out
amb=np.array([.52,.50,.62])
def comp(on):
    im=light(base,lights(on),amb)
    q=ImageDraw.Draw(im)
    for l in LA.values():
        for x,y in l: q.rectangle((x-2,y+8,x+2,y+12),fill=(255,236,160) if on else (214,150,70))
    if on:
        for x,y in BULB: q.point((x,y),fill=(255,246,200)); q.point((x+1,y),fill=(255,226,140))
    else:
        for x,y in BULB: q.point((x,y),fill=(170,120,70)); q.point((x+1,y),fill=(140,96,56))
    # la fila de arriba, lisa: en pantallas altas se alarga hacia arriba

    return im
nomoon=base.copy(); q=ImageDraw.Draw(base)
q.ellipse((396,10,428,42),fill=(247,226,150)); q.ellipse((404,16,411,23),fill=(222,190,110)); q.ellipse((414,27,419,32),fill=(222,190,110)); q.ellipse((398,30,402,34),fill=(222,190,110))
on=np.array(comp(True).convert("RGB")); off0=np.array(comp(False).convert("RGB"))
# fondo ancho (960x270): los lados son la madriguera en espejo, con una sola luna
E=240; m=np.array(nomoon.convert("RGB")); wide=np.concatenate([m[:,:E][:,::-1],np.array(base.convert("RGB")),m[:,W-E:][:,::-1]],1)
L=[]
for (x,y,rr,c,k,bx) in lights(False):
    if y>95:
        for f in (lambda v:v+E, lambda v:E-v, lambda v:2*W+E-v):
            a,b=sorted((f(bx[0]),f(bx[2])))
            if b>0 and a<W+2*E: L.append((f(x),y,rr,c,k,(max(0,a),bx[1],min(W+2*E,b),bx[3])))
    elif rr>100: L.append((x+E,y,rr,c,k,(0,0,W+2*E,G+8)))
    else: L.append((x+E,y,rr,c,k,(bx[0]+E,bx[1],bx[2]+E,bx[3])))
wi=light(Image.fromarray(wide),L,amb); q=ImageDraw.Draw(wi)
for l in LA.values():
    for x,y in l:
        for X in (x+E,E-1-x,2*W+E-1-x): q.rectangle((X-2,y+8,X+2,y+12),fill=(214,150,70))
wi=np.array(wi.convert("RGB")); wi[:,E:E+W][MASK]=off0[MASK]
on=np.where(MASK[:,:,None],on,0); al=(MASK*255).astype("uint8")
Image.fromarray(wi).save("../../Assets/Resources/Menu/madriguera_noche.bytes",format="PNG",optimize=True); Image.fromarray(np.dstack([on,al]).astype("uint8")).save("../../Assets/Resources/Menu/madriguera_luces.bytes",format="PNG",optimize=True); print(R,wi.shape)
