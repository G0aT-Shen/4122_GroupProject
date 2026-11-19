"""Shared rest-shape correction, in native sprite pixels, for mesh and rig."""
from mathutils import Vector,Quaternion
from mathutils.kdtree import KDTree

def shape_smooth(x):
    x=max(0.,min(1.,x));return x*x*(3.-2.*x)

def configure_rest_shape(data):
    global REST_ARMS
    kd=KDTree(len(data['original']))
    for i,v in enumerate(data['original']):kd.insert(v,i)
    kd.balance()
    def fitted(p):
        near=kd.find_n(p,10);den=sum(1/(d*d+4) for co,i,d in near)
        return Vector(p)+sum((Vector(data['displacement'][i])/(d*d+4) for co,i,d in near),Vector())/den
    REST_ARMS={}
    for side,s in [('R',1),('L',-1)]:
        el=fitted((s*33,-1,42.5));wr=fitted((s*29,-22.5,24.5));old=wr-el;delta=Vector((0,10,-2));new=old+delta
        REST_ARMS[side]=(el,old,new,delta,old.normalized().rotation_difference(new.normalized()))

def correct_rest_shape(point):
    point=Vector(point);x,y,z=point
    crown=shape_smooth((-y+3)/10)*shape_smooth((z-66)/12)
    point.x*=1-.4*crown
    x=point.x
    el,old,new,delta,q=REST_ARMS['R' if x>=0 else 'L']
    t=(point-el).dot(old)/old.length_squared
    if t<=0:return tuple(point)
    outer=shape_smooth((abs(x)-16)/7)*shape_smooth((16-y)/8)
    hand=shape_smooth((abs(x)-12)/4)*shape_smooth((-y-3)/6)*shape_smooth((30-z)/8)
    influence=max(outer,hand)
    if t>=1:target=point+delta
    else:
        radial=point-(el+old*t)
        fore=el+new*t+q@radial
        target=point.lerp(fore,shape_smooth(t/.25))
        target=target.lerp(point+delta,shape_smooth((t-.75)/.25))
    return tuple(point.lerp(target,influence))
