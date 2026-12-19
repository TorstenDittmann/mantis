"""Rewrite combined GLSL samplers as the separate texture and sampler pairs WGSL needs.

    python3 split.py source.frag output.frag

Sampler n of a set becomes texture binding 2n and sampler binding 2n + 1, and a macro keeps the
original name usable in texture calls. The WebGPU device binds in the same order.
"""
import re
import sys


def split(match):
    layout, name = match.group(1), match.group(2)
    binding = re.search(r'binding\s*=\s*(\d+)', layout)
    if binding:
        index, group = int(binding.group(1)), re.search(r'set\s*=\s*(\d+)', layout).group(1)
    else:
        index, group = int(re.search(r'SAMPLER\((\d+)\)', layout).group(1)), '2'
    return (f'layout(set={group}, binding={2 * index}) uniform texture2D {name}Texture; '
            f'layout(set={group}, binding={2 * index + 1}) uniform sampler {name}Sampler;\n'
            f'#define {name} sampler2D({name}Texture, {name}Sampler)')


source = open(sys.argv[1], encoding='utf-8').read()
pattern = r'^(layout\([^)]*\)|SAMPLER\(\d+\))\s*uniform\s+sampler2D\s+(\w+)\s*;'
open(sys.argv[2], 'w', encoding='utf-8').write(re.sub(pattern, split, source, flags=re.M))
