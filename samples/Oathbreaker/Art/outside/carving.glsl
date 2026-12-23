// Words cut into whatever solid the box holds. Like a boot print in mark.glsl they only shade the picture behind them, as if light fell from above.
//   i.instance  the corner and the size of the words in the picture
//   i.data      the middle of the box and half its depth
//   words       slopes from texel to texel in RG, letters of a mason in B and scratches in A, see Lettering.cs
void surface(inout Surface s, SurfaceInput i) {
    vec3 at = cameraPosition() - i.view * sceneDistance(i.screen), up = i.normal, ahead = i.color.xyz, side = cross(ahead, up), d = at - i.data.xyz, fx = dFdx(at), fy = dFdy(at);
    vec4 rect = i.instance; vec2 span = vec2(i.color.w * 1.6 * rect.z / rect.w, i.color.w), p = vec2(dot(d, side), dot(d, ahead)) / span;
    s.baseColor = vec3(0.); s.metallic = 0.; s.roughness = 1.; s.emissive = vec3(0.); s.occlusion = 0.; s.normal = up; s.alpha = 0.;
    vec3 flat_ = cross(fx, fy); float slope = length(flat_) > 0. ? abs(dot(flat_ / length(flat_), up)) : 1.;
    float cover = smoothstep(1., .8, abs(dot(d, up)) / max(i.data.w, 1e-3)) * smoothstep(.35, .65, slope) * step(max(abs(p.x), abs(p.y)), 1.);
    if (cover <= .002) return;
    vec2 k = vec2(.5, -.5) * rect.zw, ax = vec2(dot(fx, side), dot(fx, ahead)) / span * k, ay = vec2(dot(fy, side), dot(fy, ahead)) / span * k; vec4 cut = textureGrad(words, rect.xy + rect.zw * vec2(.5 + .5 * p.x, .5 - .5 * p.y), ax, ay);
    // Weather has eaten a part of the older letters.
    float eaten = smoothstep(.20, .55, noise2(p * span * 21. + rect.xy * 40.) * .6 + noise2(p * span * 63.) * .4), old = cut.b * mix(.45, 1., eaten);
    float light = 1. - .60 * old - 2.3 * (cut.g - .5) * mix(.5, 1., eaten) + 1.5 * cut.a;
    s.alpha = cover * smoothstep(.02, .12, abs(light - 1.) + cut.b * .3); s.emissive = sceneColor(i.screen) * clamp(light, .22, 2.6);
}
