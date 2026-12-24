import numpy as np
# (x, z) of every joint, read off the front view; the depth is the middle of the body there
J={'girl':dict(Hips=(.06,.98),Spine=(.075,1.08),Chest=(.07,1.2),Neck=(.055,1.375),Head=(.045,1.44),UpperArm_R=(-.095,1.32),LowerArm_R=(-.145,1.12),Hand_R=(-.195,.925),UpperArm_L=(.175,1.32),LowerArm_L=(.225,1.11),Hand_L=(.285,.925),UpperLeg_R=(-.025,.95),LowerLeg_R=(-.08,.54),Foot_R=(-.18,.13),UpperLeg_L=(.14,.95),LowerLeg_L=(.165,.54),Foot_L=(.205,.13)),
'raven':dict(Hips=(.045,1.0),Spine=(.05,1.1),Chest=(.05,1.24),Neck=(.045,1.46),Head=(.04,1.53),UpperArm_R=(-.19,1.38),LowerArm_R=(-.275,1.13),Hand_R=(-.09,1.045),UpperArm_L=(.245,1.38),LowerArm_L=(.29,1.13),Hand_L=(.24,.95),UpperLeg_R=(-.05,.93),LowerLeg_R=(-.105,.54),Foot_R=(-.17,.14),UpperLeg_L=(.14,.93),LowerLeg_L=(.175,.54),Foot_L=(.19,.14)),
'volt':dict(Hips=(.04,.95),Spine=(.04,1.04),Chest=(.04,1.18),Neck=(.045,1.36),Head=(.04,1.43),UpperArm_R=(-.15,1.33),LowerArm_R=(-.275,1.12),Hand_R=(-.255,1.345),UpperArm_L=(.215,1.32),LowerArm_L=(.265,1.08),Hand_L=(.305,.81),UpperLeg_R=(-.06,.9),LowerLeg_R=(-.15,.54),Foot_R=(-.24,.16),UpperLeg_L=(.125,.9),LowerLeg_L=(.19,.54),Foot_L=(.22,.16))}
if __name__=='__main__':
    for n in J:
        p=np.load(n+'_low.npz')['p']; q=np.stack([p[:,0],-p[:,2],p[:,1]],1)
        for k,(x,z) in J[n].items():
            m=(abs(q[:,0]-x)<.018)&(abs(q[:,2]-z)<.018); y=np.sort(q[m,1]); g=np.split(y,np.where(np.diff(y)>.02)[0]+1); print(n,k,[(round(float(a[0]),3),round(float(a[-1]),3),len(a)) for a in g if len(a)])
Y={'girl':dict(Hips=.085,Spine=.065,Chest=.085,Neck=.14,Head=.125,UpperArm_R=.095,LowerArm_R=.062,Hand_R=.018,UpperArm_L=.18,LowerArm_L=.19,Hand_L=.163,UpperLeg_R=.055,LowerLeg_R=.01,Foot_R=-.02,UpperLeg_L=.11,LowerLeg_L=.165,Foot_L=.215),
'raven':dict(Hips=.13,Spine=.12,Chest=.12,Neck=.16,Head=.135,UpperArm_R=.13,LowerArm_R=.08,Hand_R=-.02,UpperArm_L=.21,LowerArm_L=.18,Hand_L=-.03,UpperLeg_R=.11,LowerLeg_R=.035,Foot_R=.05,UpperLeg_L=.15,LowerLeg_L=.155,Foot_L=.245),
'volt':dict(Hips=.045,Spine=.04,Chest=.08,Neck=.11,Head=.08,UpperArm_R=.06,LowerArm_R=-.075,Hand_R=-.215,UpperArm_L=.15,LowerArm_L=.15,Hand_L=.03,UpperLeg_R=.03,LowerLeg_R=-.01,Foot_R=-.01,UpperLeg_L=.06,LowerLeg_L=.055,Foot_L=.06)}
TREE=dict(Root=None,Hips='Root',Spine='Hips',Chest='Spine',Neck='Chest',Head='Neck',**{f'{a}_{s}':(b if b in('Chest','Hips') else f'{b}_{s}') for s in 'LR' for a,b in (('Clavicle','Chest'),('UpperArm','Clavicle'),('LowerArm','UpperArm'),('Hand','LowerArm'),('UpperLeg','Hips'),('LowerLeg','UpperLeg'),('Foot','LowerLeg'))})
def where(n):
    P={k:np.array([x,Y[n][k],z]) for k,(x,z) in J[n].items()}; P['Root']=np.zeros(3); c=P['Chest']
    for s in 'LR': P['Clavicle_'+s]=np.array([.72*P['Neck'][0]+.28*P['UpperArm_'+s][0],.7*P['Neck'][1]+.3*P['UpperArm_'+s][1],P['UpperArm_'+s][2]+.01])
    return P
END={'girl':dict(Head=(.045,.12,1.66),Hand_R=(-.19,-.02,.80),Hand_L=(.3,.14,.75),Foot_R=(-.19,-.17,.03),Foot_L=(.215,.07,.03)),'raven':dict(Head=(.04,.12,1.72),Hand_R=(0.03,-.08,1.0),Hand_L=(.19,-.1,.86),Foot_R=(-.2,-.12,.03),Foot_L=(.23,.1,.03)),'volt':dict(Head=(.04,.05,1.7),Hand_R=(-.235,-.23,1.44),Hand_L=(.28,-.02,.71),Foot_R=(-.27,-.18,.03),Foot_L=(.25,-.1,.03))}
KID=dict(Hips='Spine',Spine='Chest',Chest='Neck',Neck='Head',Clavicle_L='UpperArm_L',Clavicle_R='UpperArm_R',UpperArm_L='LowerArm_L',UpperArm_R='LowerArm_R',LowerArm_L='Hand_L',LowerArm_R='Hand_R',UpperLeg_L='LowerLeg_L',UpperLeg_R='LowerLeg_R',LowerLeg_L='Foot_L',LowerLeg_R='Foot_R')
