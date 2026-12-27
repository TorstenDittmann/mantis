struct Fog {
    fogMatrices: array<mat4x4<f32>, 2>,
    fogData: array<vec4<f32>, 68>,
}

@group(3) @binding(0)
var<uniform> unnamed: Fog;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> pixel: vec4<f32>;
@group(2) @binding(0)
var sceneDepthTexture: texture_2d<f32>;
@group(2) @binding(1)
var sceneDepthSampler: sampler;
@group(2) @binding(2)
var cloudNoiseTexture: texture_3d<f32>;
@group(2) @binding(3)
var cloudNoiseSampler: sampler;

fn cloudDensity_u0028_vf3_u003b_i1_u003b(p: ptr<function, vec3<f32>>, detail: ptr<function, i32>) -> vec2<f32> {
    var h: f32;
    var q: vec3<f32>;
    var field: f32;
    var place: f32;
    var top: f32;
    var y: f32;
    var spread: f32;
    var fold: f32;
    var body: f32;
    var left: f32;
    var local: f32;
    var density: f32;

    let _e147 = (*p)[1u];
    let _e151 = unnamed.fogData[6i][0u];
    let _e156 = unnamed.fogData[6i][1u];
    h = ((_e147 - _e151) / _e156);
    let _e158 = h;
    let _e160 = h;
    if ((_e158 <= 0f) || (_e160 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e164 = (*p)[0u];
    let _e168 = unnamed.fogData[7i][0u];
    let _e171 = (*p)[1u];
    let _e175 = unnamed.fogData[6i][0u];
    let _e178 = (*p)[2u];
    let _e182 = unnamed.fogData[7i][1u];
    let _e188 = unnamed.fogData[7i][2u];
    q = (vec3<f32>((_e164 - _e168), (_e171 - _e175), (_e178 - _e182)) / vec3(_e188));
    let _e191 = q;
    let _e193 = (_e191.xz * 0.23f);
    let _e197 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e193.x, _e193.y, 0.13f), 0f);
    let _e200 = q;
    let _e203 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e200.xz) * 0.57f);
    let _e207 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e203.x, _e203.y, 0.71f), 0f);
    field = ((0.62f * _e197.w) + (0.38f * _e207.w));
    let _e211 = field;
    let _e215 = unnamed.fogData[50i][0u];
    let _e220 = unnamed.fogData[50i][1u];
    place = clamp(((_e211 - _e215) * _e220), 0f, 1f);
    let _e223 = place;
    if (_e223 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e225 = place;
    let _e229 = unnamed.fogData[49i][0u];
    top = (0.25f + (_e225 * mix(0.25f, 0.75f, _e229)));
    let _e233 = h;
    let _e234 = top;
    y = (_e233 / _e234);
    let _e236 = y;
    if (_e236 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e241 = unnamed.fogData[49i][0u];
    let _e243 = h;
    spread = (smoothstep(0.55f, 1f, _e241) * smoothstep(0.6f, 0.85f, _e243));
    let _e246 = h;
    let _e250 = unnamed.fogData[49i][0u];
    let _e255 = unnamed.fogData[49i][0u];
    let _e257 = q;
    let _e259 = (_e257.xz * 0.9f);
    let _e263 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e259.x, _e259.y, 0.37f), 0f);
    fold = (_e246 - (((0.1f * _e250) * _e255) * _e263.x));
    let _e267 = place;
    let _e269 = spread;
    let _e270 = place;
    let _e273 = y;
    let _e274 = y;
    let _e281 = unnamed.fogData[49i][0u];
    let _e286 = unnamed.fogData[49i][0u];
    let _e289 = fold;
    body = ((mix(sqrt(_e267), 1f, (_e269 * _e270)) * (1f - (_e273 * _e274))) * smoothstep(0f, (0.05f + ((0.12f * _e281) * _e286)), _e289));
    let _e292 = body;
    if (_e292 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e297 = unnamed.fogData[49i][1u];
    let _e300 = q[1u];
    q[1u] = (_e300 - (0.1f * _e297));
    let _e303 = body;
    let _e304 = q;
    let _e306 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e304 * 0.62f), 0f);
    left = (_e303 - (0.7f * (1f - _e306.x)));
    let _e311 = left;
    if (_e311 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e313 = (*detail);
    if (_e313 > 0i) {
        let _e315 = (*detail);
        if (_e315 > 1i) {
            let _e317 = q;
            let _e319 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e317 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local = (1f - _e319.y);
        } else {
            local = 0.45f;
        }
        let _e322 = local;
        let _e324 = left;
        left = (_e324 - (0.3f * _e322));
    }
    let _e329 = unnamed.fogData[6i][3u];
    let _e330 = left;
    let _e337 = unnamed.fogData[49i][0u];
    let _e340 = h;
    density = ((_e329 * clamp((7f * _e330), 0f, 1f)) * mix((0.6f - (0.35f * _e337)), 1f, smoothstep(0f, 0.3f, _e340)));
    let _e344 = density;
    let _e349 = unnamed.fogData[6i][3u];
    let _e353 = unnamed.fogData[6i][1u];
    let _e355 = top;
    let _e356 = h;
    let _e359 = place;
    return vec2<f32>(max(_e344, 0f), (((_e349 * _e353) * (_e355 - _e356)) * _e359));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e135 = (*g);
    let _e136 = (*g);
    let _e139 = (*g);
    let _e141 = (*c);
    d = ((1f + (_e135 * _e136)) - ((2f * _e139) * _e141));
    let _e144 = (*g);
    let _e145 = (*g);
    let _e148 = d;
    let _e150 = d;
    return ((1f - (_e144 * _e145)) / ((12.566371f * _e148) * sqrt(_e150)));
}

fn marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b(eye: ptr<function, vec3<f32>>, ray: ptr<function, vec3<f32>>, span: ptr<function, vec2<f32>>, offset: ptr<function, f32>) -> vec4<f32> {
    var l: vec3<f32>;
    var local_1: vec3<f32>;
    var steps: f32;
    var facing: f32;
    var sun: vec3<f32>;
    var local_2: vec3<f32>;
    var reach: f32;
    var ratio: f32;
    var behind: f32;
    var grow: f32;
    var t: f32;
    var inside: i32;
    var light: vec3<f32>;
    var clear: f32;
    var far: f32;
    var round_: vec3<f32>;
    var param: f32;
    var param_1: f32;
    var param_2: f32;
    var param_3: f32;
    var param_4: f32;
    var param_5: f32;
    var param_6: f32;
    var param_7: f32;
    var k: i32;
    var dt: f32;
    var p_1: vec3<f32>;
    var param_8: vec3<f32>;
    var param_9: i32;
    var here: vec2<f32>;
    var param_10: vec3<f32>;
    var param_11: i32;
    var density_1: f32;
    var local_3: i32;
    var depth: f32;
    var at: f32;
    var stride: f32;
    var param_12: vec3<f32>;
    var param_13: i32;
    var param_14: vec3<f32>;
    var param_15: i32;
    var param_16: vec3<f32>;
    var param_17: i32;
    var param_18: vec3<f32>;
    var param_19: i32;
    var param_20: vec3<f32>;
    var param_21: i32;
    var param_22: vec3<f32>;
    var param_23: i32;
    var beam: vec3<f32>;
    var lit: vec3<f32>;
    var pass_: f32;
    var share: f32;
    var cover: f32;
    var away: f32;
    var seen: f32;

    let _e194 = unnamed.fogData[1i];
    let _e198 = unnamed.fogData[1i];
    if (dot(_e194.xyz, _e198.xyz) > 0.000000000001f) {
        let _e204 = unnamed.fogData[1i];
        local_1 = normalize(_e204.xyz);
    } else {
        local_1 = vec3<f32>(0f, 0f, 0f);
    }
    let _e207 = local_1;
    l = _e207;
    let _e211 = unnamed.fogData[4i][2u];
    steps = floor((24f + (2f * _e211)));
    let _e215 = (*ray);
    let _e216 = l;
    facing = dot(_e215, _e216);
    let _e219 = l[1u];
    if (_e219 > 0f) {
        let _e224 = unnamed.fogData[4i][0u];
        let _e228 = unnamed.fogData[48i];
        let _e232 = l[1u];
        local_2 = ((_e228.xyz * (3.1415927f * _e224)) * smoothstep(0f, 0.02f, _e232));
    } else {
        local_2 = vec3<f32>(0f, 0f, 0f);
    }
    let _e235 = local_2;
    sun = _e235;
    let _e237 = (*span)[1u];
    let _e239 = (*span)[0u];
    reach = (_e237 - _e239);
    let _e242 = (*span)[1u];
    let _e244 = (*span)[0u];
    let _e246 = (*span)[1u];
    ratio = clamp((_e242 / max(_e244, (0.02f * _e246))), 1.01f, 50f);
    let _e252 = (*span)[0u];
    let _e253 = reach;
    let _e254 = ratio;
    behind = (_e252 - (_e253 / (_e254 - 1f)));
    let _e258 = ratio;
    let _e259 = steps;
    grow = (pow(_e258, (1f / _e259)) - 1f);
    let _e264 = (*span)[0u];
    let _e265 = (*offset);
    let _e267 = (*span)[0u];
    let _e268 = behind;
    let _e271 = grow;
    t = (_e264 + ((_e265 * (_e267 - _e268)) * _e271));
    inside = 0i;
    light = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param = 0.78f;
    let _e274 = facing;
    param_1 = _e274;
    let _e275 = cloudPhase_u0028_f1_u003b_f1_u003b((&param), (&param_1));
    param_2 = -0.25f;
    let _e277 = facing;
    param_3 = _e277;
    let _e278 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_2), (&param_3));
    param_4 = 0.4f;
    let _e281 = facing;
    param_5 = _e281;
    let _e282 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_4), (&param_5));
    param_6 = -0.12f;
    let _e284 = facing;
    param_7 = _e284;
    let _e285 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_6), (&param_7));
    round_ = vec3<f32>(((0.68f * _e275) + (0.32f * _e278)), ((0.68f * _e282) + (0.32f * _e285)), 0.07957747f);
    k = 0i;
    loop {
        let _e289 = k;
        if (_e289 < 640i) {
            let _e291 = t;
            let _e293 = (*span)[1u];
            let _e295 = clear;
            if ((_e291 >= _e293) || (_e295 < 0.01f)) {
                break;
            }
            let _e298 = t;
            let _e299 = behind;
            let _e301 = grow;
            dt = ((_e298 - _e299) * _e301);
            let _e303 = (*eye);
            let _e304 = (*ray);
            let _e305 = t;
            p_1 = (_e303 + (_e304 * _e305));
            let _e308 = inside;
            if (_e308 == 0i) {
                let _e310 = p_1;
                param_8 = _e310;
                param_9 = 0i;
                let _e311 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_8), (&param_9));
                if (_e311.x <= 0f) {
                    let _e314 = dt;
                    let _e315 = t;
                    t = (_e315 + _e314);
                } else {
                    inside = 8i;
                    let _e317 = t;
                    let _e318 = dt;
                    let _e322 = (*span)[0u];
                    let _e323 = (*offset);
                    let _e325 = dt;
                    t = max((_e317 - (0.75f * _e318)), (_e322 + ((_e323 * 0.25f) * _e325)));
                }
                continue;
            }
            let _e329 = dt;
            let _e332 = (*span)[1u];
            let _e333 = t;
            dt = min((0.25f * _e329), (_e332 - _e333));
            let _e336 = t;
            let _e337 = behind;
            let _e340 = grow;
            let _e342 = t;
            t = (_e342 + ((0.25f * (_e336 - _e337)) * _e340));
            let _e344 = p_1;
            param_10 = _e344;
            param_11 = 2i;
            let _e345 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_10), (&param_11));
            here = _e345;
            let _e347 = here[0u];
            density_1 = _e347;
            let _e348 = density_1;
            if (_e348 > 0f) {
                local_3 = 8i;
            } else {
                let _e350 = inside;
                local_3 = (_e350 - 1i);
            }
            let _e352 = local_3;
            inside = _e352;
            let _e353 = density_1;
            if (_e353 <= 0f) {
                continue;
            }
            depth = 0f;
            at = 0f;
            let _e358 = unnamed.fogData[6i][1u];
            stride = (0.035f * _e358);
            let _e361 = sun[0u];
            let _e363 = sun[1u];
            let _e366 = sun[2u];
            if (((_e361 + _e363) + _e366) > 0f) {
                let _e369 = p_1;
                let _e370 = l;
                let _e371 = at;
                let _e372 = stride;
                param_12 = (_e369 + (_e370 * (_e371 + (0.5f * _e372))));
                param_13 = 2i;
                let _e377 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_12), (&param_13));
                let _e379 = stride;
                let _e381 = depth;
                depth = (_e381 + (_e377.x * _e379));
                let _e383 = stride;
                let _e384 = at;
                at = (_e384 + _e383);
                let _e386 = stride;
                stride = (_e386 * 1.75f);
                let _e388 = p_1;
                let _e389 = l;
                let _e390 = at;
                let _e391 = stride;
                param_14 = (_e388 + (_e389 * (_e390 + (0.5f * _e391))));
                param_15 = 2i;
                let _e396 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_14), (&param_15));
                let _e398 = stride;
                let _e400 = depth;
                depth = (_e400 + (_e396.x * _e398));
                let _e402 = stride;
                let _e403 = at;
                at = (_e403 + _e402);
                let _e405 = stride;
                stride = (_e405 * 1.75f);
                let _e407 = p_1;
                let _e408 = l;
                let _e409 = at;
                let _e410 = stride;
                param_16 = (_e407 + (_e408 * (_e409 + (0.5f * _e410))));
                param_17 = 1i;
                let _e415 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_16), (&param_17));
                let _e417 = stride;
                let _e419 = depth;
                depth = (_e419 + (_e415.x * _e417));
                let _e421 = stride;
                let _e422 = at;
                at = (_e422 + _e421);
                let _e424 = stride;
                stride = (_e424 * 1.75f);
                let _e426 = p_1;
                let _e427 = l;
                let _e428 = at;
                let _e429 = stride;
                param_18 = (_e426 + (_e427 * (_e428 + (0.5f * _e429))));
                param_19 = 1i;
                let _e434 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_18), (&param_19));
                let _e436 = stride;
                let _e438 = depth;
                depth = (_e438 + (_e434.x * _e436));
                let _e440 = stride;
                let _e441 = at;
                at = (_e441 + _e440);
                let _e443 = stride;
                stride = (_e443 * 1.75f);
                let _e445 = p_1;
                let _e446 = l;
                let _e447 = at;
                let _e448 = stride;
                param_20 = (_e445 + (_e446 * (_e447 + (0.5f * _e448))));
                param_21 = 1i;
                let _e453 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_20), (&param_21));
                let _e455 = stride;
                let _e457 = depth;
                depth = (_e457 + (_e453.x * _e455));
                let _e459 = stride;
                let _e460 = at;
                at = (_e460 + _e459);
                let _e462 = stride;
                stride = (_e462 * 1.75f);
                let _e464 = p_1;
                let _e465 = l;
                let _e466 = at;
                let _e467 = stride;
                param_22 = (_e464 + (_e465 * (_e466 + (0.5f * _e467))));
                param_23 = 1i;
                let _e472 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_22), (&param_23));
                let _e474 = stride;
                let _e476 = depth;
                depth = (_e476 + (_e472.x * _e474));
                let _e478 = stride;
                let _e479 = at;
                at = (_e479 + _e478);
                let _e481 = stride;
                stride = (_e481 * 1.75f);
            }
            let _e483 = depth;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e483))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e488 = sun;
            let _e489 = beam;
            let _e490 = round_;
            lit = (_e488 * dot(_e489, _e490));
            let _e495 = unnamed.fogData[5i];
            let _e499 = unnamed.fogData[52i];
            let _e503 = here[1u];
            let _e509 = lit;
            lit = (_e509 + ((_e495.xyz + _e499.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e503))))));
            let _e511 = density_1;
            let _e513 = dt;
            pass_ = exp((-(_e511) * _e513));
            let _e516 = clear;
            let _e517 = pass_;
            share = (_e516 * (1f - _e517));
            let _e520 = share;
            let _e521 = lit;
            let _e523 = light;
            light = (_e523 + (_e521 * _e520));
            let _e525 = share;
            let _e526 = p_1;
            let _e527 = (*eye);
            let _e530 = far;
            far = (_e530 + (_e525 * distance(_e526, _e527)));
            let _e532 = pass_;
            let _e533 = clear;
            clear = (_e533 * _e532);
            continue;
        } else {
            break;
        }
        continuing {
            let _e535 = k;
            k = (_e535 + 1i);
        }
    }
    let _e537 = clear;
    cover = (1f - _e537);
    let _e539 = cover;
    if (_e539 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e541 = far;
    let _e542 = cover;
    let _e547 = unnamed.fogData[49i][2u];
    away = ((_e541 / _e542) / _e547);
    let _e549 = away;
    let _e551 = away;
    let _e554 = away;
    seen = (exp(((-6f * _e549) * _e551)) * (1f - smoothstep(0.75f, 1f, _e554)));
    let _e558 = light;
    let _e559 = seen;
    let _e560 = (_e558 * _e559);
    let _e561 = cover;
    let _e562 = seen;
    return vec4<f32>(_e560.x, _e560.y, _e560.z, (1f - (_e561 * _e562)));
}

fn dither_u0028_vf2_u003b(p_2: ptr<function, vec2<f32>>) -> f32 {
    let _e133 = (*p_2);
    return fract((52.982918f * fract(dot(_e133, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_1: ptr<function, vec3<f32>>, ray_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low: f32;
    var high: f32;
    var local_4: vec2<f32>;
    var a: f32;
    var b: f32;

    let _e142 = unnamed.fogData[6i][0u];
    let _e144 = (*eye_1)[1u];
    low = (_e142 - _e144);
    let _e146 = low;
    let _e150 = unnamed.fogData[6i][1u];
    high = (_e146 + _e150);
    let _e153 = (*ray_1)[1u];
    if (abs(_e153) < 0.00001f) {
        let _e156 = low;
        let _e158 = high;
        if ((_e156 < 0f) && (_e158 > 0f)) {
            let _e164 = unnamed.fogData[49i][2u];
            local_4 = vec2<f32>(0f, _e164);
        } else {
            local_4 = vec2<f32>(0f, 0f);
        }
        let _e166 = local_4;
        return _e166;
    }
    let _e167 = low;
    let _e169 = (*ray_1)[1u];
    a = (_e167 / _e169);
    let _e171 = high;
    let _e173 = (*ray_1)[1u];
    b = (_e171 / _e173);
    let _e175 = a;
    let _e176 = b;
    let _e179 = a;
    let _e180 = b;
    let _e185 = unnamed.fogData[49i][2u];
    return vec2<f32>(max(min(_e175, _e176), 0f), min(max(_e179, _e180), _e185));
}

fn shadow_u0028_vf2_u003b(texel: ptr<function, vec2<f32>>) -> vec4<f32> {
    var l_1: vec3<f32>;
    var p_3: vec3<f32>;
    var along: vec3<f32>;
    var part: vec4<f32>;
    var k_1: i32;
    var t_1: vec4<f32>;
    var param_24: vec3<f32>;
    var param_25: i32;
    var param_26: vec3<f32>;
    var param_27: i32;
    var param_28: vec3<f32>;
    var param_29: i32;
    var param_30: vec3<f32>;
    var param_31: i32;

    let _e149 = unnamed.fogData[1i];
    l_1 = normalize(_e149.xyz);
    let _e155 = unnamed.fogData[51i][0u];
    let _e157 = (*texel)[0u];
    let _e161 = unnamed.fogData[51i][2u];
    let _e167 = unnamed.fogData[6i][0u];
    let _e171 = unnamed.fogData[51i][1u];
    let _e173 = (*texel)[1u];
    let _e177 = unnamed.fogData[51i][2u];
    p_3 = vec3<f32>((_e155 + (_e157 / _e161)), _e167, (_e171 + (_e173 / _e177)));
    let _e181 = l_1;
    let _e185 = unnamed.fogData[6i][1u];
    let _e187 = l_1[1u];
    along = (_e181 * (_e185 / _e187));
    part = vec4<f32>(0f, 0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e190 = k_1;
        if (_e190 < 8i) {
            let _e192 = k_1;
            t_1 = ((vec4(f32(_e192)) + vec4<f32>(0.5f, 8.5f, 16.5f, 24.5f)) / vec4(32f));
            let _e198 = p_3;
            let _e199 = along;
            let _e201 = t_1[0u];
            param_24 = (_e198 + (_e199 * _e201));
            param_25 = 1i;
            let _e204 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_24), (&param_25));
            let _e207 = part[0u];
            part[0u] = (_e207 + _e204.x);
            let _e210 = p_3;
            let _e211 = along;
            let _e213 = t_1[1u];
            param_26 = (_e210 + (_e211 * _e213));
            param_27 = 1i;
            let _e216 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_26), (&param_27));
            let _e219 = part[1u];
            part[1u] = (_e219 + _e216.x);
            let _e222 = p_3;
            let _e223 = along;
            let _e225 = t_1[2u];
            param_28 = (_e222 + (_e223 * _e225));
            param_29 = 1i;
            let _e228 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_28), (&param_29));
            let _e231 = part[2u];
            part[2u] = (_e231 + _e228.x);
            let _e234 = p_3;
            let _e235 = along;
            let _e237 = t_1[3u];
            param_30 = (_e234 + (_e235 * _e237));
            param_31 = 1i;
            let _e240 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_30), (&param_31));
            let _e243 = part[3u];
            part[3u] = (_e243 + _e240.x);
            continue;
        } else {
            break;
        }
        continuing {
            let _e246 = k_1;
            k_1 = (_e246 + 1i);
        }
    }
    let _e248 = along;
    let _e251 = part;
    part = (_e251 * (length(_e248) / 32f));
    let _e254 = part[0u];
    let _e256 = part[1u];
    let _e259 = part[2u];
    let _e262 = part[3u];
    let _e265 = part[1u];
    let _e267 = part[2u];
    let _e270 = part[3u];
    let _e273 = part[2u];
    let _e275 = part[3u];
    let _e278 = part[3u];
    return vec4<f32>((((_e254 + _e256) + _e259) + _e262), ((_e265 + _e267) + _e270), (_e273 + _e275), _e278);
}

fn random3_u0028_vi3_u003b_i1_u003b_u1_u003b(cell: ptr<function, vec3<i32>>, cells: ptr<function, i32>, seed: ptr<function, u32>) -> vec3<f32> {
    var v: vec3<u32>;

    let _e136 = (*cell);
    let _e137 = (*cells);
    let _e141 = (*cells);
    let _e145 = (*seed);
    let _e146 = (*seed);
    let _e148 = (*seed);
    v = ((bitcast<vec3<u32>>((_e136 + vec3(_e137))) % vec3(bitcast<u32>(_e141))) + vec3<u32>(_e145, (_e146 * 7u), (_e148 * 13u)));
    let _e152 = v;
    v = ((_e152 * vec3(1664525u)) + vec3(1013904223u));
    let _e158 = v[1u];
    let _e160 = v[2u];
    let _e163 = v[0u];
    v[0u] = (_e163 + (_e158 * _e160));
    let _e167 = v[2u];
    let _e169 = v[0u];
    let _e172 = v[1u];
    v[1u] = (_e172 + (_e167 * _e169));
    let _e176 = v[0u];
    let _e178 = v[1u];
    let _e181 = v[2u];
    v[2u] = (_e181 + (_e176 * _e178));
    let _e184 = v;
    let _e188 = v;
    v = (_e188 ^ (_e184 >> vec3<u32>(vec3(16u))));
    let _e191 = v[1u];
    let _e193 = v[2u];
    let _e196 = v[0u];
    v[0u] = (_e196 + (_e191 * _e193));
    let _e200 = v[2u];
    let _e202 = v[0u];
    let _e205 = v[1u];
    v[1u] = (_e205 + (_e200 * _e202));
    let _e209 = v[0u];
    let _e211 = v[1u];
    let _e214 = v[2u];
    v[2u] = (_e214 + (_e209 * _e211));
    let _e217 = v;
    return (vec3<f32>((_e217 >> vec3<u32>(vec3(8u)))) / vec3(16777216f));
}

fn cellular_u0028_vf3_u003b_i1_u003b_u1_u003b(p_4: ptr<function, vec3<f32>>, cells_1: ptr<function, i32>, seed_1: ptr<function, u32>) -> f32 {
    var home: vec3<i32>;
    var f: vec3<f32>;
    var least: f32;
    var z: i32;
    var y_1: i32;
    var x: i32;
    var side: vec3<i32>;
    var d_1: vec3<f32>;
    var param_32: vec3<i32>;
    var param_33: i32;
    var param_34: u32;

    let _e146 = (*cells_1);
    let _e148 = (*p_4);
    (*p_4) = (_e148 * f32(_e146));
    let _e150 = (*p_4);
    home = vec3<i32>(floor(_e150));
    let _e153 = (*p_4);
    let _e154 = home;
    f = (_e153 - vec3<f32>(_e154));
    least = 1f;
    z = -1i;
    loop {
        let _e157 = z;
        if (_e157 <= 1i) {
            y_1 = -1i;
            loop {
                let _e159 = y_1;
                if (_e159 <= 1i) {
                    x = -1i;
                    loop {
                        let _e161 = x;
                        if (_e161 <= 1i) {
                            let _e163 = x;
                            let _e164 = y_1;
                            let _e165 = z;
                            side = vec3<i32>(_e163, _e164, _e165);
                            let _e167 = side;
                            let _e169 = home;
                            let _e170 = side;
                            param_32 = (_e169 + _e170);
                            let _e172 = (*cells_1);
                            param_33 = _e172;
                            let _e173 = (*seed_1);
                            param_34 = _e173;
                            let _e174 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_32), (&param_33), (&param_34));
                            let _e176 = f;
                            d_1 = ((vec3<f32>(_e167) + _e174) - _e176);
                            let _e178 = least;
                            let _e179 = d_1;
                            let _e180 = d_1;
                            least = min(_e178, dot(_e179, _e180));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e183 = x;
                            x = (_e183 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e185 = y_1;
                    y_1 = (_e185 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e187 = z;
            z = (_e187 + 1i);
        }
    }
    let _e189 = least;
    return (1f - sqrt(_e189));
}

fn gradient_u0028_vf3_u003b_i1_u003b_u1_u003b(p_5: ptr<function, vec3<f32>>, cells_2: ptr<function, i32>, seed_2: ptr<function, u32>) -> f32 {
    var home_1: vec3<i32>;
    var f_1: vec3<f32>;
    var s: vec3<f32>;
    var i: i32;
    var side_1: vec3<i32>;
    var corner: array<f32, 8>;
    var param_35: vec3<i32>;
    var param_36: i32;
    var param_37: u32;

    let _e144 = (*cells_2);
    let _e146 = (*p_5);
    (*p_5) = (_e146 * f32(_e144));
    let _e148 = (*p_5);
    home_1 = vec3<i32>(floor(_e148));
    let _e151 = (*p_5);
    let _e152 = home_1;
    f_1 = (_e151 - vec3<f32>(_e152));
    let _e155 = f_1;
    let _e156 = f_1;
    let _e158 = f_1;
    let _e160 = f_1;
    let _e161 = f_1;
    s = (((_e155 * _e156) * _e158) * ((_e160 * ((_e161 * 6f) - vec3(15f))) + vec3(10f)));
    i = 0i;
    loop {
        let _e169 = i;
        if (_e169 < 8i) {
            let _e171 = i;
            let _e173 = i;
            let _e177 = i;
            side_1 = vec3<i32>((_e171 & 1i), ((_e173 >> u32(1i)) & 1i), (_e177 >> u32(2i)));
            let _e181 = i;
            let _e182 = home_1;
            let _e183 = side_1;
            param_35 = (_e182 + _e183);
            let _e185 = (*cells_2);
            param_36 = _e185;
            let _e186 = (*seed_2);
            param_37 = _e186;
            let _e187 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_35), (&param_36), (&param_37));
            let _e191 = f_1;
            let _e192 = side_1;
            corner[_e181] = dot(((_e187 * 2f) - vec3(1f)), (_e191 - vec3<f32>(_e192)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e197 = i;
            i = (_e197 + 1i);
        }
    }
    let _e200 = corner[0i];
    let _e202 = corner[1i];
    let _e204 = s[0u];
    let _e207 = corner[2i];
    let _e209 = corner[3i];
    let _e211 = s[0u];
    let _e214 = s[1u];
    let _e217 = corner[4i];
    let _e219 = corner[5i];
    let _e221 = s[0u];
    let _e224 = corner[6i];
    let _e226 = corner[7i];
    let _e228 = s[0u];
    let _e231 = s[1u];
    let _e234 = s[2u];
    return mix(mix(mix(_e200, _e202, _e204), mix(_e207, _e209, _e211), _e214), mix(mix(_e217, _e219, _e221), mix(_e224, _e226, _e228), _e231), _e234);
}

fn noise_u0028_vf3_u003b(p_6: ptr<function, vec3<f32>>) -> vec4<f32> {
    var smooth1_: f32;
    var param_38: vec3<f32>;
    var param_39: i32;
    var param_40: u32;
    var param_41: vec3<f32>;
    var param_42: i32;
    var param_43: u32;
    var param_44: vec3<f32>;
    var param_45: i32;
    var param_46: u32;
    var round1_: f32;
    var param_47: vec3<f32>;
    var param_48: i32;
    var param_49: u32;
    var param_50: vec3<f32>;
    var param_51: i32;
    var param_52: u32;
    var param_53: vec3<f32>;
    var param_54: i32;
    var param_55: u32;
    var wear: f32;
    var param_56: vec3<f32>;
    var param_57: i32;
    var param_58: u32;
    var param_59: vec3<f32>;
    var param_60: i32;
    var param_61: u32;
    var param_62: vec3<f32>;
    var param_63: i32;
    var param_64: u32;
    var place_1: f32;
    var param_65: vec3<f32>;
    var param_66: i32;
    var param_67: u32;
    var param_68: vec3<f32>;
    var param_69: i32;
    var param_70: u32;
    var mass: f32;
    var shape: f32;
    var param_71: vec3<i32>;
    var param_72: i32;
    var param_73: u32;

    let _e175 = (*p_6);
    param_38 = _e175;
    param_39 = 4i;
    param_40 = 3u;
    let _e176 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_38), (&param_39), (&param_40));
    let _e177 = (*p_6);
    param_41 = _e177;
    param_42 = 8i;
    param_43 = 5u;
    let _e178 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_41), (&param_42), (&param_43));
    let _e181 = (*p_6);
    param_44 = _e181;
    param_45 = 16i;
    param_46 = 7u;
    let _e182 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_44), (&param_45), (&param_46));
    smooth1_ = ((_e176 + (0.5f * _e178)) + (0.25f * _e182));
    let _e185 = (*p_6);
    param_47 = _e185;
    param_48 = 4i;
    param_49 = 11u;
    let _e186 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_47), (&param_48), (&param_49));
    let _e188 = (*p_6);
    param_50 = _e188;
    param_51 = 8i;
    param_52 = 13u;
    let _e189 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_50), (&param_51), (&param_52));
    let _e192 = (*p_6);
    param_53 = _e192;
    param_54 = 16i;
    param_55 = 17u;
    let _e193 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_53), (&param_54), (&param_55));
    round1_ = (((0.625f * _e186) + (0.25f * _e189)) + (0.125f * _e193));
    let _e196 = (*p_6);
    param_56 = _e196;
    param_57 = 6i;
    param_58 = 19u;
    let _e197 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_56), (&param_57), (&param_58));
    let _e199 = (*p_6);
    param_59 = _e199;
    param_60 = 12i;
    param_61 = 23u;
    let _e200 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_59), (&param_60), (&param_61));
    let _e203 = (*p_6);
    param_62 = _e203;
    param_63 = 24i;
    param_64 = 29u;
    let _e204 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_62), (&param_63), (&param_64));
    wear = (((0.55f * _e197) + (0.3f * _e200)) + (0.15f * _e204));
    let _e207 = (*p_6);
    param_65 = _e207;
    param_66 = 4i;
    param_67 = 31u;
    let _e208 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_65), (&param_66), (&param_67));
    let _e209 = (*p_6);
    param_68 = _e209;
    param_69 = 8i;
    param_70 = 37u;
    let _e210 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_68), (&param_69), (&param_70));
    place_1 = (_e208 + (0.35f * _e210));
    let _e213 = smooth1_;
    mass = clamp((0.5f + (0.75f * _e213)), 0f, 1f);
    let _e217 = round1_;
    let _e218 = mass;
    shape = clamp(((mix(_e217, 1f, (_e218 * 0.55f)) - 0.35f) / 0.6f), 0f, 1f);
    let _e224 = shape;
    let _e225 = wear;
    let _e229 = (*p_6);
    param_71 = vec3<i32>((_e229 * 64f));
    param_72 = 64i;
    param_73 = 41u;
    let _e232 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_71), (&param_72), (&param_73));
    let _e234 = place_1;
    return vec4<f32>(_e224, clamp(((_e225 - 0.15f) / 0.7f), 0f, 1f), _e232.x, clamp((0.5f + (0.8f * _e234)), 0f, 1f));
}

fn main_1() {
    var at_1: vec2<i32>;
    var slice: vec2<i32>;
    var param_74: vec3<f32>;
    var param_75: vec2<f32>;
    var part_1: i32;
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var far_1: vec4<f32>;
    var eye_2: vec3<f32>;
    var ray_2: vec3<f32>;
    var span_1: vec2<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var seen_1: bool;
    var y_2: i32;
    var row: i32;
    var x_1: vec4<i32>;
    var depths: vec4<f32>;
    var i_1: i32;
    var hit: vec4<f32>;
    var local_5: vec4<f32>;
    var param_78: vec2<f32>;
    var param_79: vec3<f32>;
    var param_80: vec3<f32>;
    var param_81: vec2<f32>;
    var param_82: f32;

    let _e162 = unnamed.fogData[52i][3u];
    if (i32(_e162) == 0i) {
        let _e165 = gl_FragCoord_1;
        at_1 = vec2<i32>(_e165.xy);
        let _e168 = at_1;
        slice = (_e168 >> vec2<u32>(vec2(6i)));
        let _e172 = at_1;
        let _e175 = vec2<f32>((_e172 & vec2(63i)));
        let _e177 = slice[1u];
        let _e180 = slice[0u];
        param_74 = ((vec3<f32>(_e175.x, _e175.y, f32(((_e177 * 8i) + _e180))) + vec3(0.5f)) / vec3(64f));
        let _e190 = noise_u0028_vf3_u003b((&param_74));
        pixel = _e190;
        return;
    }
    let _e194 = unnamed.fogData[52i][3u];
    if (i32(_e194) == 1i) {
        let _e197 = gl_FragCoord_1;
        param_75 = _e197.xy;
        let _e199 = shadow_u0028_vf2_u003b((&param_75));
        pixel = _e199;
        return;
    }
    let _e203 = unnamed.fogData[50i][2u];
    part_1 = select(2i, 4i, (_e203 > 0f));
    let _e206 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e206);
    let _e208 = part_1;
    let _e209 = gl_FragCoord_1;
    texel_1 = (vec2(_e208) * vec2<i32>(_e209.xy));
    let _e214 = texel_1;
    let _e216 = part_1;
    let _e221 = size;
    ndc = ((((vec2<f32>(_e214) + vec2((0.5f * f32(_e216)))) / vec2<f32>(_e221)) * 2f) - vec2(1f));
    let _e228 = ndc[1u];
    ndc[1u] = -(_e228);
    let _e233 = unnamed.fogMatrices[0i];
    let _e234 = ndc;
    far_1 = (_e233 * vec4<f32>(_e234.x, _e234.y, 0f, 1f));
    let _e241 = unnamed.fogData[0i];
    eye_2 = _e241.xyz;
    let _e243 = far_1;
    let _e246 = far_1[3u];
    let _e249 = eye_2;
    ray_2 = normalize(((_e243.xyz / vec3(_e246)) - _e249));
    let _e252 = eye_2;
    param_76 = _e252;
    let _e253 = ray_2;
    param_77 = _e253;
    let _e254 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_76), (&param_77));
    span_1 = _e254;
    let _e256 = span_1[1u];
    let _e258 = span_1[0u];
    if (_e256 <= _e258) {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    seen_1 = false;
    y_2 = -4i;
    loop {
        let _e260 = y_2;
        let _e262 = seen_1;
        if ((_e260 <= 5i) && !(_e262)) {
            let _e266 = texel_1[1u];
            let _e267 = y_2;
            let _e268 = part_1;
            let _e273 = size[1u];
            row = clamp((_e266 + ((_e267 * _e268) / 2i)), 0i, (_e273 - 1i));
            let _e277 = texel_1[0u];
            let _e278 = part_1;
            let _e286 = size[0u];
            x_1 = clamp((vec4(_e277) + ((vec4<i32>(-4i, -1i, 2i, 5i) * vec4(_e278)) / vec4(2i))), vec4(0i), vec4((_e286 - 1i)));
            let _e292 = x_1[0u];
            let _e293 = row;
            let _e295 = textureLoad(sceneDepthTexture, vec2<i32>(_e292, _e293), 0i);
            let _e298 = x_1[1u];
            let _e299 = row;
            let _e301 = textureLoad(sceneDepthTexture, vec2<i32>(_e298, _e299), 0i);
            let _e304 = x_1[2u];
            let _e305 = row;
            let _e307 = textureLoad(sceneDepthTexture, vec2<i32>(_e304, _e305), 0i);
            let _e310 = x_1[3u];
            let _e311 = row;
            let _e313 = textureLoad(sceneDepthTexture, vec2<i32>(_e310, _e311), 0i);
            depths = vec4<f32>(_e295.x, _e301.x, _e307.x, _e313.x);
            let _e316 = depths;
            seen_1 = any((_e316 <= vec4<f32>(0f, 0f, 0f, 0f)));
            i_1 = 0i;
            loop {
                let _e319 = i_1;
                let _e321 = seen_1;
                if ((_e319 < 4i) && !(_e321)) {
                    let _e326 = unnamed.fogMatrices[0i];
                    let _e327 = ndc;
                    let _e328 = i_1;
                    let _e330 = depths[_e328];
                    hit = (_e326 * vec4<f32>(_e327.x, _e327.y, _e330, 1f));
                    let _e335 = hit;
                    let _e338 = hit[3u];
                    let _e341 = eye_2;
                    let _e343 = ray_2;
                    let _e346 = span_1[1u];
                    seen_1 = (dot(((_e335.xyz / vec3(_e338)) - _e341), _e343) >= _e346);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e348 = i_1;
                    i_1 = (_e348 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e350 = y_2;
            y_2 = (_e350 + 3i);
        }
    }
    let _e352 = seen_1;
    if _e352 {
        let _e353 = gl_FragCoord_1;
        param_78 = _e353.xy;
        let _e355 = dither_u0028_vf2_u003b((&param_78));
        let _e359 = unnamed.fogData[52i][3u];
        let _e363 = eye_2;
        param_79 = _e363;
        let _e364 = ray_2;
        param_80 = _e364;
        let _e365 = span_1;
        param_81 = _e365;
        param_82 = fract((_e355 + fract(_e359)));
        let _e366 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_79), (&param_80), (&param_81), (&param_82));
        local_5 = _e366;
    } else {
        local_5 = vec4<f32>(0f, 0f, 0f, -10000f);
    }
    let _e367 = local_5;
    pixel = _e367;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
