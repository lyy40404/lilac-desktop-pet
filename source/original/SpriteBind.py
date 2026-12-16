"""Compile the articulated quads and expression keys for the Lilac model."""
from pathlib import Path
import sys,math,json
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parent/'autorig'/'src'))
from autorig.build import RigBuilder,ArtMeshSpec
from autorig.mesh import Mesh

folder=Path(sys.argv[1])
rig=RigBuilder(960,1040,500.)
params={}
def param(name,keys,default=0):
    params[name]=rig.add_param("Param"+name,keys[0],keys[-1],default,keys)
for name in ["AngleX","AngleY","AngleZ"]:
    param(name,[-30.,0.,30.])
for name in ["EyeLOpen","EyeROpen"]:
    param(name,[0.,.16,.25,.42,.58,.68,1.],1.)
for name in ["HairSwing","Wing","Tail","Step"]:
    param(name,[-1.,0.,1.])
for name in ["Breath","MouthOpenY","Laptop"]:
    param(name,[0.,1.])
for name in ["ArmL","ArmR"]:
    param(name,[-1.,-.72,-.48,0.,.25,.50,.75,1.])
for name in ["ForeL","ForeR","WristL","WristR","GazeX","GazeY"]:
    param(name,[-1.,0.,1.])

param("Salute",[-1.,-.94,-.82,-.70,-.54,-.36,-.18,0.,.18,.36,.54,.70,.82,.94,1.])
param("Fan",[-1.,-.5,0.,.5,1.])
param("Smile",[0.,1.])
opacity=[]
def point_turn(pt,cx,cy,deg):
    m=math.radians(deg); c,s=math.cos(m),math.sin(m)
    v=np.asarray(pt,float)-np.array([cx,cy])
    return v @ np.array([[c,s],[-s,c]])+np.array([cx,cy])
def piece(idx,row):
    name,*v=row.split()
    x,y,w,h,u,v=map(int,v)
    rect=np.array([[x,y],[x+w,y],[x+w,y+h],[x,y+h]],float)
    uv=np.array([[u,v],[u+w*4,v],[u+w*4,v+h*4],[u,v+h*4]],float)/2048.
    uv[:,1]=1-uv[:,1]
    mesh=Mesh((rect-[96,104])*[.01,-.01],uv,[0,2,1,0,3,2])
    ids=[]
    side=1 if name.endswith("L") else -1
    if name=="Mantle":ids=["Breath"]
    elif name=="Tail":ids=["Tail"]
    elif name.startswith("Hair"):ids=["HairSwing","AngleX","Breath"]
    elif name.startswith("Wing"):ids=["Wing","Breath"]
    elif name.startswith("Boot"):ids=["Step"]
    elif name.startswith("Skirt"):ids=["HairSwing","Step"]
    elif name=="Under":ids=["Step"]
    elif name=="Dress":ids=["Breath"]
    elif name=="Laptop":ids=["Laptop"]
    elif name.startswith("Type"):ids=["Laptop","Arm"+name[-1]]
    elif name.startswith("ArmUp"):ids=["Arm"+("L" if side==1 else "R"),"Breath"]
    elif name.startswith("ArmFore"):ids=["Arm"+("L" if side==1 else "R"),"Fore"+("L" if side==1 else "R"),"Breath"]
    elif name.startswith("ArmHand"):ids=["Arm"+("L" if side==1 else "R"),"Fore"+("L" if side==1 else "R"),"Wrist"+("L" if side==1 else "R"),"Breath"]

    elif name.startswith("Clasp"):ids=["Salute","Breath"]
    elif name in ("PalmL","SleeveL","HeartR"):ids=["Salute","Fan","Breath"]
    elif name=="EyeIris":ids=["GazeX","GazeY","AngleZ","AngleX","AngleY","Breath"]
    else:
        ids=["AngleZ","AngleX","AngleY","Breath"]
        if name.startswith(("Lid","Half")):ids+=["Eye"+name[-1]+"Open"]
        if name=="Speak":ids+=["MouthOpenY"]
        if name=="Curl":ids+=["HairSwing"]
        if name=="Grin":ids+=["Smile"]
    if name.startswith("Arm"):ids+=["Salute"]
    seated_hide=name.startswith(("Arm","Boot","Skirt")) or name in ("Under","Dress","Tail")
    if seated_hide:ids+=["Laptop"]
    def form(cell):
        p={n:rig.params[params[n]].keys[j] for n,j in zip(ids,cell)}
        z=rect.copy()
        def turn(cx,cy,angle):
            m=math.radians(angle)
            c,s=math.cos(m),math.sin(m)
            z[:]=(z-[cx,cy])@np.array([[c,s],[-s,c]])+[cx,cy]
        alpha=1.-p["Laptop"] if seated_hide else 1.
        hair=p.get("HairSwing",0)
        lift=p.get("Breath",0)
        q=p.get("Salute",0)
        blend=max(0.,min(1.,(abs(q)-.7)/.24))
        fan=p.get("Fan",0.)
        if name.startswith("ArmUp") or name.startswith("ArmFore") or name.startswith("ArmHand"):
            suf="L" if side==1 else "R"
            a=p["Arm"+suf]
            u=side*((96 if a>=0 else 39)*a+(12 if side==1 else 4)*max(q,0)+4*min(q,0))
            S=(95-7*side,110.)
            E0=(95-14.5*side,122.)
            W0=(95-22*side,135.)
            turn(S[0],S[1],u)
            Ep=point_turn(E0,S[0],S[1],u)
            if name.startswith("ArmFore") or name.startswith("ArmHand"):
                fa=side*52*p["Fore"+suf]+((132 if side==1 else 162)*q if q>0 else 157*side*q)
                turn(Ep[0],Ep[1],fa)
                if name.startswith("ArmHand"):
                    W1=point_turn(W0,S[0],S[1],u)
                    Wp=point_turn(W1,Ep[0],Ep[1],fa)
                    turn(Wp[0],Wp[1],side*34*p["Wrist"+suf])
            z[:,1]-=1.1*lift
            opacity.append(alpha*(1. if name.startswith("ArmUp") else 1.-blend))
            return (z-[96,104])*[.01,-.01]
        if name in ("PalmL","SleeveL","HeartR"):
            alpha=blend if q>0 else 0.
            if name=="HeartR":
                turn(114,129,-110*(1-q)-1.8*fan)
            else:
                if name=="PalmL":turn(74,110,17*fan)
                turn(76,124,-102*(1-q)+12*fan)
            z[:,1]-=1.1*lift
        elif name.startswith("Clasp"):
            alpha=blend if q<0 else 0.
            turn(80 if side==1 else 116,126,side*(1+q)*127)
            z+=(-2.,3.-1.1*lift)
        elif name=="Mantle":z[:,1]-=.6*lift
        elif name=="Tail":turn(70,161,19*p["Tail"])
        elif name.startswith("Hair"):
            turn(99,86,-4*hair)
            z[:,0]+=p["AngleX"]*.054
            z[:,1]-=.68*lift
        elif name.startswith("Wing"):
            turn(96-18*side,119,side*(12*p["Wing"]))
            z[:,1]-=1.13*lift
        elif name.startswith("Boot"):
            step=side*p["Step"]
            turn(97-11*side,159,(16 if step>0 else 8)*step)
            z[:,1]-=max(0,step)*5.8
        elif name.startswith("Skirt"):turn(100,137,-hair*3.1+p["Step"]*2.1)
        elif name=="Under":turn(98,140,1.2*p["Step"])
        elif name=="Dress":z[:,1]-=lift*1.22*(186-z[:,1])/76
        elif name=="Laptop" or name.startswith("Type"):
            if name.startswith("Type"):
                press=max(-1.,min(1.,(p["Arm"+name[-1]]+.72)*4.8))
                z[:,1]+=press*.87
            alpha=p["Laptop"]
            z[:,1]+=2*(1-alpha)
        else:
            if name.startswith(("Lid","Half")):
                eye=p["Eye"+name[-1]+"Open"]
                alpha=float(eye<=.58 if name.startswith("Half") else eye<=.16)
            if name=="Grin":alpha=p["Smile"]
            if name=="Speak":
                alpha=p["MouthOpenY"]
                z[:,1]=98.5+(z[:,1]-98.5)*(.41+.86*alpha)
            if name=="Curl":turn(92,37,15*hair)
            if name=="EyeIris":
                z[:,0]+=p["GazeX"]*1.42
                z[:,1]-=p["GazeY"]*.62
            z[:,0]+=p["AngleX"]*.077
            z[:,1]-=p["AngleY"]*.085+.78*lift
            turn(96,103,p["AngleZ"]*.32)
        opacity.append(float(alpha))
        return (z-[96,104])*[.01,-.01]
    part=rig.add_part("Part"+name)
    rig.add_mesh(ArtMeshSpec("ArtMesh"+name,mesh,part,draw_order=300+idx,bound_params=[params[n] for n in ids],deform=form))

layers=(folder/"layers.txt").read_text().splitlines()
for idx,row in enumerate(layers):piece(idx,row)
m=rig.build()
assert len(opacity)==len(m.sections["art_mesh_key_src.opacity"])
m.sections["art_mesh_key_src.opacity"]=opacity
m.sections["art_mesh_src.drawable_flag"]=[4]*len(rig.meshes)
m.to_file(folder/"Lilac.moc3")
def save(name,obj):
    (folder/name).write_text(json.dumps(obj,ensure_ascii=False,indent=2),encoding="utf8")
save("Lilac.model3.json",{"Version":3,"FileReferences":{"Moc":"Lilac.moc3","Textures":["Lilac.png"],"DisplayInfo":"Lilac.cdi3.json","Motions":{"Idle":[{"File":"Idle.motion3.json"}],"Wave":[{"File":"Wave.motion3.json"}]}},"Groups":[{"Target":"Parameter","Name":"EyeBlink","Ids":["ParamEyeLOpen","ParamEyeROpen"]},{"Target":"Parameter","Name":"LipSync","Ids":["ParamMouthOpenY"]}]})
save("Lilac.cdi3.json",{"Version":3,"Parameters":[{"Id":p.pid,"GroupId":"","Name":p.pid[5:]} for p in rig.params],"ParameterGroups":[],"Parts":[{"Id":p.name,"Name":p.name[4:]} for p in rig.parts]})
for wave in (False,True):
    curves=[]
    def ramp(t):
        t=max(0.,min(t,1.))
        return t*t*(3-2*t)
    def hold(t,start,end,fade):
        return ramp((t-start)/fade)*ramp((end-t)/fade)
    def eyes(t):return 1-hold(t,.61,1.77,.12) if wave else min(1.,abs(t-2)*9)
    for name,fn in {"Breath":lambda t:.5-.5*math.cos(t*math.pi/2),"Wing":lambda t:.24*math.sin(math.pi*t),"Tail":lambda t:.63*math.sin(t*math.pi/2),"HairSwing":lambda t:.38*math.sin(t*math.pi),"AngleZ":lambda t:4*math.sin(t*math.pi/2),"EyeLOpen":eyes,"EyeROpen":eyes,"Salute":lambda t:hold(t,.32,2.10,.41) if wave else 0,"Smile":lambda t:hold(t,.56,1.83,.14) if wave else 0,"Fan":lambda t:math.sin(5*math.pi*(t-.69))*hold(t,.66,1.7,.15) if wave else 0}.items():
        seg=[0,fn(0)]
        for j in range(1,121):seg+=[0,j/30,round(fn(j/30),5)]
        curves.append({"Target":"Parameter","Id":"Param"+name,"Segments":seg})
    save(("Wave" if wave else "Idle")+".motion3.json",{"Version":3,"Meta":{"Duration":4.0,"Fps":30.,"Loop":not wave,"AreBeziersRestricted":True,"CurveCount":len(curves),"TotalSegmentCount":len(curves)*120,"TotalPointCount":len(curves)*121,"UserDataCount":0,"TotalUserDataSize":0},"Curves":curves})
print(len(rig.meshes),"meshes",len(rig.params),"params",len(opacity),"keyforms")
