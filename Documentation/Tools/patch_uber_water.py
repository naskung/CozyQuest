#!/usr/bin/env python3
"""Patches Uber Stylized Water's generated shader (MIT, Assets/CozyQuest/Imported/UberStylizedWater) for CozyQuest's
orthographic camera. The shader takes the water surface's depth from the raw screen position's w, which is 1 under an
orthographic camera, so its depth colour, foam, shoreline and refraction were wrong. In every pass:
  1. Scene Position WS: the point behind the water is rebuilt from the depth texture with the inverse view-projection
     (ComputeWorldSpacePosition), right for both kinds of camera;
  2. Depth Fade World Position and Water Refraction Screen Space: the surface's eye depth is -TransformWorldToView(p).z.
Run from the project root after copying a fresh UberStylizedWater.shader: python3 Documentation/Tools/patch_uber_water.py
(it refuses to patch twice)."""
import re
PATH = 'Assets/CozyQuest/Imported/UberStylizedWater/Shader/UberStylizedWater.shader'
s = open(PATH).read()
if 'CozyQuest' in s: raise SystemExit('already patched')
count = {'scene': 0, 'fade': 0, 'refraction': 0}

def scene(m):
    count['scene'] += 1
    return (m.group(1) + '\n        {\n        // CozyQuest: rebuilt from the depth texture, right for an orthographic camera as well as a perspective one.\n'
            '        OutVector3_1 = ComputeWorldSpacePosition(_UV, SHADERGRAPH_SAMPLE_SCENE_DEPTH(_UV), UNITY_MATRIX_I_VP);\n        }\n')
s = re.sub(r'(\n        void SG_ScenePositionWS_\w+_float\(float2 _UV, [^)]*\))\n        \{\n.*?\n        \}\n', scene, s, flags=re.S)

def eye_depth(body, position, key):
    def sub(m):
        count[key] += 1
        return f'float {m.group(1)} = -TransformWorldToView({position}).z; // CozyQuest: eye depth (raw screen w is 1 when orthographic)'
    return re.sub(r'float (_Split_\w+_A_4_Float) = _ScreenPosition_\w+_Out_0_Vector4\[3\];', sub, body)

def fade(m): return eye_depth(m.group(0), 'IN.WorldSpacePosition', 'fade')
s = re.sub(r'\n        void SG_DepthFadeWorldPosition_\w+_float\([^)]*\)\n        \{\n.*?\n        \}\n', fade, s, flags=re.S)
def refraction(m): return eye_depth(m.group(0), 'IN.AbsoluteWorldSpacePosition', 'refraction')
s = re.sub(r'\n        void SG_WaterRefractionScreenSpace_\w+_float\([^)]*\)\n        \{\n.*?\n        \}\n', refraction, s, flags=re.S)
s = s.replace('Shader "UberStylizedWater"', 'Shader "CozyQuest/Uber Stylized Water"', 1)
open(PATH, 'w').write(s)
print('patched', count)
