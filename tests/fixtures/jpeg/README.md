# JPEG fixtures

An original synthetic picture, encoded with Pillow 13.0 and libjpeg-turbo in the forms that `Assets.ReadJpeg` supports, plus one CMYK file that it rejects. The PNG beside each JPEG is libjpeg's own decode, used as reference by [JpegTests](../../Mantis.Tests/JpegTests.cs). They are released with the repository under its MIT license.

`image` is a 41 × 27 RGB gradient with an ellipse, a rectangle and a diagonal line. Its odd size leaves partial blocks on both edges.

```python
def save(image, name, **options):
    image.save(name + ".jpg", **options)
    Image.open(name + ".jpg").convert("RGB").save(name + ".png", optimize=True)

save(image, "baseline-420", quality=80, subsampling=2)
save(image, "baseline-422-restart", quality=80, subsampling=1, restart_marker_blocks=2)
save(image, "progressive-420", quality=80, subsampling=2, progressive=True)
save(image, "progressive-444-restart", quality=90, subsampling=0, progressive=True, restart_marker_blocks=2)
save(image, "progressive-rgb", quality=80, keep_rgb=True, progressive=True)
save(image.convert("L"), "gray", quality=80)
image.convert("CMYK").save("cmyk.jpg", quality=60)
```
