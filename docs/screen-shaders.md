# Program the screen

[Camera views and lenses](camera-views.md) · [Surface shaders](surface-shaders.md) · [Accumulate and resolve](accumulation.md) · [Prepare assets](preparation.md) · [HDR](hdr.md)

A screen function is a short GLSL function in your project that runs on every output pixel of the main camera or of a [camera view](camera-views.md). Mantis grades the world first, with HDR exposure and tone mapping, the tint and the built-in [lens](camera-views.md#apply-a-lens). Your function then receives that display color and returns a new one. It can read the graded image anywhere, so one function covers a colour grade, ordered dither on large pixels, chromatic fringing, film grain, a closing eyelid, signal loss noise and a brightness setting. The HUD is drawn afterwards and keeps its pixels. You do not edit engine shader source.

## Write the function

Save `Art/crt.glsl` in a Mantis project. Define exactly this signature. The engine template supplies the version line, precision and inputs, so the file contains only functions and constants.

```glsl
// Colour grade, ordered dither on the lens blocks, chromatic fringe, film grain, an eyelid
// that closes the frame, signal loss noise and a brightness setting.
vec3 graded(vec3 c) {
    c = (c - .5) * grade.x + .5;                       // contrast
    float luma = dot(c, vec3(.2126, .7152, .0722));
    c = mix(vec3(luma), c, grade.y);                   // saturation
    return c * tint.rgb;
}

void screen(inout vec3 color, ScreenInput i) {
    // Fringe: red and blue sample one block apart, outward from the center.
    vec2 shift = (i.uv - .5) * fringe.x * i.blockSize / i.size;
    color.r = screenColor(i.uv + shift).r;
    color.b = screenColor(i.uv - shift).b;

    color = graded(color) * brightness.x;

    // Ordered dither per lens block, then quantize to a few levels per channel.
    float levels = max(dither.y, 2.);
    color = floor(color * (levels - 1.) + bayer4(i.block) * dither.x) / (levels - 1.);

    // Grain changes every frame. Signal loss mixes in block noise and rolling bars.
    float grainValue = hash21(i.pixel + fract(i.time * 7.13) * 91.7) - .5;
    color += grainValue * grain.x;
    float bars = step(.5, fract(i.uv.y * 3. - i.time * 1.7));
    float snow = hash21(i.block + floor(i.time * 30.));
    color = mix(color, vec3(snow * (.6 + .4 * bars)), signal.x);

    // The eyelid closes from the top and bottom edges. 0 is open and 1 is closed.
    float lid = .5 * eyelid.x;
    float edge = max(i.blockSize / i.size.y, .002);
    color *= smoothstep(lid, lid + edge, i.uv.y) * smoothstep(lid, lid + edge, 1. - i.uv.y);
}
```

`color` starts as the graded display color of this pixel, after the built-in lens. Values are in display space, normally from 0 to 1. The result is clamped when it is stored.

| `ScreenInput i` field | Meaning |
| --- | --- |
| `uv` | Center of the source pixel this output pixel shows, from 0 to 1, counted from the top left. With a pixelating lens it is the center of the block. |
| `pixel` | Center of this output pixel in pixels, counted from the top left |
| `size` | Output size in pixels |
| `block` | Index of the lens block, counted from the top left. Equal to the pixel index without pixelation. |
| `blockSize` | Pixels per lens block. It can be fractional with `Lens.Rows`. |
| `time` | `Lens.Time`, the seconds value the game passes |

The template also provides these helpers:

| Helper | Returns |
| --- | --- |
| `vec3 screenColor(vec2 uv)` | Graded display color of the world at `uv`, nearest pixel, before the lens. Use it for fringing, blur or ghosting. |
| `float bayer4(vec2 p)` | 4 × 4 ordered dither threshold in [0, 1). Pass `i.block` to dither whole lens blocks. |
| `float hash21(vec2 p)`, `float noise2(vec2 p)` | Hash and value noise, as in surface shaders |

The same rules as for [surface functions](surface-shaders.md#write-the-function) apply: no `#version`, `#extension`, `#include`, `#line` or `#pragma`, ASCII source under 64 KiB, code valid in GLSL 4.50 and GLSL ES 3.00, and no names that begin with `mantis`.

Use the [shader primitives](surface-shaders.md#shade-with-bands-and-stripes) to posterize a gradient or add scan lines. For example, `color *= 1. - .2 * vgpuStripeMask(i.uv.y * 180., .35);` fades the lines as the image shrinks.

## Declare parameters

Add the function to `Art/prepare.json` under `screens`. Each screen function can declare up to eight named parameters. Each parameter is a `vec4`. Write one to four numbers. Missing components are zero. Declaration order is the uniform order.

```json
{
  "screens": {
    "crt": {
      "source": "crt.glsl",
      "parameters": {
        "grade": [1.1, 0.85], "tint": [1, 0.97, 0.9], "dither": [0.6, 16], "fringe": [1.5],
        "grain": [0.04], "eyelid": [0], "signal": [0], "brightness": [1]
      }
    }
  },
  "license": "Original screen function by the project authors"
}
```

A source with no parameters can use the short form `"crt": "crt.glsl"`. Parameter names follow the [surface rules](surface-shaders.md#declare-parameters). `prepare` rejects names that the engine template already uses, such as `lens` or `size`.

`mantis prepare` compiles the function with glslang and naga, exactly like a [surface function](surface-shaders.md#prepare-on-a-machine-with-the-compilers). It writes `Assets/Prepared/<hash>.screen` and reports `screensCompiled`. An unchanged recipe reuses the prepared file without either compiler. A compile error names the source line, for example `Art/crt.glsl:12: 'levels' : undeclared identifier`.

## Declare textures

A screen function can sample up to four textures of its own, such as dirt on the lens, a painted vignette, a color lookup table or the picture of another camera. List them under `textures`:

```json
{
  "screens": {
    "visor": {
      "source": "visor.glsl",
      "parameters": { "strength": [0.8] },
      "textures": { "scratches": "2d", "lut": "3d", "rear": "color" }
    }
  },
  "license": "Original screen function by the project authors"
}
```

```glsl
void screen(inout vec3 color, ScreenInput i) {
    color = texture(lut, clamp(color, 0., 1.) * 15. / 16. + .5 / 16.).rgb;   // a 16 x 16 x 16 table
    color += texture(scratches, i.uv).r * strength.x * .2;
}
```

The kinds are those of [surface textures](surface-shaders.md#bind-textures): `2d` samples stored values, `color` decodes sRGB to linear light, and `3d` samples a `VolumeTexture`. Your function works on display colors, so `2d` suits most pictures. Bind the textures to the effect once:

```csharp
var visor = assets.Screen("visor").CreateEffect()
    .With("scratches", new TextureMap(scratches))
    .With("lut", new VolumeTexture(16, 16, 16, table) { Wrap = 33071 })
    .With("rear", new TextureMap(rearView.Image));
```

An unbound texture samples white. The image of a [`RenderTexture`](camera-views.md) works in a `color` slot, and the effect alone keeps that view drawing. A view's own effect cannot sample the texture it draws into.

## Apply an effect

Load the function once and create an effect. Effects are immutable. `With` returns a new effect, so derive one when a setting changes and keep it, rather than creating one every frame. Assign the effect to a lens with `Screen` and pass the time with `Time`.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var crt = assets.Screen("crt").CreateEffect();

// When the player changes the brightness setting:
crt = crt.With("brightness", brightness);
var caught = crt.With("signal", .8f);

// In Draw. A lens is a value, so this line allocates nothing.
scene.Lens = new Lens { Rows = 360, Screen = isCaught ? caught : crt, Time = Tick / 60f };
```

To fade the eyelid or the signal loss over several ticks, keep a few effects for fixed steps or derive a new effect only on ticks where the value changes.

A camera view takes its own lens and effect. This turns a CCTV feed grey and tints it green before it reaches the monitor:

```glsl
void screen(inout vec3 color, ScreenInput i) {
    float grey = dot(color, vec3(.299, .587, .114));
    color = grey * phosphor.rgb + (hash21(i.pixel + i.time) - .5) * phosphor.a;
}
```

```csharp
var cctv = assets.Screen("cctv").CreateEffect();
scene.Views.Add(CameraView.Look(feed, pose) with { Lens = new Lens(3) { Screen = cctv, Time = Tick / 60f } });
```

## Size pixels by rows

`Lens.PixelSize` counts whole screen pixels. To keep the same look at every window size, set `Lens.Rows` instead. `new Lens { Rows = 360 }` divides the output height into 360 rows of square blocks: 3 pixels at 1080 rows and 2 pixels at 720. The block size need not be whole, so 360 rows on a 1000-pixel canvas use 2.78-pixel blocks, alternating between 2 and 3 pixels. Rows that exceed the output height give one-pixel blocks. Set either `PixelSize` or `Rows`, not both. `Lens.BlockSize(height)` returns the size a host uses.

During `Draw`, `Game.Output` holds the pixel size of the window, canvas or capture the frame fills. Use it for presentation, such as HUD layout. Do not read it in `OnTick`, because a replay must not depend on the window. It is zero when a tool draws without an image.

## Limits

- The function runs once per output pixel, after HDR tone mapping and [bloom](hdr.md#bloom), so it sees display colors. Values above 1 are already compressed. `screenColor` includes the glow.
- `screenColor` reads the image before the built-in lens. Scanlines and the vignette apply to `color` only.
- Each distinct `ScreenShader` is one program for the screen and one for view textures. A host releases a program after 300 frames without use.
- WGSL output is generated by naga. Metal and Direct3D 12 run it through wgpu; neither has been run on hardware in CI yet.

## Verify

The [pixel regression](../tests/screen-smoke.cs) prepares a test function, checks diagnostics and tool-free reuse, then renders the [camera view fixture](../tests/screen-fixture.cs) on WebGPU over software Vulkan and in Chromium's WebGPU. It compares a view effect, a main effect and an effect with four textures with a CPU reference pixel by pixel, and counts the bands of a 40-row lens on a 96-pixel canvas. Run it from the repository root after a Release build with `dotnet run tests/screen-smoke.cs -- --out artifacts/screen-review`. [Unit tests](../tests/Mantis.Tests/ScreenShaderTests.cs) cover effects, the prepared file, `Lens.Rows` and the source checks.
