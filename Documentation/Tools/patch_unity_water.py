#!/usr/bin/env python3
"""Copies Unity's Production Ready stream-water graphs (Shader Graph package sample, Unity Companion License) into
Assets/CozyQuest/Imported/UnityWater and patches them for CozyQuest (see that folder's README.md):
  1. the surface's depth from the view-space position (the raw screen position's w is 1 under an orthographic camera);
  2. ripple and foam coordinates from UV1 (metres across, metres upstream), so ribbon meshes that bend flow along;
  3. a foam band sized for this scene (depth / 3 in place of depth / 8).
Run from the project root: python3 Documentation/Tools/patch_unity_water.py  (it overwrites the copies)."""
import copy, glob, json, os, shutil, uuid

def load(path):
    s = open(path).read(); dec = json.JSONDecoder(); i = 0; objs = []
    while i < len(s):
        while i < len(s) and s[i] in ' \n\r\t': i += 1
        if i >= len(s): break
        o, j = dec.raw_decode(s, i); objs.append(o); i = j
    return objs
def save(path, objs):
    with open(path, 'w') as f: f.write('\n\n'.join(json.dumps(o, indent=4) for o in objs) + '\n')
def index(objs): return {o.get('m_ObjectId'): o for o in objs}
def graph(objs): return [o for o in objs if o.get('m_Type', '').endswith('.GraphData')][0]

PKG = glob.glob('Library/PackageCache/com.unity.shadergraph@*/Samples~')[0]
DST = 'Assets/CozyQuest/Imported/UnityWater'
os.makedirs(DST + '/Subgraphs', exist_ok=True); os.makedirs(DST + '/Textures', exist_ok=True)
for f in ['AlphaMerge', 'BranchOnRP', 'ExpandVec2', 'MotionChaos']:
    for ext in ('.shadersubgraph', '.shadersubgraph.meta'):
        shutil.copy(f'{PKG}/Common/Subgraphs/{f}{ext}', f'{DST}/Subgraphs/{f}{ext}')
for src in ['ProductionReady/Environment/Water/foam_detail_tiling.png', 'ProductionReady/Weather/Rain/Textures/puddle_norm.png']:
    for ext in ('', '.meta'):
        shutil.copy(f'{PKG}/{src}{ext}', f'{DST}/Textures/{os.path.basename(src)}{ext}')
new = lambda: uuid.uuid4().hex

def patch(name, foam_depth):
    objs = load(f'{PKG}/ProductionReady/Environment/Water/{name}.shadergraph'); byid = index(objs); g = graph(objs)
    g['m_Path'] = 'CozyQuest/Unity water'
    nodes = [byid[n['m_Id']] for n in g['m_Nodes']]
    def slot_of(node, sid): return next(byid[s['m_Id']] for s in node['m_Slots'] if byid[s['m_Id']]['m_Id'] == sid)
    def clone(node, **fields):
        n = copy.deepcopy(node); n['m_ObjectId'] = new(); n['m_Slots'] = []
        for s in node['m_Slots']:
            sl = copy.deepcopy(byid[s['m_Id']]); sl['m_ObjectId'] = new(); objs.append(sl); byid[sl['m_ObjectId']] = sl
            n['m_Slots'].append({'m_Id': sl['m_ObjectId']})
        n['m_DrawState']['m_Position']['y'] += 160; n.update(fields)
        objs.append(n); byid[n['m_ObjectId']] = n; g['m_Nodes'].append({'m_Id': n['m_ObjectId']}); return n
    edges = g['m_Edges']
    def into(nid, sid): return [e for e in edges if e['m_InputSlot']['m_Node']['m_Id'] == nid and e['m_InputSlot']['m_SlotId'] == sid]
    def outof(nid): return [e for e in edges if e['m_OutputSlot']['m_Node']['m_Id'] == nid]

    # 1. Depth below the surface: scene eye depth + view-space z, in place of scene depth - raw screen w.
    raw = next(n for n in nodes if n['m_Type'].endswith('ScreenPositionNode') and n.get('m_ScreenSpaceType') == 1)
    (e_split,) = outof(raw['m_ObjectId']); split = byid[e_split['m_InputSlot']['m_Node']['m_Id']]
    (e_w,) = [e for e in outof(split['m_ObjectId']) if e['m_OutputSlot']['m_SlotId'] == 4]
    sub = byid[e_w['m_InputSlot']['m_Node']['m_Id']]; assert sub['m_Type'].endswith('SubtractNode')
    pos = next(n for n in nodes if n['m_Type'].endswith('PositionNode'))
    view = clone(pos, m_Space=1, m_Name='Position')
    e_split['m_OutputSlot'] = {'m_Node': {'m_Id': view['m_ObjectId']}, 'm_SlotId': 0}
    e_w['m_OutputSlot']['m_SlotId'] = 3                      # Split.B = view z (negative in front of the camera)
    sub['m_Type'] = 'UnityEditor.ShaderGraph.AddNode'; sub['m_Name'] = 'Add'; sub['synonyms'] = ['addition', 'sum', 'plus']
    depth_nodes = [byid[e['m_InputSlot']['m_Node']['m_Id']] for e in outof(sub['m_ObjectId'])]

    # 2. Ripple coordinates: UV1 (metres across, metres downstream) in place of the object-space position's xz.
    (e_pos,) = outof(pos['m_ObjectId']); swz = byid[e_pos['m_InputSlot']['m_Node']['m_Id']]
    uv = next(n for n in nodes if n['m_Type'].endswith('UVNode'))
    uv1 = clone(uv, m_OutputChannel=1)
    e_pos['m_OutputSlot'] = {'m_Node': {'m_Id': uv1['m_ObjectId']}, 'm_SlotId': 0}
    swz['_maskInput'] = swz['convertedMask'] = 'xy'

    # 3. Foam hugs the banks within tens of centimetres (the sample was sized for a larger scene).
    for d in depth_nodes:
        if d['m_Type'].endswith('DivideNode'):
            b = slot_of(d, 1)
            if abs(b['m_Value']['x'] - 8.0) < 1e-4: b['m_Value']['x'] = foam_depth
    save(f'{DST}/{name}.shadergraph', objs)
    meta = open(f'{PKG}/ProductionReady/Environment/Water/{name}.shadergraph.meta').read().splitlines()
    keep = f'{DST}/{name}.shadergraph.meta'           # a re-run keeps the copy's GUID, so materials stay attached
    guid = next((l for l in open(keep).read().splitlines() if l.startswith('guid:')), None) if os.path.exists(keep) else None
    meta = [(guid or f'guid: {new()}') if l.startswith('guid:') else l for l in meta]
    open(f'{DST}/{name}.shadergraph.meta', 'w').write('\n'.join(meta) + '\n')
    print(name, 'patched: depth via', view['m_ObjectId'][:6], 'uv1 via', uv1['m_ObjectId'][:6], 'divides', [slot_of(d,1)['m_Value']['x'] for d in depth_nodes if d['m_Type'].endswith('DivideNode')])

patch('WaterStream', 3.0)
patch('WaterStreamFalls', 3.0)
