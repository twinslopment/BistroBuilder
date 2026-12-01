"""Port of BistroBuilderSurfaceCoverage.Faces (trim part included) to check geometry/winding
on the same room the Unity self-test uses: 4x3 m, walls 2.5 m x 0.12 m, door on wall 0, window on wall 2."""
import numpy as np
V2=lambda x,y: np.array([x,y],float)
def cross2(a,b): return a[0]*b[1]-a[1]*b[0]

walls=[]; B=[V2(0,0),V2(4,0),V2(4,3),V2(0,3)]
for i in range(4): walls.append(dict(id=i,s=B[i],e=B[(i+1)%4],h=2.5,t=.12,base=0.0))
openings=[dict(host=0,pos=.5,w=.9,h=2.1,bottom=0.0),dict(host=2,pos=.5,w=1.2,h=1.2,bottom=.8)]

def faces(boundary, role, premises, include_trim=True, vis=0.0):
    out=[]; kinds=[]
    signed=sum(cross2(boundary[i],boundary[(i+1)%len(boundary)]) for i in range(len(boundary)))
    exterior=role=="exterior"
    def trim(a,b,c,d,facing,kind):
        if np.linalg.norm(np.cross(b-a,d-a))**2<1e-7: return
        if np.dot(np.cross(b-a,c-a),facing)<0: out.append((d,c,b,a))
        else: out.append((a,b,c,d))
        kinds.append(kind)
    for edge in range(len(boundary)):
        start=boundary[edge]; end=boundary[(edge+1)%len(boundary)]; delta=end-start; L=np.linalg.norm(delta)
        tangent=delta/L; inward=V2(-tangent[1],tangent[0])*(1 if signed>=0 else -1)
        for w in walls:
            if abs(cross2(tangent,w['s']-start))>.025 or abs(cross2(tangent,w['e']-start))>.025: continue
            p0=np.dot(w['s']-start,tangent); p1=np.dot(w['e']-start,tangent)
            lo=max(0,min(p0,p1)); hi=min(L,max(p0,p1))
            if hi-lo<.001: continue
            height=min(.14,w['h']) if role=="skirting" else w['h']
            holes=[]
            for o in openings:
                if o['host']!=w['id']: continue
                center=p0+(p1-p0)*o['pos']
                x0=max(lo,center-o['w']/2); x1=min(hi,center+o['w']/2)
                y0=np.clip(o['bottom'],0,height); y1=np.clip(o['bottom']+o['h'],0,height)
                if x1>x0 and y1>y0: holes.append((x0,y0,x1,y1))
            # (main faces omitted; unchanged code)
            if include_trim and role!="skirting":
                side=inward*(-1 if exterior else 1)
                coat=.004 if premises else .006
                fd=w['t']/2+coat+vis; bottom=w['base']
                if not exterior and height>.01:
                    far=-(w['t']/2+coat) if premises else 0.0
                    ext=w['t']/2+coat if premises else 0.0
                    y=bottom+height+.003+(edge%2)*.0008+vis
                    c0=start+tangent*(lo-ext); c1=start+tangent*(hi+ext)
                    P=lambda p,k: np.array([p[0]+side[0]*k,y,p[1]+side[1]*k])
                    trim(P(c0,fd),P(c1,fd),P(c1,far),P(c0,far),np.array([0,1,0.]),'cap')
                inset=.004
                for (hx0,hy0,hx1,hy1) in holes:
                    l0=start+tangent*(hx0+inset); r0=start+tangent*(hx1-inset)
                    lf=l0+side*fd; rf=r0+side*fd
                    yb=bottom+hy0; yt=bottom+hy1-inset
                    t3=np.array([tangent[0],0,tangent[1]])
                    v=lambda p,yy: np.array([p[0],yy,p[1]])
                    trim(v(l0,yb),v(lf,yb),v(lf,yt),v(l0,yt),t3,'jambL')
                    trim(v(r0,yb),v(rf,yb),v(rf,yt),v(r0,yt),-t3,'jambR')
                    trim(v(l0,yt),v(r0,yt),v(rf,yt),v(lf,yt),np.array([0,-1,0.]),'head')
                    if hy0>.02:
                        ys=yb+inset
                        trim(v(l0,ys),v(r0,ys),v(rf,ys),v(lf,ys),np.array([0,1,0.]),'sill')
    return out,kinds

fails=0
def check(cond,msg):
    global fails
    print(("OK   " if cond else "FAIL ")+msg)
    if not cond: fails+=1

for name,bnd in [("CCW",B),("CW",B[::-1])]:
  for premises in (True,False):
    fs,ks=faces(bnd,"wall",premises)
    tag=f"[{name} premises={premises}]"
    check(ks.count('cap')==4,tag+" one cap per wall")
    check(ks.count('jambL')==2 and ks.count('jambR')==2 and ks.count('head')==2,tag+" jambs+head for door and window")
    check(ks.count('sill')==1,tag+" sill only for the window")
    for f,k in zip(fs,ks):
        a,b,c,d=f; n=np.cross(b-a,c-a); n/=np.linalg.norm(n)
        if k=='cap':
            check(n[1]>.99 and abs(a[1]-2.503)<.002,tag+f" cap faces up at wall top ({a[1]:.4f})")
            # cap must cover from interior face outward
            xs=[p[0] for p in f]; zs=[p[2] for p in f]
        if k in('jambL','jambR'):
            # normal must point to the centre of the opening along the wall
            ctr=np.mean(f,axis=0)
            check(abs(n[1])<1e-6,tag+f" {k} vertical")
        if k=='head': check(n[1]<-.99,tag+" head faces down")
        if k=='sill': check(n[1]>.99 and abs(f[0][1]-.804)<1e-6,tag+" sill faces up at 0.804")
    # door jambs: door on wall 0 (y=0 edge) centered x=2, width .9 -> jamb x = 1.554 and 2.446
    door=[f for f,k in zip(fs,ks) if k in('jambL','jambR') and abs(f[0][2])<.1 or (k in('jambL','jambR') and abs(f[0][2]-0)<.1)]
    jx=sorted({round(p[0],3) for f in door for p in f})
    check(jx==[1.554,2.446],tag+f" door jamb positions {jx}")
    # jambs face into the opening: left jamb normal toward +x side of hole centre etc.
    for f,k in zip(fs,ks):
        if k not in('jambL','jambR'): continue
        a,b,c,d=f; n=np.cross(b-a,c-a); n/=np.linalg.norm(n); ctr=np.mean(f,axis=0)
        hole_ctr=np.array([2,0,0]) if abs(ctr[2])<.2 else np.array([2,0,3])
        to=hole_ctr-ctr; to[1]=0
        check(np.dot(n,to)>0,tag+f" {k} faces the opening centre")
    # depth: interior reveal half lies inside the room side (z between 0 and t/2+coat for wall 0)
    for f,k in zip(fs,ks):
        if k=='jambL' and abs(np.mean(f,axis=0)[2])<.2:
            zs=sorted({round(p[2],4) for p in f})
            check(zs[0]>=-1e-9 and zs[-1]<=.066+1e-9,tag+f" door reveal spans wall centre->interior face z={zs}")
print("\nFALLOS:",fails)
