"""Пример готового скина: термосумка с посылкой на кости Chest и накладка на одежду (полосы, лампасы).
Полосы красятся не по развёртке от руки, а по координатам на теле: так они сходятся на швах."""
import bpy, numpy as np
exec(bpy.data.texts["mamalyga.py"].as_string(), globals()); s = bpy.context.scene
begin("courier"); Y,N,W,K,R=0xFFC62E,0x22315F,0xFFFFFF,0xD9A46A,0xE0283C
def box(c,size,h,bev=.02,seg=2,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=c,rotation=rot); o=bpy.context.object; o.scale=size; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); m=o.modifiers.new("b","BEVEL"); m.width=bev; m.segments=seg; m.limit_method="ANGLE"; return paint(o,h)
def tube(pts,r,h,sides=6):
    cu=bpy.data.curves.new("c","CURVE"); cu.dimensions="3D"; cu.bevel_depth=r; cu.bevel_resolution=1; cu.resolution_u=3; sp=cu.splines.new("NURBS"); sp.points.add(len(pts)-1); sp.use_endpoint_u=True; sp.order_u=3
    for q,p in zip(sp.points,pts): q.co=(*p,1)
    o=bpy.data.objects.new("t",cu); s.collection.objects.link(o); dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o); o=bpy.data.objects.new("t",me); s.collection.objects.link(o); return paint(o,h)
y=.275
bag=[box((0,y,.885),(.36,.215,.36),Y,.045,3), box((0,y,1.055),(.375,.23,.05),N,.02), box((0,y+.1115,.885),(.30,.012,.042),W,.004,1), box((0,y+.1115,.80),(.30,.012,.042),W,.004,1)]
bag+=[box((sg*.183,y,.885),(.012,.17,.042),W,.004,1) for sg in (-1,1)]
bag+=[tube([(sg*.115,.17,1.03),(sg*.125,.10,1.085),(sg*.125,0,1.09),(sg*.125,-.10,1.05),(sg*.130,-.165,.95),(sg*.150,-.12,.83),(sg*.165,.02,.78),(sg*.15,.17,.76)],.017,N) for sg in (-1,1)]
bag+=[tube([(-.07,y,1.075),(-.06,y,1.125),(.06,y,1.125),(.07,y,1.075)],.012,N)]
bag=fuse(bag,"bag"); add(bag,"Chest")
par=fuse([box((.075,y+.01,1.12),(.13,.12,.16),K,.008,1,(0.12,.22,.1)), box((.075,y+.01,1.12),(.134,.035,.164),0xF2D9A8,.002,1,(0.12,.22,.1))],"parcel"); add(par,"Chest")
# накладка: светоотражающие полосы на футболке и лампасы на шортах через развёртку
im=picture("courier","cloth"); a=np.zeros((512,512,4),np.float32)
for name,test,col in (("Shirt",lambda c:.735<c[2]<.765,(1,1,1,1)),("Shorts",lambda c:abs(c[0])>.125 and abs(c[1]-.0)<.03,(1,.776,.18,1))):
    me=bpy.data.objects[name].data; uv=me.uv_layers[0].data
    for p in me.polygons:
        u=np.array([uv[i].uv[:] for i in p.loop_indices])*512; P=np.array([me.vertices[i].co[:] for i in p.vertices]); lo=np.floor(u.min(0)).astype(int)-1; hi=np.ceil(u.max(0)).astype(int)+1; A=np.c_[u,np.ones(3)].T
        if abs(np.linalg.det(A))<1e-6: continue
        X,Yy=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1)); q=np.linalg.solve(A,np.stack([X.ravel()+.5,Yy.ravel()+.5,np.ones(X.size)]))
        for k in np.where((q>-.08).all(0))[0]:
            if test(q[:,k]@P): a[np.clip(Yy.ravel()[k],0,511),np.clip(X.ravel()[k],0,511)]=col
im.pixels.foreach_set(a.ravel()); im.pack()
