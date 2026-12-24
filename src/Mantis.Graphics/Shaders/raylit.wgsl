
// One mirror ray for each pixel, in place of the march through the depth image. A hit that the previous frame saw takes
// its color from there, others are lit here from the average color of their triangle.
fn rtColor(c: u32) -> vec3f {
    let v = vec3f(f32(c & 2047u) / 2047.0, f32((c >> 11u) & 2047u) / 2047.0, f32(c >> 22u) / 1023.0);
    return v * v;
}
fn rtLight(c: u32) -> vec3f {
    return vec3f(f32(c & 511u), f32((c >> 9u) & 511u), f32((c >> 18u) & 511u)) * exp2(f32(c >> 27u) - 24.0);
}
fn rtNoise(p: vec2f) -> f32 { return fract(52.9829189 * fract(dot(p, vec2f(0.06711056, 0.00583715)))); }

const rtRays = 1;
fn rtReflection(n: vec3f, v: vec3f, roughness: f32) -> vec4f {
    var sum = vec4f(0.0);
    for (var i = 0; i < rtRays; i++) {
        let c = rtReflectionRay(n, v, roughness, f32(i));
        sum += vec4f(c.xyz * c.w, c.w);
    }
    return vec4f(sum.xyz / max(sum.w, 1e-6), sum.w / f32(rtRays));
}
fn rtReflectionRay(n: vec3f, v: vec3f, roughness: f32, turn: f32) -> vec4f {
    let settings = unnamed_1.reflectionData[0];
    let history = unnamed_1.reflectionData[1];
    if (roughness >= history.x || settings.x <= 0.0) { return vec4f(0.0); }
    let fade = 1.0 - smoothstep(0.7 * history.x, history.x, roughness);
    if (fade <= 0.0) { return vec4f(0.0); }
    // Rough surfaces scatter the ray around the mirror direction. Temporal anti-aliasing averages it.
    let shift = 5.588238 * ((rtFrame.eye.w + turn) % 64.0);
    let a = rtNoise(gl_FragCoord_1.xy + shift);
    let b = 6.2831853 * rtNoise(gl_FragCoord_1.yx + 37.0 + shift);
    let alpha = roughness * roughness;
    let tilt2 = alpha * alpha * a / max(1.0 - a, 0.05);
    let x = normalize(cross(select(vec3f(1.0, 0.0, 0.0), vec3f(0.0, 1.0, 0.0), abs(n.y) < 0.9), n));
    let half = normalize(n + sqrt(tilt2) * (x * cos(b) + cross(n, x) * sin(b)));
    var r = reflect(-v, half);
    if (dot(r, n) <= 0.0) { r = reflect(-v, n); }
    let flat = normalize(surfaceNormal_1) * select(-1.0, 1.0, dot(surfaceNormal_1, v) > 0.0);
    if (dot(r, flat) <= 0.001) { r = normalize(r + (0.002 - dot(r, flat)) * flat); }
    let away = distance(unnamed.camera.xyz, world_1);
    let start = world_1 + flat * max(0.002, 0.0005 * away);
    if (!(dot(r, r) > 0.5 && dot(r, r) < 2.0) || !(dot(start, start) < 1e12)) { return vec4f(0.0); }
    var query: ray_query;
    rayQueryInitialize(&query, rtScene, RayDesc(RAY_FLAG_FORCE_OPAQUE, 0xffu, 1e-4, 1000.0, start, r));
    while (rayQueryProceed(&query)) {}
    let hit = rayQueryGetCommittedIntersection(&query);
    // The environment and its probes stand for the sky.
    if (hit.kind == RAY_QUERY_INTERSECTION_NONE) { return vec4f(0.0); }
    let p = start + r * hit.t;

    let before = unnamed_1.reflectionMatrices[2] * vec4f(p, 1.0);
    if (before.w > 0.0 && history.z > 0.5) {
        let ndc = before.xyz / before.w;
        if (all(abs(ndc.xy) < vec2f(0.995))) {
            let uv = vec2f(0.5 + 0.5 * ndc.x, 0.5 - 0.5 * ndc.y);
            let d = textureSampleLevel(previousDepthTexture, previousDepthSampler, uv, 0.0).x;
            let seen = unnamed_1.reflectionMatrices[3] * vec4f(ndc.xy, d, 1.0);
            if (distance(seen.xyz / seen.w, p) < 0.02 + 0.01 * distance(unnamed.camera.xyz, p)) {
                let c = textureSampleLevel(reflectionHistoryTexture, reflectionHistorySampler, uv, 0.0).xyz;
                return vec4f(max(c, vec3f(0.0)) / max(unnamed.sun.w, 1e-6), fade * settings.x);
            }
        }
    }

    // Deformed meshes have no colors here.
    if (hit.instance_custom_data == 0xffffffu) { return vec4f(vec3f(0.02), fade * settings.x); }
    let triangle = 3u * (hit.instance_custom_data + hit.primitive_index);
    let object = 4u * hit.instance_index;
    let t0 = rtTriangles[triangle];
    let t1 = rtTriangles[triangle + 1u];
    let t2 = rtTriangles[triangle + 2u];
    let front = cross(bitcast<vec3f>(t1.xyz), bitcast<vec3f>(t2.xyz));
    var m = normalize(bitcast<vec3f>(rtObjects[object].xyz) * front.x + bitcast<vec3f>(rtObjects[object + 1u].xyz) * front.y
        + bitcast<vec3f>(rtObjects[object + 2u].xyz) * front.z);
    if (dot(m, r) > 0.0) { m = -m; }
    let q = p + m * max(0.002, 0.0005 * away);
    let base = rtColor(t0.w) * bitcast<vec3f>(rtObjects[object + 3u].xyz);
    var light = vec3f(0.0);
    let facing = dot(m, rtFrame.sun.xyz);
    if (facing > 0.0) {
        rayQueryInitialize(&query, rtScene, RayDesc(RAY_FLAG_FORCE_OPAQUE | RAY_FLAG_TERMINATE_ON_FIRST_HIT, 0xffu, 1e-4, 1000.0, q, rtFrame.sun.xyz));
        while (rayQueryProceed(&query)) {}
        if (rayQueryGetCommittedIntersection(&query).kind == RAY_QUERY_INTERSECTION_NONE) { light = rtFrame.light.xyz * facing; }
    }
    // Ambient light as the surface itself would take it: the environment, then the probes around the hit.
    let strength = unnamed_1.localLights[0][1];
    var ambient = vec3f(0.12);
    if (strength >= 0.0) {
        var pitch = f32(textureDimensions(environmentMapTexture, 0).x) / 6.0;
        var grid = vec2f(6.0, 8.0 * max(unnamed_1.reflectionData[2].y, 1.0));
        if (unnamed_1.bakedLight[3].w > 0.0) {
            pitch = unnamed_1.bakedLight[3].w;
            grid = vec2f(textureDimensions(environmentMapTexture, 0)) / pitch;
        }
        var direction = m;
        var face = environmentFace(&direction, &pitch);
        var layer = 0.0;
        ambient = strength * layerDiffuse(&face, &layer, &grid);
    }
    let kept = world_1;
    world_1 = p;
    var normalThere = m;
    var viewThere = -r;
    let known = bakedIrradiance(&normalThere, &viewThere);
    world_1 = kept;
    light += mix(ambient, known.xyz, known.w);
    return vec4f(base * light + rtLight(t1.w), fade * settings.x);
}
