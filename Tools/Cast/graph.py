"""Writes Assets/ZB/Shaders/Cast/ZBCast.shadergraph: an HDRP Lit graph (subsurface) whose whole surface is one function in ZBCast.hlsl."""
import json, os, hashlib, uuid
H = os.path.dirname(os.path.abspath(__file__)); D = H + '/../../Assets/ZB/Shaders/Cast/'; os.makedirs(D, exist_ok=True)
HL = '5cba5ca57c4570000000000000000001'
if not os.path.exists(D + 'ZBCast.hlsl.meta'): open(D + 'ZBCast.hlsl.meta', 'w').write('fileFormatVersion: 2\nguid: %s\nShaderIncludeImporter:\n  externalObjects: {}\n' % HL)
O = []; n = [0]; SG = 'UnityEditor.ShaderGraph.'; HD = 'UnityEditor.Rendering.HighDefinition.ShaderGraph.'
def oid(): n[0] += 1; return hashlib.md5(b'zbcast%d' % n[0]).hexdigest()
def obj(t, ver=0, **k): o = dict(m_SGVersion=ver, m_Type=t, m_ObjectId=oid(), **k); O.append(o); return o
def slot(kind, id, name, out, **k):
    t = {'v1': 'Vector1', 'v2': 'Vector2', 'v3': 'Vector3', 'v4': 'Vector4', 'b': 'Boolean', 'ta': 'Texture2DArrayInput' if not out else 'Texture2DArray', 'pos': 'Position', 'nor': 'Normal', 'tan': 'Tangent', 'rgb': 'ColorRGB'}[kind]
    o = dict(m_Id=id, m_DisplayName=name, m_SlotType=1 if out else 0, m_Hidden=False, m_ShaderOutputName=name, m_StageCapability=3)
    if kind == 'v1': o.update(m_Value=0., m_DefaultValue=0., m_Labels=[], m_LiteralMode=False)
    elif kind in ('v2', 'v3', 'v4', 'pos', 'nor', 'tan', 'rgb'):
        z = {a: 0. for a in 'xyzw'[:4 if kind == 'v4' else 2 if kind == 'v2' else 3]}; o.update(m_Value=z, m_DefaultValue=dict(z), m_Labels=[])
        if kind in ('pos', 'nor', 'tan'): o['m_Space'] = 0
        if kind == 'rgb': o.update(m_ColorMode=0, m_DefaultColor=dict(r=.5, g=.5, b=.5, a=1.))
    elif kind == 'b': o.update(m_Value=False, m_DefaultValue=False)
    elif kind == 'ta': o['m_BareResource'] = False; (not out) and o.update(m_TextureArray=dict(m_SerializedTexture='', m_Guid=''))
    o.update(k); return obj(SG + t + 'MaterialSlot', **o)
nodes = []
def node(t, name, slots, x, y, ver=0, **k):
    o = obj(t if '.' in t else SG + t, ver, m_Group=dict(m_Id=''), m_Name=name, m_DrawState=dict(m_Expanded=True, m_Position=dict(serializedVersion='2', x=float(x), y=float(y), width=200., height=100.)), m_Slots=[dict(m_Id=s['m_ObjectId']) for s in slots],
            synonyms=[], m_Precision=0, m_PreviewExpanded=False, m_DismissedVersion=0, m_PreviewMode=0, m_CustomColors=dict(m_SerializableColors=[]), **k); nodes.append(o); return o
edges = []
def link(a, ai, b, bi): edges.append(dict(m_OutputSlot=dict(m_Node=dict(m_Id=a['m_ObjectId']), m_SlotId=ai), m_InputSlot=dict(m_Node=dict(m_Id=b['m_ObjectId']), m_SlotId=bi)))
props = []
def prop(kind, ref, val=0., **k):
    c = dict(m_Guid=dict(m_GuidSerialized=str(uuid.UUID(oid()))), m_Name=ref[1:], m_DefaultRefNameVersion=1, m_RefNameGeneratedByDisplayName=ref[1:], m_DefaultReferenceName=ref, m_OverrideReferenceName=ref, m_GeneratePropertyBlock=True, m_UseCustomSlotLabel=False, m_CustomSlotLabel='',
             m_DismissedVersion=0, m_Precision=0, overrideHLSLDeclaration=False, hlslDeclarationOverride=0, m_Hidden=False)
    if kind == 'f': o = obj(SG + 'Internal.Vector1ShaderProperty', 1, **c, m_Value=val, m_FloatType=0, m_RangeValues=dict(x=0., y=1.))
    else: o = obj(SG + 'Internal.Texture2DArrayShaderProperty', 0, **c, m_Value=dict(m_SerializedTexture='', m_Guid=''), isMainTexture=False, useTilingAndOffset=False, m_Modifiable=True)
    props.append(o); return node('PropertyNode', 'Property', [slot('v1' if kind == 'f' else 'ta', 0, ref[1:], True)], -900, len(props) * 100, m_Property=dict(m_Id=o['m_ObjectId']))
def vec(t, name, space, y, kind='v3', **k): return node(t, name, [slot(kind, 0, 'Out', True)], -900, y, 1 if t in ('PositionNode', 'NormalVectorNode', 'TangentVectorNode', 'BitangentVectorNode') and t == 'PositionNode' else 0, **({'m_Space': space} if space is not None else {}), **k)
ins = [('POS', 'v3', vec('PositionNode', 'Position', 4, 1500, m_PositionSource=0)), ('NRM', 'v3', vec('NormalVectorNode', 'Normal Vector', 2, 1600)), ('TAN', 'v3', vec('TangentVectorNode', 'Tangent Vector', 2, 1700)), ('BIT', 'v3', vec('BitangentVectorNode', 'Bitangent Vector', 2, 1800))]
for i in range(3): ins.append((f'UV{i}', 'v4', vec('UVNode', 'UV', None, 1900 + 100 * i, 'v4', m_OutputChannel=i)))
ins += [('VC', 'v4', vec('VertexColorNode', 'Vertex Color', None, 2300, 'v4')), ('FACE', 'b', vec('IsFrontFaceNode', 'Is Front Face', None, 2400, 'b'))]
ins += [(r, 'ta', prop('t', '_' + r)) for r in ('Sheet', 'Nrm', 'Msk', 'Det')] + [(r, 'v1', prop('f', '_' + r, v)) for r, v in (('Row', 0.), ('Cards', 0.), ('Piece', 0.))]
outs = [('oAlb', 'v3', 'BaseColor', 'rgb'), ('oN', 'v3', 'NormalWS', 'nor'), ('Metal', 'v1', 'Metallic', 'v1'), ('Smooth', 'v1', 'Smoothness', 'v1'), ('AO', 'v1', 'Occlusion', 'v1'), ('Emis', 'v3', 'Emission', 'rgb'), ('Alp', 'v1', 'Alpha', 'v1'), ('Cut', 'v1', 'AlphaClipThreshold', 'v1'), ('Sss', 'v1', 'SubsurfaceMask', 'v1')]
S = [slot(k, i, nm, False) for i, (nm, k, _) in enumerate(ins)] + [slot(k, len(ins) + i, nm, True) for i, (nm, k, _, _) in enumerate(outs)]
fn = node('CustomFunctionNode', 'CastSurf (Custom Function)', S, -400, 0, 1, m_SourceType=0, m_FunctionName='CastSurf', m_FunctionSource=HL, m_FunctionBody='', m_FunctionSourceUsePragmas=True)
for i, (_, _, nd) in enumerate(ins): link(nd, 0, fn, i)
vb, fb = [], []
for nm, k in (('Position', 'pos'), ('Normal', 'nor'), ('Tangent', 'tan')): vb.append(node('BlockNode', 'VertexDescription.' + nm, [slot(k, 0, nm, False, m_StageCapability=1)], 200, 0, m_SerializedDescriptor='VertexDescription.' + nm))
for i, (nm, _, b, k) in enumerate(outs):
    ex = dict(m_Space=2) if k == 'nor' else dict(m_ColorMode=1) if b == 'Emission' else {}
    q = node('BlockNode', 'SurfaceDescription.' + b, [slot(k, 0, {'NormalWS': 'Normal (World Space)', 'BaseColor': 'Base Color', 'Occlusion': 'Ambient Occlusion', 'Metallic': 'Metallic'}.get(b, b), False, m_StageCapability=2, m_ShaderOutputName=b, **ex)], 200, 300 + 60 * i, m_SerializedDescriptor='SurfaceDescription.' + b); fb.append(q); link(fn, len(ins) + i, q, 0)
SKIN = 'Library/PackageCache'
prof = json.dumps({'diffusionProfileAsset': {'fileID': 11400000, 'guid': open('/tmp/zc/skinguid').read().strip(), 'type': 2}}, indent=4)
s = obj('UnityEditor.Rendering.HighDefinition.DiffusionProfileInputMaterialSlot', m_Id=0, m_DisplayName='Diffusion Profile', m_SlotType=0, m_Hidden=False, m_ShaderOutputName='DiffusionProfileHash', m_StageCapability=2, m_Value=0., m_DefaultValue=0., m_Labels=[], m_DiffusionProfile=dict(selectedEntry=0, popupEntries=[]), m_SerializedDiffusionProfile=prof, m_Version=1)
fb.append(node('BlockNode', 'SurfaceDescription.DiffusionProfileHash', [s], 200, 900, m_SerializedDescriptor='SurfaceDescription.DiffusionProfileHash'))
sub = obj(HD + 'HDLitSubTarget')
dat = [obj(HD + 'HDLitData', m_RayTracing=False, m_MaterialType=1, m_MaterialTypeMask=1, m_RefractionModel=0, m_SSSTransmission=False, m_EnergyConservingSpecular=True, m_ClearCoat=False),
       obj(HD + 'BuiltinData', m_Distortion=False, m_DistortionMode=0, m_DistortionDepthTest=True, m_AddPrecomputedVelocity=False, m_TransparentWritesMotionVec=False, m_DepthOffset=False, m_ConservativeDepthOffset=False, m_TransparencyFog=True, m_AlphaTestShadow=False, m_BackThenFrontRendering=False, m_TransparentDepthPrepass=False, m_TransparentDepthPostpass=False, m_TransparentPerPixelSorting=False, m_SupportLodCrossFade=False),
       obj(HD + 'LightingData', m_NormalDropOffSpace=2, m_BlendPreserveSpecular=True, m_ReceiveDecals=False, m_ReceiveSSR=True, m_ReceiveSSRTransparent=False, m_SpecularAA=True, m_SpecularOcclusionMode=1, m_OverrideBakedGI=False),
       obj(HD + 'SystemData', m_MaterialNeedsUpdateHash=1, m_SurfaceType=0, m_RenderingPass=1, m_BlendMode=0, m_ZTest=4, m_ZWrite=False, m_TransparentCullMode=2, m_OpaqueCullMode=2, m_SortPriority=0, m_AlphaTest=True, m_ExcludeFromTUAndAA=False, m_TransparentDepthPrepass=False, m_TransparentDepthPostpass=False, m_SupportLodCrossFade=True, m_DoubleSidedMode=1, m_DOTSInstancing=False, m_CustomVelocity=False, m_Tessellation=False, m_DebugSymbols=False, m_Version=2)]
tgt = obj(HD + 'HDTarget', m_ActiveSubTarget=dict(m_Id=sub['m_ObjectId']), m_Datas=[dict(m_Id=d['m_ObjectId']) for d in dat], m_CustomEditorGUI='', m_SupportVFX=False, m_SupportLineRendering=False)
cat = obj(SG + 'CategoryData', m_Name='', m_ChildObjectList=[dict(m_Id=p['m_ObjectId']) for p in props])
ref = lambda L: [dict(m_Id=o['m_ObjectId']) for o in L]
g = dict(m_SGVersion=3, m_Type=SG + 'GraphData', m_ObjectId=oid(), m_Properties=ref(props), m_Keywords=[], m_Dropdowns=[], m_CategoryData=ref([cat]), m_Nodes=ref(nodes), m_GroupDatas=[], m_StickyNoteDatas=[], m_Edges=edges,
         m_VertexContext=dict(m_Position=dict(x=600., y=0.), m_Blocks=ref(vb)), m_FragmentContext=dict(m_Position=dict(x=600., y=300.), m_Blocks=ref(fb)), m_PreviewData=dict(serializedMesh=dict(m_SerializedMesh='{"mesh":{"instanceID":0}}', m_Guid=''), preventRotation=False),
         m_Path='ZB', m_GraphPrecision=0, m_PreviewMode=2, m_OutputNode=dict(m_Id=''), m_ActiveTargets=ref([tgt]))
open(D + 'ZBCast.shadergraph', 'w').write('\n\n'.join(json.dumps(o, indent=4) for o in [g] + O)); print('graph', len(O))
