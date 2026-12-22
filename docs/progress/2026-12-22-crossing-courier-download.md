# The Crossing's courier downloads less

[Handoffs](README.md) · [Earlier: sample updates](2026-12-22-samples-new-features.md)

The Crossing now uses the same `wardrobe.glb` as the Courtyard. Its textures are smaller, so the file is 4.1 MB instead of 13.6 MB. It also has the finished boot soles. Models still load in full before the first frame, so this shortens the wait on the web.

The prop atlas `field-kit.png` was recompressed without changing a pixel, from 3.3 MB to 2.3 MB.

The courier was compared before and after at eight ticks (60, 300, 447, 600, 1000, 1200, 1393 and 1700) at 1920 × 1080 on software Vulkan. Apart from the darker soles he looks the same. GPU frame times were not measured.
