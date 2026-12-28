# Writes the HDRP Lit shader graphs of the town. Each is a shell round one HLSL function, so the look itself lives in Assets/ZB/Shaders/World/Town.hlsl.
# The graph writer comes from Gloamreach (Tools/mksg.py). Run with any python3, then zb.py build.
import json,hashlib,os
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','ZB','Shaders','World'); GUID='3c5e9a1d7f2b48e0a6d4c8b21f7e5a90'
SG='UnityEditor.ShaderGraph.'; HD='UnityEditor.Rendering.HighDefinition.ShaderGraph.'
class G:
    def __init__(s,name): s.n=name; s.o=[]; s.k=0; s.nodes=[]; s.edges=[]; s.props=[]
    def id(s,h=''): s.k+=1; return hashlib.md5(f'{s.n}{s.k}{h}'.encode()).hexdigest()
    def add(s,t,d,v=0): i=s.id(); s.o.append({'m_SGVersion':v,'m_Type':t,'m_ObjectId':i,**d}); return i
    def slot(s,kind,idx,name,out,stage=3,val=None,**x):
        T={'f':'Vector1MaterialSlot','v2':'Vector2MaterialSlot','v3':'Vector3MaterialSlot','v4':'Vector4MaterialSlot','b':'BooleanMaterialSlot','t':'Texture2DInputMaterialSlot','to':'Texture2DMaterialSlot','c':'ColorRGBMaterialSlot','n':'NormalMaterialSlot','p':'PositionMaterialSlot','tg':'TangentMaterialSlot','uv':'UVMaterialSlot','rgba':'ColorRGBAMaterialSlot'}[kind]
        z={'f':0.0,'b':False,'v2':dict(x=0.0,y=0.0),'v4':dict(x=0.0,y=0.0,z=0.0,w=0.0),'rgba':dict(x=0.0,y=0.0,z=0.0,w=0.0)}.get(kind,dict(x=0.0,y=0.0,z=0.0))
        d={'m_Id':idx,'m_DisplayName':name,'m_SlotType':1 if out else 0,'m_Hidden':False,'m_ShaderOutputName':name.replace(' ',''),'m_StageCapability':stage}
        if kind in('t','to'): d['m_BareResource']=False
        else: d['m_Value']=val if val is not None else z; d['m_DefaultValue']=d['m_Value']
        if kind=='t': d.update({'m_Texture':{'m_SerializedTexture':'','m_Guid':''},'m_DefaultType':0})
        if kind=='c': d.update({'m_ColorMode':0,'m_DefaultColor':dict(r=.5,g=.5,b=.5,a=1.0)})
        if kind in('n','p','tg'): d['m_Space']=x.get('space',0)
        if kind=='uv': d['m_Channel']=x.get('ch',0)
        return s.add(SG+T,d)
    def node(s,t,name,slots,v=0,**x):
        i=s.add(SG+t,{'m_Group':{'m_Id':''},'m_Name':name,'m_DrawState':{'m_Expanded':True,'m_Position':{'serializedVersion':'2','x':-900.0+300*(s.k%5),'y':60.0*s.k,'width':200.0,'height':100.0}},'m_Slots':[{'m_Id':q} for q in slots],'synonyms':[],'m_Precision':0,'m_PreviewExpanded':False,'m_DismissedVersion':0,'m_PreviewMode':0,'m_CustomColors':{'m_SerializableColors':[]},**x},v)
        s.nodes.append(i); return i
    def edge(s,a,sa,b,sb): s.edges.append({'m_OutputSlot':{'m_Node':{'m_Id':a},'m_SlotId':sa},'m_InputSlot':{'m_Node':{'m_Id':b},'m_SlotId':sb}})
    def prop(s,kind,ref,val=None,rng=None):
        h=hashlib.md5((s.n+ref).encode()).hexdigest(); guid=f'{h[:8]}-{h[8:12]}-{h[12:16]}-{h[16:20]}-{h[20:]}'
        b={'m_Guid':{'m_GuidSerialized':guid},'m_Name':ref[1:],'m_DefaultRefNameVersion':1,'m_RefNameGeneratedByDisplayName':ref[1:],'m_DefaultReferenceName':ref,'m_OverrideReferenceName':ref,'m_GeneratePropertyBlock':True,'m_UseCustomSlotLabel':False,'m_CustomSlotLabel':'','m_DismissedVersion':0,'m_Precision':0,'overrideHLSLDeclaration':False,'hlslDeclarationOverride':0,'m_Hidden':False}
        if kind=='t': b.update({'m_Value':{'m_SerializedTexture':'','m_Guid':''},'isMainTexture':False,'useTilingAndOffset':False,'m_Modifiable':True,'m_DefaultType':val or 0}); i=s.add(SG+'Internal.Texture2DShaderProperty',b)
        if kind=='f': b.update({'m_Value':val or 0.0,'m_FloatType':1 if rng else 0,'m_RangeValues':dict(x=float(rng[0]),y=float(rng[1])) if rng else dict(x=0.0,y=1.0)}); i=s.add(SG+'Internal.Vector1ShaderProperty',b,1)
        if kind=='v4': b.update({'m_Value':dict(r=val[0],g=val[1],b=val[2],a=val[3]),'isMainColor':False,'m_ColorMode':1}); i=s.add(SG+'Internal.ColorShaderProperty',b,3)
        s.props.append(i); sl=s.slot({'t':'to','f':'f','v4':'v4'}[kind],0,ref[1:],True)
        n=s.node('PropertyNode','Property',[sl]); s.o[-1]['m_Property']={'m_Id':i}; return n,{'t':'t','f':'f','v4':'v4'}[kind]
    def src(s,k):
        if k=='pos': return s.node('PositionNode','Position',[s.slot('v3',0,'Out',True)],1,m_Space=4,m_PositionSource=0),'v3'
        if k=='opos': return s.node('PositionNode','Position',[s.slot('v3',0,'Out',True)],1,m_Space=0,m_PositionSource=0),'v3'
        if k=='nrm': return s.node('NormalVectorNode','Normal Vector',[s.slot('v3',0,'Out',True)],m_Space=2),'v3'
        if k=='onrm': return s.node('NormalVectorNode','Normal Vector',[s.slot('v3',0,'Out',True)],m_Space=0),'v3'
        if k=='tan': return s.node('TangentVectorNode','Tangent Vector',[s.slot('v3',0,'Out',True)],m_Space=2),'v3'
        if k=='bit': return s.node('BitangentVectorNode','Bitangent Vector',[s.slot('v3',0,'Out',True)],m_Space=2),'v3'
        if k in('uv','uv1'): return s.node('UVNode','UV',[s.slot('v4',0,'Out',True)],m_OutputChannel=1 if k=='uv1' else 0),'v4'
        if k=='vc': return s.node('VertexColorNode','Vertex Color',[s.slot('v4',0,'Out',True)]),'v4'
        if k=='ff': return s.node('IsFrontFaceNode','Is Front Face',[s.slot('b',0,'Out',True,2)]),'b'
    def func(s,fn,ins,outs):
        sl=[s.slot(k,i,n,False) for i,(n,k,_) in enumerate(ins)]; m=len(ins); sl+=[s.slot(k,m+i,n,True) for i,(n,k) in enumerate(outs)]
        f=s.node('CustomFunctionNode',f'{fn} (Custom Function)',sl,1,m_SourceType=0,m_FunctionName=fn,m_FunctionSource=GUID,m_FunctionBody='')
        for i,(_,_,n) in enumerate(ins): s.edge(n,0,f,i)
        return f,{n:m+i for i,(n,_) in enumerate(outs)}
    def block(s,desc,kind,disp,val=None,space=0):
        st=1 if desc.startswith('Vertex') else 2; sl=s.slot(kind,0,disp,False,st,val,space=space); s.o[-1]['m_ShaderOutputName']=desc.split('.')[1]
        return s.node('BlockNode',desc,[sl],m_SerializedDescriptor=desc)
def build(name,props,ins,fn,vins=None,vfn=None,alpha=False,double=False,fade=False,tess=False,mat=(1,2),path='ZB',sss=False):
    g=G(name); P={r:g.prop(k,r,*a) for k,r,*a in props}; srcs={}
    def I(lst):
        r=[]
        for k in lst:
            if k in P: n,kd=P[k]; r.append((k[1:],kd,n))
            else:
                if k not in srcs: srcs[k]=g.src(k)
                n,kd=srcs[k]; r.append((k.upper(),kd,n))
        return r
    outs=[('Alb','v3'),('Nrm','v3'),('Metal','f'),('Smooth','f'),('AO','f'),('Emis','v3')]+([('Alp','f')] if alpha else [])+([('Trans','f')] if mat[0]!=1 else [])
    f,oi=g.func(fn,I(ins),outs); vb=[]; fb=[]
    def con(desc,kind,disp,out,val=None,space=0,**k): b=g.block(desc,kind,disp,val,space); (fb if desc.startswith('Surf') else vb).append(b); out is not None and g.edge(out[0],out[1],b,0); return b
    vp=vn=None
    if vfn:
        srcs={}; vf,vo=g.func(vfn,I(vins),([('TFac','f'),('TDis','v3')] if tess else [('OPos','v3'),('ONrm','v3')]))
        if not tess: vp=(vf,vo['OPos']); vn=(vf,vo['ONrm'])
    con('VertexDescription.Position','p','Position',vp); con('VertexDescription.Normal','n','Normal',vn); con('VertexDescription.Tangent','tg','Tangent',None)
    if tess: con('VertexDescription.TessellationFactor','f','Tessellation Factor',(vf,vo['TFac']),1.0); con('VertexDescription.TessellationDisplacement','v3','Tessellation Displacement',(vf,vo['TDis']))
    con('SurfaceDescription.BaseColor','c','Base Color',(f,oi['Alb'])); con('SurfaceDescription.NormalWS','n','Normal (World Space)',(f,oi['Nrm']),space=2); con('SurfaceDescription.Metallic','f','Metallic',(f,oi['Metal'])); con('SurfaceDescription.Smoothness','f','Smoothness',(f,oi['Smooth'])); con('SurfaceDescription.Occlusion','f','Ambient Occlusion',(f,oi['AO'])); con('SurfaceDescription.Emission','c','Emission',(f,oi['Emis'])); g.o[[x['m_ObjectId'] for x in g.o].index(g.o[-1]['m_Slots'][0]['m_Id'])]['m_ColorMode']=1
    if alpha: con('SurfaceDescription.Alpha','f','Alpha',(f,oi['Alp']),1.0); con('SurfaceDescription.AlphaClipThreshold','f','Alpha Clip Threshold',None,.4)
    if mat[0]!=1:
        sl=g.add('UnityEditor.Rendering.HighDefinition.DiffusionProfileInputMaterialSlot',{'m_Id':0,'m_DisplayName':'Diffusion Profile','m_SlotType':0,'m_Hidden':False,'m_ShaderOutputName':'DiffusionProfileHash','m_StageCapability':2,'m_Value':0.0,'m_DefaultValue':0.0,'m_Labels':[],'m_DiffusionProfile':{'selectedEntry':0,'popupEntries':[]},'m_SerializedDiffusionProfile':json.dumps({"diffusionProfileAsset":{"fileID":11400000,"guid":DP,"type":2}}),'m_Version':0})
        fb.append(g.node('BlockNode','SurfaceDescription.DiffusionProfileHash',[sl],m_SerializedDescriptor='SurfaceDescription.DiffusionProfileHash'))
        con('SurfaceDescription.Thickness','f','Thickness',(f,oi['Trans']),1.0)
        if mat[0]==0: con('SurfaceDescription.SubsurfaceMask','f','Subsurface Mask',None,1.0)
    lit=g.add(HD+'HDLitData',{'m_RayTracing':False,'m_MaterialType':mat[0],'m_MaterialTypeMask':mat[1],'m_RefractionModel':0,'m_SSSTransmission':True,'m_EnergyConservingSpecular':True,'m_ClearCoat':False})
    bi=g.add(HD+'BuiltinData',{'m_Distortion':False,'m_DistortionMode':0,'m_DistortionDepthTest':True,'m_AddPrecomputedVelocity':False,'m_TransparentWritesMotionVec':False,'m_DepthOffset':False,'m_ConservativeDepthOffset':False,'m_TransparencyFog':True,'m_AlphaTestShadow':False,'m_BackThenFrontRendering':False,'m_TransparentDepthPrepass':False,'m_TransparentDepthPostpass':False,'m_TransparentPerPixelSorting':False,'m_SupportLodCrossFade':False})
    li=g.add(HD+'LightingData',{'m_NormalDropOffSpace':2,'m_BlendPreserveSpecular':True,'m_ReceiveDecals':True,'m_ReceiveSSR':not double,'m_ReceiveSSRTransparent':False,'m_SpecularAA':False,'m_SpecularOcclusionMode':1,'m_OverrideBakedGI':False})
    sy=g.add(HD+'SystemData',{'m_MaterialNeedsUpdateHash':1 if alpha else 0,'m_SurfaceType':0,'m_RenderingPass':1,'m_BlendMode':0,'m_ZTest':4,'m_ZWrite':False,'m_TransparentCullMode':2,'m_OpaqueCullMode':2,'m_SortPriority':0,'m_AlphaTest':alpha,'m_ExcludeFromTUAndAA':False,'m_TransparentDepthPrepass':False,'m_TransparentDepthPostpass':False,'m_SupportLodCrossFade':fade,'m_DoubleSidedMode':1 if double else 0,'m_DOTSInstancing':True,'m_CustomVelocity':False,'m_Tessellation':tess,'m_TessellationMode':0,'m_TessellationFactorMinDistance':18.0,'m_TessellationFactorMaxDistance':34.0,'m_TessellationFactorTriangleSize':0.0,'m_TessellationShapeFactor':0.0,'m_TessellationBackFaceCullEpsilon':-0.4,'m_TessellationMaxDisplacement':0.5,'m_DebugSymbols':False,'m_Version':2})
    su=g.add(HD+'HDLitSubTarget',{}); tg=g.add(HD+'HDTarget',{'m_ActiveSubTarget':{'m_Id':su},'m_Datas':[{'m_Id':q} for q in(lit,bi,li,sy)],'m_CustomEditorGUI':'','m_SupportVFX':False,'m_SupportLineRendering':False})
    cat=g.add(SG+'CategoryData',{'m_Name':'','m_ChildObjectList':[{'m_Id':p} for p in g.props]})
    R=lambda l:[{'m_Id':q} for q in l]
    root={'m_SGVersion':3,'m_Type':SG+'GraphData','m_ObjectId':g.id('root'),'m_Properties':R(g.props),'m_Keywords':[],'m_Dropdowns':[],'m_CategoryData':[{'m_Id':cat}],'m_Nodes':R(g.nodes),'m_GroupDatas':[],'m_StickyNoteDatas':[],'m_Edges':g.edges,'m_VertexContext':{'m_Position':dict(x=600.0,y=0.0),'m_Blocks':R(vb)},'m_FragmentContext':{'m_Position':dict(x=600.0,y=300.0),'m_Blocks':R(fb)},'m_PreviewData':{'serializedMesh':{'m_SerializedMesh':'{"mesh":{"instanceID":0}}','m_Guid':''},'preventRotation':False},'m_Path':path,'m_GraphPrecision':0,'m_PreviewMode':2,'m_OutputNode':{'m_Id':''},'m_ActiveTargets':[{'m_Id':tg}]}
    open(f'{OUT}/{name}.shadergraph','w').write('\n\n'.join(json.dumps(x,indent=4) for x in [root]+g.o)+'\n')
import glob, re
DP = ''
for f in glob.glob(os.path.join(OUT, '../../../../Library/PackageCache/com.unity.render-pipelines.high-definition@*/Runtime/RenderPipelineResources/*Foliage*.asset.meta')): DP = re.search(r'guid: (\w+)', open(f).read()).group(1)
print('foliage profile', DP)
open(f'{OUT}/Town.hlsl.meta', 'w').write(f'fileFormatVersion: 2\nguid: {GUID}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
MAPS = [('t', '_Alb'), ('t', '_Nor', 3), ('t', '_Msk'), ('v4', '_Tint', (1., 1., 1., 1.))]
build('ZBTown', MAPS + [('f', '_Tile', 1.), ('f', '_Tri', 0., (0, 1)), ('f', '_NStr', 1.), ('f', '_Kind', 0.), ('v4', '_Glow', (0., 0., 0., 0.)), ('v4', '_Wear', (0., 0., .5, 0.)), ('v4', '_Smo', (0., 1., 1., 0.))],
      ['pos', 'nrm', 'tan', 'bit', 'uv', 'uv1', 'vc', 'opos', '_Alb', '_Nor', '_Msk', '_Tint', '_Tile', '_Tri', '_NStr', '_Kind', '_Glow', '_Wear', '_Smo'], 'SurfTown', alpha=True)
build('ZBGlass', [('t', '_Alb'), ('v4', '_Tint', (1., 1., 1., 1.)), ('v4', '_Room', (.2, 3.5, 0., 0.))], ['pos', 'nrm', 'tan', 'bit', 'uv', 'opos', '_Alb', '_Tint', '_Room'], 'SurfGlass', alpha=True)
build('ZBLeaf', MAPS + [('f', '_Cut', .42), ('f', '_Sway', 1.)], ['pos', 'nrm', 'tan', 'bit', 'uv', 'vc', 'opos', '_Alb', '_Nor', '_Msk', '_Tint', '_Cut'], 'SurfLeaf', ['opos', 'onrm', '_Sway'], 'VertLeaf', alpha=True, double=True, mat=(5, 32))
build('ZBGround', MAPS + [('f', '_Tile', 1.), ('f', '_Kind', 0.), ('f', '_NStr', 1.), ('v4', '_Smo', (0., .6, 1., 0.))], ['pos', 'nrm', 'uv', '_Alb', '_Nor', '_Msk', '_Tint', '_Tile', '_Kind', '_NStr', '_Smo'], 'SurfGround', alpha=True)
