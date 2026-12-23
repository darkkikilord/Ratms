import numpy as np, random, math
from PIL import Image, ImageDraw
W,H=480,270
BAY=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16.0
def bay(h,w): return np.tile(BAY,(h//4+1,w//4+1))[:h,:w]
def rat(i,f=0,flip=False,scale=1):
    m=Image.open(f"src/rata_{i:02d}.png").convert("RGBA").crop((f*32,0,f*32+32,32))
    if flip: m=m.transpose(0)
    return m.resize((32*scale,32*scale),0) if scale>1 else m
def arma(n,size=40):
    m=Image.open(f"src/arma_{n}.png").convert("RGBA").resize((40,40),0)
    return m if size==40 else m.resize((size,size),0)
def foot(m):  # última fila con dibujo
    a=np.array(m)[:,:,3]; r=np.where(a.max(1)>100)[0]; return r.max()+1
def put(img,m,x,y): # apoya los pies en y
    img.alpha_composite(m,(int(x),int(y-foot(m))))
def noise(w,h,s,seed):
    r=np.random.RandomState(seed); g=r.rand(h//s+3,w//s+3)
    ys=np.arange(h)/s; xs=np.arange(w)/s; y0=ys.astype(int); x0=xs.astype(int); fy=(ys-y0)[:,None]; fx=(xs-x0)[None,:]
    fy=fy*fy*(3-2*fy); fx=fx*fx*(3-2*fx)
    a=g[y0][:,x0]*(1-fx)+g[y0][:,x0+1]*fx; b=g[y0+1][:,x0]*(1-fx)+g[y0+1][:,x0+1]*fx
    return a*(1-fy)+b*fy
def light(img,lights,amb,steps=9):
    """lights: (x,y,r,(r,g,b),fuerza). Luz a escalones tramada."""
    a=np.array(img.convert("RGB")).astype(float)/255; h,w=a.shape[:2]
    yy,xx=np.mgrid[0:h,0:w]; L=np.ones((h,w,3))*np.array(amb)
    for (x,y,r,c,k,*box) in lights:
        d=np.sqrt((xx-x)**2+((yy-y)*1.1)**2)/r; f=np.clip(1-d,0,1)**1.4*k
        if box:
            x0,y0,x1,y1=box[0]; m=np.zeros((h,w)); m[max(0,y0):y1,max(0,x0):x1]=1; f=f*m
        f=np.floor(f*steps+bay(h,w)*0.9)/steps
        L+=f[:,:,None]*np.array(c)
    return Image.fromarray((np.clip(a*L,0,1)*255).astype('uint8')).convert("RGBA")
