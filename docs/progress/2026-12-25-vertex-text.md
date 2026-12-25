**Rendering · The pipeline cache keeps the vertex shaders of compact geometry**

With `CompactGeometry`, the device compiles a rewritten vertex shader. A recipe in the [pipeline cache](../pipeline-cache.md) names the original one, whose text was only stored when something compiled it. `Prepare`, and so every standard host, never did. The next start dropped these pipelines and compiled them again behind the loading bar or in play. This happened on every graphics API of the desktop. The browser stores its own text and was not affected.

The original text is now stored when its first rewritten form is made. In the courtyard of `pipeline-cache-smoke`, prepared with compact geometry, the second start dropped 14 of 29 pipelines before and none now.

The report came from No Man's Village: 97 of 185 pipelines dropped at every start.

```sh
dotnet run tests/pipeline-cache-smoke.cs
```

Open:

- A cache written by an older build still loses these pipelines once, at the first start with this change.
- The time a start saves has not been measured on hardware.
