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

    let _e146 = (*p)[1u];
    let _e150 = unnamed.fogData[6i][0u];
    let _e155 = unnamed.fogData[6i][1u];
    h = ((_e146 - _e150) / _e155);
    let _e157 = h;
    let _e159 = h;
    if ((_e157 <= 0f) || (_e159 >= 1f)) {
        return vec2<f32>(0f, 0f);
    }
    let _e163 = (*p)[0u];
    let _e167 = unnamed.fogData[7i][0u];
    let _e170 = (*p)[1u];
    let _e174 = unnamed.fogData[6i][0u];
    let _e177 = (*p)[2u];
    let _e181 = unnamed.fogData[7i][1u];
    let _e187 = unnamed.fogData[7i][2u];
    q = (vec3<f32>((_e163 - _e167), (_e170 - _e174), (_e177 - _e181)) / vec3(_e187));
    let _e190 = q;
    let _e192 = (_e190.xz * 0.23f);
    let _e196 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e192.x, _e192.y, 0.13f), 0f);
    let _e199 = q;
    let _e202 = ((mat2x2<f32>(vec2<f32>(0.8f, 0.6f), vec2<f32>(-0.6f, 0.8f)) * _e199.xz) * 0.57f);
    let _e206 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e202.x, _e202.y, 0.71f), 0f);
    field = ((0.62f * _e196.w) + (0.38f * _e206.w));
    let _e210 = field;
    let _e214 = unnamed.fogData[50i][0u];
    let _e219 = unnamed.fogData[50i][1u];
    place = clamp(((_e210 - _e214) * _e219), 0f, 1f);
    let _e222 = place;
    if (_e222 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e224 = place;
    let _e228 = unnamed.fogData[49i][0u];
    top = (0.25f + (_e224 * mix(0.25f, 0.75f, _e228)));
    let _e232 = h;
    let _e233 = top;
    y = (_e232 / _e233);
    let _e235 = y;
    if (_e235 >= 1f) {
        return vec2<f32>(0f, 0f);
    }
    let _e240 = unnamed.fogData[49i][0u];
    let _e242 = h;
    spread = (smoothstep(0.55f, 1f, _e240) * smoothstep(0.6f, 0.85f, _e242));
    let _e245 = h;
    let _e249 = unnamed.fogData[49i][0u];
    let _e254 = unnamed.fogData[49i][0u];
    let _e256 = q;
    let _e258 = (_e256.xz * 0.9f);
    let _e262 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, vec3<f32>(_e258.x, _e258.y, 0.37f), 0f);
    fold = (_e245 - (((0.1f * _e249) * _e254) * _e262.x));
    let _e266 = place;
    let _e268 = spread;
    let _e269 = place;
    let _e272 = y;
    let _e273 = y;
    let _e280 = unnamed.fogData[49i][0u];
    let _e285 = unnamed.fogData[49i][0u];
    let _e288 = fold;
    body = ((mix(sqrt(_e266), 1f, (_e268 * _e269)) * (1f - (_e272 * _e273))) * smoothstep(0f, (0.05f + ((0.12f * _e280) * _e285)), _e288));
    let _e291 = body;
    if (_e291 <= 0.05f) {
        return vec2<f32>(0f, 0f);
    }
    let _e296 = unnamed.fogData[49i][1u];
    let _e299 = q[1u];
    q[1u] = (_e299 - (0.1f * _e296));
    let _e302 = body;
    let _e303 = q;
    let _e305 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e303 * 0.62f), 0f);
    left = (_e302 - (0.7f * (1f - _e305.x)));
    let _e310 = left;
    if (_e310 <= 0f) {
        return vec2<f32>(0f, 0f);
    }
    let _e312 = (*detail);
    if (_e312 > 0i) {
        let _e314 = (*detail);
        if (_e314 > 1i) {
            let _e316 = q;
            let _e318 = textureSampleLevel(cloudNoiseTexture, cloudNoiseSampler, (_e316 * vec3<f32>(2.3f, 2.7f, 2.3f)), 0f);
            local = (1f - _e318.y);
        } else {
            local = 0.45f;
        }
        let _e321 = local;
        let _e323 = left;
        left = (_e323 - (0.3f * _e321));
    }
    let _e328 = unnamed.fogData[6i][3u];
    let _e329 = left;
    let _e336 = unnamed.fogData[49i][0u];
    let _e339 = h;
    density = ((_e328 * clamp((7f * _e329), 0f, 1f)) * mix((0.6f - (0.35f * _e336)), 1f, smoothstep(0f, 0.3f, _e339)));
    let _e343 = density;
    let _e348 = unnamed.fogData[6i][3u];
    let _e352 = unnamed.fogData[6i][1u];
    let _e354 = top;
    let _e355 = h;
    let _e358 = place;
    return vec2<f32>(max(_e343, 0f), (((_e348 * _e352) * (_e354 - _e355)) * _e358));
}

fn cloudPhase_u0028_f1_u003b_f1_u003b(g: ptr<function, f32>, c: ptr<function, f32>) -> f32 {
    var d: f32;

    let _e134 = (*g);
    let _e135 = (*g);
    let _e138 = (*g);
    let _e140 = (*c);
    d = ((1f + (_e134 * _e135)) - ((2f * _e138) * _e140));
    let _e143 = (*g);
    let _e144 = (*g);
    let _e147 = d;
    let _e149 = d;
    return ((1f - (_e143 * _e144)) / ((12.566371f * _e147) * sqrt(_e149)));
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

    let _e193 = unnamed.fogData[1i];
    let _e197 = unnamed.fogData[1i];
    if (dot(_e193.xyz, _e197.xyz) > 0.000000000001f) {
        let _e203 = unnamed.fogData[1i];
        local_1 = normalize(_e203.xyz);
    } else {
        local_1 = vec3<f32>(0f, 0f, 0f);
    }
    let _e206 = local_1;
    l = _e206;
    let _e210 = unnamed.fogData[4i][2u];
    steps = floor((24f + (2f * _e210)));
    let _e214 = (*ray);
    let _e215 = l;
    facing = dot(_e214, _e215);
    let _e218 = l[1u];
    if (_e218 > 0f) {
        let _e223 = unnamed.fogData[4i][0u];
        let _e227 = unnamed.fogData[48i];
        let _e231 = l[1u];
        local_2 = ((_e227.xyz * (3.1415927f * _e223)) * smoothstep(0f, 0.02f, _e231));
    } else {
        local_2 = vec3<f32>(0f, 0f, 0f);
    }
    let _e234 = local_2;
    sun = _e234;
    let _e236 = (*span)[1u];
    let _e238 = (*span)[0u];
    reach = (_e236 - _e238);
    let _e241 = (*span)[1u];
    let _e243 = (*span)[0u];
    let _e245 = (*span)[1u];
    ratio = clamp((_e241 / max(_e243, (0.02f * _e245))), 1.01f, 50f);
    let _e251 = (*span)[0u];
    let _e252 = reach;
    let _e253 = ratio;
    behind = (_e251 - (_e252 / (_e253 - 1f)));
    let _e257 = ratio;
    let _e258 = steps;
    grow = (pow(_e257, (1f / _e258)) - 1f);
    let _e263 = (*span)[0u];
    let _e264 = (*offset);
    let _e266 = (*span)[0u];
    let _e267 = behind;
    let _e270 = grow;
    t = (_e263 + ((_e264 * (_e266 - _e267)) * _e270));
    inside = 0i;
    light = vec3<f32>(0f, 0f, 0f);
    clear = 1f;
    far = 0f;
    param = 0.78f;
    let _e273 = facing;
    param_1 = _e273;
    let _e274 = cloudPhase_u0028_f1_u003b_f1_u003b((&param), (&param_1));
    param_2 = -0.25f;
    let _e276 = facing;
    param_3 = _e276;
    let _e277 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_2), (&param_3));
    param_4 = 0.4f;
    let _e280 = facing;
    param_5 = _e280;
    let _e281 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_4), (&param_5));
    param_6 = -0.12f;
    let _e283 = facing;
    param_7 = _e283;
    let _e284 = cloudPhase_u0028_f1_u003b_f1_u003b((&param_6), (&param_7));
    round_ = vec3<f32>(((0.68f * _e274) + (0.32f * _e277)), ((0.68f * _e281) + (0.32f * _e284)), 0.07957747f);
    k = 0i;
    loop {
        let _e288 = k;
        if (_e288 < 640i) {
            let _e290 = t;
            let _e292 = (*span)[1u];
            let _e294 = clear;
            if ((_e290 >= _e292) || (_e294 < 0.01f)) {
                break;
            }
            let _e297 = t;
            let _e298 = behind;
            let _e300 = grow;
            dt = ((_e297 - _e298) * _e300);
            let _e302 = (*eye);
            let _e303 = (*ray);
            let _e304 = t;
            p_1 = (_e302 + (_e303 * _e304));
            let _e307 = inside;
            if (_e307 == 0i) {
                let _e309 = p_1;
                param_8 = _e309;
                param_9 = 0i;
                let _e310 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_8), (&param_9));
                if (_e310.x <= 0f) {
                    let _e313 = dt;
                    let _e314 = t;
                    t = (_e314 + _e313);
                } else {
                    inside = 8i;
                    let _e316 = t;
                    let _e317 = dt;
                    let _e321 = (*span)[0u];
                    let _e322 = (*offset);
                    let _e324 = dt;
                    t = max((_e316 - (0.75f * _e317)), (_e321 + ((_e322 * 0.25f) * _e324)));
                }
                continue;
            }
            let _e328 = dt;
            let _e331 = (*span)[1u];
            let _e332 = t;
            dt = min((0.25f * _e328), (_e331 - _e332));
            let _e335 = t;
            let _e336 = behind;
            let _e339 = grow;
            let _e341 = t;
            t = (_e341 + ((0.25f * (_e335 - _e336)) * _e339));
            let _e343 = p_1;
            param_10 = _e343;
            param_11 = 2i;
            let _e344 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_10), (&param_11));
            here = _e344;
            let _e346 = here[0u];
            density_1 = _e346;
            let _e347 = density_1;
            if (_e347 > 0f) {
                local_3 = 8i;
            } else {
                let _e349 = inside;
                local_3 = (_e349 - 1i);
            }
            let _e351 = local_3;
            inside = _e351;
            let _e352 = density_1;
            if (_e352 <= 0f) {
                continue;
            }
            depth = 0f;
            at = 0f;
            let _e357 = unnamed.fogData[6i][1u];
            stride = (0.035f * _e357);
            let _e360 = sun[0u];
            let _e362 = sun[1u];
            let _e365 = sun[2u];
            if (((_e360 + _e362) + _e365) > 0f) {
                let _e368 = p_1;
                let _e369 = l;
                let _e370 = at;
                let _e371 = stride;
                param_12 = (_e368 + (_e369 * (_e370 + (0.5f * _e371))));
                param_13 = 2i;
                let _e376 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_12), (&param_13));
                let _e378 = stride;
                let _e380 = depth;
                depth = (_e380 + (_e376.x * _e378));
                let _e382 = stride;
                let _e383 = at;
                at = (_e383 + _e382);
                let _e385 = stride;
                stride = (_e385 * 1.75f);
                let _e387 = p_1;
                let _e388 = l;
                let _e389 = at;
                let _e390 = stride;
                param_14 = (_e387 + (_e388 * (_e389 + (0.5f * _e390))));
                param_15 = 2i;
                let _e395 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_14), (&param_15));
                let _e397 = stride;
                let _e399 = depth;
                depth = (_e399 + (_e395.x * _e397));
                let _e401 = stride;
                let _e402 = at;
                at = (_e402 + _e401);
                let _e404 = stride;
                stride = (_e404 * 1.75f);
                let _e406 = p_1;
                let _e407 = l;
                let _e408 = at;
                let _e409 = stride;
                param_16 = (_e406 + (_e407 * (_e408 + (0.5f * _e409))));
                param_17 = 1i;
                let _e414 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_16), (&param_17));
                let _e416 = stride;
                let _e418 = depth;
                depth = (_e418 + (_e414.x * _e416));
                let _e420 = stride;
                let _e421 = at;
                at = (_e421 + _e420);
                let _e423 = stride;
                stride = (_e423 * 1.75f);
                let _e425 = p_1;
                let _e426 = l;
                let _e427 = at;
                let _e428 = stride;
                param_18 = (_e425 + (_e426 * (_e427 + (0.5f * _e428))));
                param_19 = 1i;
                let _e433 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_18), (&param_19));
                let _e435 = stride;
                let _e437 = depth;
                depth = (_e437 + (_e433.x * _e435));
                let _e439 = stride;
                let _e440 = at;
                at = (_e440 + _e439);
                let _e442 = stride;
                stride = (_e442 * 1.75f);
                let _e444 = p_1;
                let _e445 = l;
                let _e446 = at;
                let _e447 = stride;
                param_20 = (_e444 + (_e445 * (_e446 + (0.5f * _e447))));
                param_21 = 1i;
                let _e452 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_20), (&param_21));
                let _e454 = stride;
                let _e456 = depth;
                depth = (_e456 + (_e452.x * _e454));
                let _e458 = stride;
                let _e459 = at;
                at = (_e459 + _e458);
                let _e461 = stride;
                stride = (_e461 * 1.75f);
                let _e463 = p_1;
                let _e464 = l;
                let _e465 = at;
                let _e466 = stride;
                param_22 = (_e463 + (_e464 * (_e465 + (0.5f * _e466))));
                param_23 = 1i;
                let _e471 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_22), (&param_23));
                let _e473 = stride;
                let _e475 = depth;
                depth = (_e475 + (_e471.x * _e473));
                let _e477 = stride;
                let _e478 = at;
                at = (_e478 + _e477);
                let _e480 = stride;
                stride = (_e480 * 1.75f);
            }
            let _e482 = depth;
            beam = (exp((vec3<f32>(1f, 0.3f, 0.08f) * -(_e482))) * vec3<f32>(0.8f, 0.75f, 0.55f));
            let _e487 = sun;
            let _e488 = beam;
            let _e489 = round_;
            lit = (_e487 * dot(_e488, _e489));
            let _e494 = unnamed.fogData[5i];
            let _e498 = unnamed.fogData[52i];
            let _e502 = here[1u];
            let _e508 = lit;
            lit = (_e508 + ((_e494.xyz + _e498.xyz) * (0.3f + (1.2f / (1f + (0.11f * _e502))))));
            let _e510 = density_1;
            let _e512 = dt;
            pass_ = exp((-(_e510) * _e512));
            let _e515 = clear;
            let _e516 = pass_;
            share = (_e515 * (1f - _e516));
            let _e519 = share;
            let _e520 = lit;
            let _e522 = light;
            light = (_e522 + (_e520 * _e519));
            let _e524 = share;
            let _e525 = p_1;
            let _e526 = (*eye);
            let _e529 = far;
            far = (_e529 + (_e524 * distance(_e525, _e526)));
            let _e531 = pass_;
            let _e532 = clear;
            clear = (_e532 * _e531);
            continue;
        } else {
            break;
        }
        continuing {
            let _e534 = k;
            k = (_e534 + 1i);
        }
    }
    let _e536 = clear;
    cover = (1f - _e536);
    let _e538 = cover;
    if (_e538 < 0.0001f) {
        return vec4<f32>(0f, 0f, 0f, 1f);
    }
    let _e540 = far;
    let _e541 = cover;
    let _e546 = unnamed.fogData[49i][2u];
    away = ((_e540 / _e541) / _e546);
    let _e548 = away;
    let _e550 = away;
    let _e553 = away;
    seen = (exp(((-6f * _e548) * _e550)) * (1f - smoothstep(0.75f, 1f, _e553)));
    let _e557 = light;
    let _e558 = seen;
    let _e559 = (_e557 * _e558);
    let _e560 = cover;
    let _e561 = seen;
    return vec4<f32>(_e559.x, _e559.y, _e559.z, (1f - (_e560 * _e561)));
}

fn dither_u0028_vf2_u003b(p_2: ptr<function, vec2<f32>>) -> f32 {
    let _e132 = (*p_2);
    return fract((52.982918f * fract(dot(_e132, vec2<f32>(0.06711056f, 0.00583715f)))));
}

fn cloudSpan_u0028_vf3_u003b_vf3_u003b(eye_1: ptr<function, vec3<f32>>, ray_1: ptr<function, vec3<f32>>) -> vec2<f32> {
    var low: f32;
    var high: f32;
    var local_4: vec2<f32>;
    var a: f32;
    var b: f32;

    let _e141 = unnamed.fogData[6i][0u];
    let _e143 = (*eye_1)[1u];
    low = (_e141 - _e143);
    let _e145 = low;
    let _e149 = unnamed.fogData[6i][1u];
    high = (_e145 + _e149);
    let _e152 = (*ray_1)[1u];
    if (abs(_e152) < 0.00001f) {
        let _e155 = low;
        let _e157 = high;
        if ((_e155 < 0f) && (_e157 > 0f)) {
            let _e163 = unnamed.fogData[49i][2u];
            local_4 = vec2<f32>(0f, _e163);
        } else {
            local_4 = vec2<f32>(0f, 0f);
        }
        let _e165 = local_4;
        return _e165;
    }
    let _e166 = low;
    let _e168 = (*ray_1)[1u];
    a = (_e166 / _e168);
    let _e170 = high;
    let _e172 = (*ray_1)[1u];
    b = (_e170 / _e172);
    let _e174 = a;
    let _e175 = b;
    let _e178 = a;
    let _e179 = b;
    let _e184 = unnamed.fogData[49i][2u];
    return vec2<f32>(max(min(_e174, _e175), 0f), min(max(_e178, _e179), _e184));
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

    let _e148 = unnamed.fogData[1i];
    l_1 = normalize(_e148.xyz);
    let _e154 = unnamed.fogData[51i][0u];
    let _e156 = (*texel)[0u];
    let _e160 = unnamed.fogData[51i][2u];
    let _e166 = unnamed.fogData[6i][0u];
    let _e170 = unnamed.fogData[51i][1u];
    let _e172 = (*texel)[1u];
    let _e176 = unnamed.fogData[51i][2u];
    p_3 = vec3<f32>((_e154 + (_e156 / _e160)), _e166, (_e170 + (_e172 / _e176)));
    let _e180 = l_1;
    let _e184 = unnamed.fogData[6i][1u];
    let _e186 = l_1[1u];
    along = (_e180 * (_e184 / _e186));
    part = vec4<f32>(0f, 0f, 0f, 0f);
    k_1 = 0i;
    loop {
        let _e189 = k_1;
        if (_e189 < 8i) {
            let _e191 = k_1;
            t_1 = ((vec4(f32(_e191)) + vec4<f32>(0.5f, 8.5f, 16.5f, 24.5f)) / vec4(32f));
            let _e197 = p_3;
            let _e198 = along;
            let _e200 = t_1[0u];
            param_24 = (_e197 + (_e198 * _e200));
            param_25 = 1i;
            let _e203 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_24), (&param_25));
            let _e206 = part[0u];
            part[0u] = (_e206 + _e203.x);
            let _e209 = p_3;
            let _e210 = along;
            let _e212 = t_1[1u];
            param_26 = (_e209 + (_e210 * _e212));
            param_27 = 1i;
            let _e215 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_26), (&param_27));
            let _e218 = part[1u];
            part[1u] = (_e218 + _e215.x);
            let _e221 = p_3;
            let _e222 = along;
            let _e224 = t_1[2u];
            param_28 = (_e221 + (_e222 * _e224));
            param_29 = 1i;
            let _e227 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_28), (&param_29));
            let _e230 = part[2u];
            part[2u] = (_e230 + _e227.x);
            let _e233 = p_3;
            let _e234 = along;
            let _e236 = t_1[3u];
            param_30 = (_e233 + (_e234 * _e236));
            param_31 = 1i;
            let _e239 = cloudDensity_u0028_vf3_u003b_i1_u003b((&param_30), (&param_31));
            let _e242 = part[3u];
            part[3u] = (_e242 + _e239.x);
            continue;
        } else {
            break;
        }
        continuing {
            let _e245 = k_1;
            k_1 = (_e245 + 1i);
        }
    }
    let _e247 = along;
    let _e250 = part;
    part = (_e250 * (length(_e247) / 32f));
    let _e253 = part[0u];
    let _e255 = part[1u];
    let _e258 = part[2u];
    let _e261 = part[3u];
    let _e264 = part[1u];
    let _e266 = part[2u];
    let _e269 = part[3u];
    let _e272 = part[2u];
    let _e274 = part[3u];
    let _e277 = part[3u];
    return vec4<f32>((((_e253 + _e255) + _e258) + _e261), ((_e264 + _e266) + _e269), (_e272 + _e274), _e277);
}

fn random3_u0028_vi3_u003b_i1_u003b_u1_u003b(cell: ptr<function, vec3<i32>>, cells: ptr<function, i32>, seed: ptr<function, u32>) -> vec3<f32> {
    var v: vec3<u32>;

    let _e135 = (*cell);
    let _e136 = (*cells);
    let _e140 = (*cells);
    let _e144 = (*seed);
    let _e145 = (*seed);
    let _e147 = (*seed);
    v = ((bitcast<vec3<u32>>((_e135 + vec3(_e136))) % vec3(bitcast<u32>(_e140))) + vec3<u32>(_e144, (_e145 * 7u), (_e147 * 13u)));
    let _e151 = v;
    v = ((_e151 * vec3(1664525u)) + vec3(1013904223u));
    let _e157 = v[1u];
    let _e159 = v[2u];
    let _e162 = v[0u];
    v[0u] = (_e162 + (_e157 * _e159));
    let _e166 = v[2u];
    let _e168 = v[0u];
    let _e171 = v[1u];
    v[1u] = (_e171 + (_e166 * _e168));
    let _e175 = v[0u];
    let _e177 = v[1u];
    let _e180 = v[2u];
    v[2u] = (_e180 + (_e175 * _e177));
    let _e183 = v;
    let _e187 = v;
    v = (_e187 ^ (_e183 >> vec3<u32>(vec3(16u))));
    let _e190 = v[1u];
    let _e192 = v[2u];
    let _e195 = v[0u];
    v[0u] = (_e195 + (_e190 * _e192));
    let _e199 = v[2u];
    let _e201 = v[0u];
    let _e204 = v[1u];
    v[1u] = (_e204 + (_e199 * _e201));
    let _e208 = v[0u];
    let _e210 = v[1u];
    let _e213 = v[2u];
    v[2u] = (_e213 + (_e208 * _e210));
    let _e216 = v;
    return (vec3<f32>((_e216 >> vec3<u32>(vec3(8u)))) / vec3(16777216f));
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

    let _e145 = (*cells_1);
    let _e147 = (*p_4);
    (*p_4) = (_e147 * f32(_e145));
    let _e149 = (*p_4);
    home = vec3<i32>(floor(_e149));
    let _e152 = (*p_4);
    let _e153 = home;
    f = (_e152 - vec3<f32>(_e153));
    least = 1f;
    z = -1i;
    loop {
        let _e156 = z;
        if (_e156 <= 1i) {
            y_1 = -1i;
            loop {
                let _e158 = y_1;
                if (_e158 <= 1i) {
                    x = -1i;
                    loop {
                        let _e160 = x;
                        if (_e160 <= 1i) {
                            let _e162 = x;
                            let _e163 = y_1;
                            let _e164 = z;
                            side = vec3<i32>(_e162, _e163, _e164);
                            let _e166 = side;
                            let _e168 = home;
                            let _e169 = side;
                            param_32 = (_e168 + _e169);
                            let _e171 = (*cells_1);
                            param_33 = _e171;
                            let _e172 = (*seed_1);
                            param_34 = _e172;
                            let _e173 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_32), (&param_33), (&param_34));
                            let _e175 = f;
                            d_1 = ((vec3<f32>(_e166) + _e173) - _e175);
                            let _e177 = least;
                            let _e178 = d_1;
                            let _e179 = d_1;
                            least = min(_e177, dot(_e178, _e179));
                            continue;
                        } else {
                            break;
                        }
                        continuing {
                            let _e182 = x;
                            x = (_e182 + 1i);
                        }
                    }
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e184 = y_1;
                    y_1 = (_e184 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e186 = z;
            z = (_e186 + 1i);
        }
    }
    let _e188 = least;
    return (1f - sqrt(_e188));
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

    let _e143 = (*cells_2);
    let _e145 = (*p_5);
    (*p_5) = (_e145 * f32(_e143));
    let _e147 = (*p_5);
    home_1 = vec3<i32>(floor(_e147));
    let _e150 = (*p_5);
    let _e151 = home_1;
    f_1 = (_e150 - vec3<f32>(_e151));
    let _e154 = f_1;
    let _e155 = f_1;
    let _e157 = f_1;
    let _e159 = f_1;
    let _e160 = f_1;
    s = (((_e154 * _e155) * _e157) * ((_e159 * ((_e160 * 6f) - vec3(15f))) + vec3(10f)));
    i = 0i;
    loop {
        let _e168 = i;
        if (_e168 < 8i) {
            let _e170 = i;
            let _e172 = i;
            let _e176 = i;
            side_1 = vec3<i32>((_e170 & 1i), ((_e172 >> u32(1i)) & 1i), (_e176 >> u32(2i)));
            let _e180 = i;
            let _e181 = home_1;
            let _e182 = side_1;
            param_35 = (_e181 + _e182);
            let _e184 = (*cells_2);
            param_36 = _e184;
            let _e185 = (*seed_2);
            param_37 = _e185;
            let _e186 = random3_u0028_vi3_u003b_i1_u003b_u1_u003b((&param_35), (&param_36), (&param_37));
            let _e190 = f_1;
            let _e191 = side_1;
            corner[_e180] = dot(((_e186 * 2f) - vec3(1f)), (_e190 - vec3<f32>(_e191)));
            continue;
        } else {
            break;
        }
        continuing {
            let _e196 = i;
            i = (_e196 + 1i);
        }
    }
    let _e199 = corner[0i];
    let _e201 = corner[1i];
    let _e203 = s[0u];
    let _e206 = corner[2i];
    let _e208 = corner[3i];
    let _e210 = s[0u];
    let _e213 = s[1u];
    let _e216 = corner[4i];
    let _e218 = corner[5i];
    let _e220 = s[0u];
    let _e223 = corner[6i];
    let _e225 = corner[7i];
    let _e227 = s[0u];
    let _e230 = s[1u];
    let _e233 = s[2u];
    return mix(mix(mix(_e199, _e201, _e203), mix(_e206, _e208, _e210), _e213), mix(mix(_e216, _e218, _e220), mix(_e223, _e225, _e227), _e230), _e233);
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

    let _e171 = (*p_6);
    param_38 = _e171;
    param_39 = 4i;
    param_40 = 3u;
    let _e172 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_38), (&param_39), (&param_40));
    let _e173 = (*p_6);
    param_41 = _e173;
    param_42 = 8i;
    param_43 = 5u;
    let _e174 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_41), (&param_42), (&param_43));
    let _e177 = (*p_6);
    param_44 = _e177;
    param_45 = 16i;
    param_46 = 7u;
    let _e178 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_44), (&param_45), (&param_46));
    smooth1_ = ((_e172 + (0.5f * _e174)) + (0.25f * _e178));
    let _e181 = (*p_6);
    param_47 = _e181;
    param_48 = 4i;
    param_49 = 11u;
    let _e182 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_47), (&param_48), (&param_49));
    let _e184 = (*p_6);
    param_50 = _e184;
    param_51 = 8i;
    param_52 = 13u;
    let _e185 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_50), (&param_51), (&param_52));
    let _e188 = (*p_6);
    param_53 = _e188;
    param_54 = 16i;
    param_55 = 17u;
    let _e189 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_53), (&param_54), (&param_55));
    round1_ = (((0.625f * _e182) + (0.25f * _e185)) + (0.125f * _e189));
    let _e192 = (*p_6);
    param_56 = _e192;
    param_57 = 6i;
    param_58 = 19u;
    let _e193 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_56), (&param_57), (&param_58));
    let _e195 = (*p_6);
    param_59 = _e195;
    param_60 = 12i;
    param_61 = 23u;
    let _e196 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_59), (&param_60), (&param_61));
    let _e199 = (*p_6);
    param_62 = _e199;
    param_63 = 24i;
    param_64 = 29u;
    let _e200 = cellular_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_62), (&param_63), (&param_64));
    wear = (((0.55f * _e193) + (0.3f * _e196)) + (0.15f * _e200));
    let _e203 = (*p_6);
    param_65 = _e203;
    param_66 = 4i;
    param_67 = 31u;
    let _e204 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_65), (&param_66), (&param_67));
    let _e205 = (*p_6);
    param_68 = _e205;
    param_69 = 8i;
    param_70 = 37u;
    let _e206 = gradient_u0028_vf3_u003b_i1_u003b_u1_u003b((&param_68), (&param_69), (&param_70));
    place_1 = (_e204 + (0.35f * _e206));
    let _e209 = smooth1_;
    mass = clamp((0.5f + (0.75f * _e209)), 0f, 1f);
    let _e213 = round1_;
    let _e214 = mass;
    shape = clamp(((mix(_e213, 1f, (_e214 * 0.55f)) - 0.35f) / 0.6f), 0f, 1f);
    let _e220 = shape;
    let _e221 = wear;
    let _e225 = place_1;
    return vec4<f32>(_e220, clamp(((_e221 - 0.15f) / 0.7f), 0f, 1f), 0f, clamp((0.5f + (0.8f * _e225)), 0f, 1f));
}

fn main_1() {
    var at_1: vec2<i32>;
    var slice: vec2<i32>;
    var param_71: vec3<f32>;
    var param_72: vec2<f32>;
    var size: vec2<i32>;
    var texel_1: vec2<i32>;
    var ndc: vec2<f32>;
    var far_1: vec4<f32>;
    var eye_2: vec3<f32>;
    var ray_2: vec3<f32>;
    var span_1: vec2<f32>;
    var param_73: vec3<f32>;
    var param_74: vec3<f32>;
    var seen_1: bool;
    var y_2: i32;
    var row: i32;
    var x_1: vec4<i32>;
    var depths: vec4<f32>;
    var i_1: i32;
    var hit: vec4<f32>;
    var local_5: vec4<f32>;
    var param_75: vec2<f32>;
    var param_76: vec3<f32>;
    var param_77: vec3<f32>;
    var param_78: vec2<f32>;
    var param_79: f32;

    let _e160 = unnamed.fogData[52i][3u];
    if (i32(_e160) == 0i) {
        let _e163 = gl_FragCoord_1;
        at_1 = vec2<i32>(_e163.xy);
        let _e166 = at_1;
        slice = (_e166 >> vec2<u32>(vec2(6i)));
        let _e170 = at_1;
        let _e173 = vec2<f32>((_e170 & vec2(63i)));
        let _e175 = slice[1u];
        let _e178 = slice[0u];
        param_71 = ((vec3<f32>(_e173.x, _e173.y, f32(((_e175 * 8i) + _e178))) + vec3(0.5f)) / vec3(64f));
        let _e188 = noise_u0028_vf3_u003b((&param_71));
        pixel = _e188;
        return;
    }
    let _e192 = unnamed.fogData[52i][3u];
    if (i32(_e192) == 1i) {
        let _e195 = gl_FragCoord_1;
        param_72 = _e195.xy;
        let _e197 = shadow_u0028_vf2_u003b((&param_72));
        pixel = _e197;
        return;
    }
    let _e198 = textureDimensions(sceneDepthTexture, 0i);
    size = vec2<i32>(_e198);
    let _e200 = gl_FragCoord_1;
    texel_1 = (vec2(2i) * vec2<i32>(_e200.xy));
    let _e205 = texel_1;
    let _e209 = size;
    ndc = ((((vec2<f32>(_e205) + vec2(1f)) / vec2<f32>(_e209)) * 2f) - vec2(1f));
    let _e216 = ndc[1u];
    ndc[1u] = -(_e216);
    let _e221 = unnamed.fogMatrices[0i];
    let _e222 = ndc;
    far_1 = (_e221 * vec4<f32>(_e222.x, _e222.y, 0f, 1f));
    let _e229 = unnamed.fogData[0i];
    eye_2 = _e229.xyz;
    let _e231 = far_1;
    let _e234 = far_1[3u];
    let _e237 = eye_2;
    ray_2 = normalize(((_e231.xyz / vec3(_e234)) - _e237));
    let _e240 = eye_2;
    param_73 = _e240;
    let _e241 = ray_2;
    param_74 = _e241;
    let _e242 = cloudSpan_u0028_vf3_u003b_vf3_u003b((&param_73), (&param_74));
    span_1 = _e242;
    let _e244 = span_1[1u];
    let _e246 = span_1[0u];
    if (_e244 <= _e246) {
        pixel = vec4<f32>(0f, 0f, 0f, 1f);
        return;
    }
    seen_1 = false;
    y_2 = -4i;
    loop {
        let _e248 = y_2;
        let _e250 = seen_1;
        if ((_e248 <= 5i) && !(_e250)) {
            let _e254 = texel_1[1u];
            let _e255 = y_2;
            let _e258 = size[1u];
            row = clamp((_e254 + _e255), 0i, (_e258 - 1i));
            let _e262 = texel_1[0u];
            let _e266 = size[0u];
            x_1 = clamp((vec4(_e262) + vec4<i32>(-4i, -1i, 2i, 5i)), vec4(0i), vec4((_e266 - 1i)));
            let _e272 = x_1[0u];
            let _e273 = row;
            let _e275 = textureLoad(sceneDepthTexture, vec2<i32>(_e272, _e273), 0i);
            let _e278 = x_1[1u];
            let _e279 = row;
            let _e281 = textureLoad(sceneDepthTexture, vec2<i32>(_e278, _e279), 0i);
            let _e284 = x_1[2u];
            let _e285 = row;
            let _e287 = textureLoad(sceneDepthTexture, vec2<i32>(_e284, _e285), 0i);
            let _e290 = x_1[3u];
            let _e291 = row;
            let _e293 = textureLoad(sceneDepthTexture, vec2<i32>(_e290, _e291), 0i);
            depths = vec4<f32>(_e275.x, _e281.x, _e287.x, _e293.x);
            let _e296 = depths;
            seen_1 = any((_e296 <= vec4<f32>(0f, 0f, 0f, 0f)));
            i_1 = 0i;
            loop {
                let _e299 = i_1;
                let _e301 = seen_1;
                if ((_e299 < 4i) && !(_e301)) {
                    let _e306 = unnamed.fogMatrices[0i];
                    let _e307 = ndc;
                    let _e308 = i_1;
                    let _e310 = depths[_e308];
                    hit = (_e306 * vec4<f32>(_e307.x, _e307.y, _e310, 1f));
                    let _e315 = hit;
                    let _e318 = hit[3u];
                    let _e321 = eye_2;
                    let _e323 = ray_2;
                    let _e326 = span_1[1u];
                    seen_1 = (dot(((_e315.xyz / vec3(_e318)) - _e321), _e323) >= _e326);
                    continue;
                } else {
                    break;
                }
                continuing {
                    let _e328 = i_1;
                    i_1 = (_e328 + 1i);
                }
            }
            continue;
        } else {
            break;
        }
        continuing {
            let _e330 = y_2;
            y_2 = (_e330 + 3i);
        }
    }
    let _e332 = seen_1;
    if _e332 {
        let _e333 = gl_FragCoord_1;
        param_75 = _e333.xy;
        let _e335 = dither_u0028_vf2_u003b((&param_75));
        let _e339 = unnamed.fogData[52i][3u];
        let _e343 = eye_2;
        param_76 = _e343;
        let _e344 = ray_2;
        param_77 = _e344;
        let _e345 = span_1;
        param_78 = _e345;
        param_79 = fract((_e335 + fract(_e339)));
        let _e346 = marchClouds_u0028_vf3_u003b_vf3_u003b_vf2_u003b_f1_u003b((&param_76), (&param_77), (&param_78), (&param_79));
        local_5 = _e346;
    } else {
        local_5 = vec4<f32>(0f, 0f, 0f, -10000f);
    }
    let _e347 = local_5;
    pixel = _e347;
    return;
}

@fragment
fn main(@builtin(position) gl_FragCoord: vec4<f32>) -> @location(0) vec4<f32> {
    gl_FragCoord_1 = gl_FragCoord;
    main_1();
    let _e3 = pixel;
    return _e3;
}
