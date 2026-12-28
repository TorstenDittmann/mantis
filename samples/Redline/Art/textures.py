"""Generate tileable vehicle albedo maps. Run with numpy and Pillow."""
from pathlib import Path
import numpy as np
from PIL import Image
out = Path(__file__).resolve().parents[1] / "Assets"
rng = np.random.default_rng(71)
n = 4096
x = np.arange(n)[None,:]
img = np.empty((n,n,3),np.uint8)
for start in range(0,n,128):
    y = np.arange(start,start+128)[:,None]
    a,b = x+y,x-y
    over = ((a//16+b//16)%4)<2
    strand = np.where(over,a,b)
    sheen = np.cos(np.pi*((strand%16)-7.5)/16)
    fiber = 11*np.cos(strand*np.pi/2)
    value = 135+sheen*np.where(over,100,63)+fiber+rng.normal(0,4,a.shape)
    img[start:start+128] = np.clip(value[:,:,None]*[.94,.97,1],0,255)
Image.fromarray(img).save(out/"twill.jpg",quality=93)
for start in range(0,n,128):
    y = np.arange(start,start+128)[:,None]
    grain = rng.normal(0,4,(128,n))
    flecks = rng.random(grain.shape)
    peel = 2*np.sin(2*np.pi*x/16+np.sin(y*np.pi/8))*np.cos(np.pi*y/4)
    value = 240+grain+peel+np.where(flecks>.96,19,np.where(flecks<.018,-23,0))
    img[start:start+128] = np.clip(value[:,:,None]*[.994,.997,1],0,255)
Image.fromarray(img).save(out/"flake.jpg",quality=94)
