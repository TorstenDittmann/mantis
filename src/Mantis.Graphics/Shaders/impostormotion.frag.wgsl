struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
}

struct Card {
    motionData: array<vec4<f32>, 18>,
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
}

struct FragmentOutput {
    @location(0) member: vec4<f32>,
    @builtin(frag_depth) member_1: f32,
}

var<private> previousClip_1: vec4<f32>;
var<private> previousEye_1: vec4<f32>;
var<private> currentClip_1: vec4<f32>;
var<private> motion: vec4<f32>;
var<private> gl_FragDepth: f32 = 0f;
@group(1) @binding(0)
var<uniform> unnamed: Card;
var<private> cardPoint_1: vec3<f32>;
@group(2) @binding(2)
var impostorSurfaceTexture: texture_2d<f32>;
@group(2) @binding(3)
var impostorSurfaceSampler: sampler;
@group(2) @binding(0)
var impostorColorTexture: texture_2d<f32>;
@group(2) @binding(1)
var impostorColorSampler: sampler;
var<private> cardAutumn_1: vec4<f32>;
var<private> viewColumns_1: vec4<f32>;
var<private> cardLift: f32;
var<private> cardEye_1: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewRows_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn impostorLift_u0028_() -> f32 {
    let _e62 = cardLift;
    return _e62;
}

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local: f32;

    let _e65 = cardEye_1[3u];
    if (_e65 > 8f) {
        let _e68 = gl_FragCoord_1[2u];
        local = _e68;
    } else {
        let _e70 = cardEye_1[3u];
        let _e72 = gl_FragCoord_1[2u];
        let _e74 = cardEye_1[3u];
        let _e76 = (*lift);
        local = clamp((_e70 + ((_e72 - _e74) / (1f - _e76))), 0f, 1f);
    }
    let _e81 = local;
    return _e81;
}

fn impostorOrder_u0028_vf3_u003b(p: ptr<function, vec3<f32>>) -> f32 {
    var cell: vec3<i32>;
    var h: u32;

    let _e65 = (*p);
    let _e68 = unnamed.impostorTile[0u];
    let _e72 = unnamed.impostorCenter[3u];
    cell = (vec3<i32>(floor(((_e65 * _e68) / vec3((6f * _e72))))) + vec3(512i));
    let _e81 = cell[0u];
    let _e85 = cell[1u];
    let _e90 = cell[2u];
    h = (((bitcast<u32>(_e81) * 2654435761u) ^ (bitcast<u32>(_e85) * 2246822519u)) ^ (bitcast<u32>(_e90) * 3266489917u));
    let _e94 = h;
    let _e95 = h;
    h = ((_e94 ^ (_e95 >> u32(15i))) * 2146121005u);
    let _e100 = h;
    let _e101 = h;
    h = ((_e100 ^ (_e101 >> u32(14i))) * 2221713035u);
    let _e106 = h;
    let _e107 = h;
    return (f32(((_e106 ^ (_e107 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at: ptr<function, vec2<f32>>, cell_1: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e66 = (*lod);
    let _e71 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e66)))) / _e71.xy);
    let _e75 = (*cell_1);
    let _e76 = (*at);
    let _e77 = inset;
    let _e78 = inset;
    let _e85 = unnamed.impostorShape[1u];
    let _e88 = unnamed.impostorShape[2u];
    let _e91 = unnamed.impostorTile[3u];
    return ((_e75 + clamp(_e76, _e77, (vec2(1f) - _e78))) / vec2<f32>(_e85, (_e88 * (1f + _e91))));
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view: ptr<function, vec4<f32>>, cell_2: ptr<function, vec2<f32>>, toward: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
    var d: vec3<f32>;
    var right: vec3<f32>;
    var up: vec3<f32>;
    var level: f32;
    var wide: f32;
    var tall: f32;
    var size: vec2<f32>;
    var deep: f32;
    var lean: f32;
    var at_1: vec2<f32>;
    var along: vec2<f32>;
    var uv: vec2<f32>;
    var depth: f32;
    var param: vec2<f32>;
    var param_1: vec2<f32>;
    var param_2: f32;
    var reach: f32;
    var place: vec2<f32>;
    var param_3: vec2<f32>;
    var param_4: vec2<f32>;
    var param_5: f32;
    var base: vec4<f32>;
    var order: f32;
    var param_6: vec3<f32>;
    var param_7: vec2<f32>;
    var param_8: vec2<f32>;
    var param_9: f32;
    var weight: f32;
    var phi_366_: bool;
    var phi_400_: bool;
    var phi_406_: bool;
    var phi_424_: bool;
    var phi_435_: bool;

    let _e96 = (*view)[3u];
    if (_e96 <= 0f) {
        return;
    }
    let _e98 = (*view);
    d = _e98.xyz;
    let _e101 = d[2u];
    let _e103 = d[0u];
    right = normalize(vec3<f32>(_e101, 0f, -(_e103)));
    let _e107 = d;
    let _e108 = right;
    up = cross(_e107, _e108);
    let _e110 = d;
    level = length(_e110.xz);
    let _e115 = unnamed.impostorCenter[3u];
    wide = _e115;
    let _e118 = unnamed.impostorShape[0u];
    tall = _e118;
    let _e119 = wide;
    let _e120 = tall;
    let _e121 = level;
    let _e123 = wide;
    let _e125 = d[1u];
    size = vec2<f32>(_e119, ((_e120 * _e121) + (_e123 * _e125)));
    let _e129 = wide;
    let _e130 = level;
    let _e132 = tall;
    let _e134 = d[1u];
    deep = ((_e129 * _e130) + (_e132 * _e134));
    let _e137 = (*toward);
    let _e138 = d;
    lean = max(dot(_e137, _e138), 0.3f);
    let _e141 = cardPoint_1;
    let _e142 = right;
    let _e144 = cardPoint_1;
    let _e145 = up;
    at_1 = vec2<f32>(dot(_e141, _e142), dot(_e144, _e145));
    let _e148 = (*toward);
    let _e149 = right;
    let _e151 = (*toward);
    let _e152 = up;
    along = vec2<f32>(dot(_e148, _e149), dot(_e151, _e152));
    let _e155 = at_1;
    let _e157 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e155) / _e157));
    let _e160 = uv;
    param = _e160;
    let _e161 = (*cell_2);
    param_1 = _e161;
    let _e162 = (*lod_1);
    param_2 = _e162;
    let _e163 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e164 = (*lod_1);
    let _e165 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e163, _e164);
    depth = ((_e165.z * 2f) - 1f);
    let _e169 = depth;
    let _e170 = deep;
    let _e172 = cardPoint_1;
    let _e173 = d;
    let _e176 = lean;
    reach = (((_e169 * _e170) - dot(_e172, _e173)) / _e176);
    let _e178 = at_1;
    let _e179 = along;
    let _e180 = reach;
    let _e184 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e178 + (_e179 * _e180))) / _e184));
    let _e187 = uv;
    let _e189 = any((_e187 < vec2<f32>(0f, 0f)));
    phi_366_ = _e189;
    if !(_e189) {
        let _e191 = uv;
        phi_366_ = any((_e191 > vec2<f32>(1f, 1f)));
    }
    let _e195 = phi_366_;
    if _e195 {
        return;
    }
    let _e196 = uv;
    place = _e196;
    let _e197 = uv;
    param_3 = _e197;
    let _e198 = (*cell_2);
    param_4 = _e198;
    let _e199 = (*lod_1);
    param_5 = _e199;
    let _e200 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e200;
    let _e201 = uv;
    let _e202 = (*lod_1);
    let _e203 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e201, _e202);
    base = _e203;
    order = 0f;
    let _e205 = cardAutumn_1[3u];
    let _e206 = (_e205 < 1f);
    phi_400_ = _e206;
    if !(_e206) {
        let _e209 = viewColumns_1[3u];
        phi_400_ = (_e209 > 0f);
    }
    let _e212 = phi_400_;
    phi_406_ = _e212;
    if _e212 {
        let _e214 = base[3u];
        phi_406_ = (_e214 > 0f);
    }
    let _e217 = phi_406_;
    if _e217 {
        let _e218 = cardPoint_1;
        let _e219 = (*toward);
        let _e220 = reach;
        param_6 = (_e218 + (_e219 * _e220));
        let _e223 = impostorOrder_u0028_vf3_u003b((&param_6));
        order = _e223;
    }
    let _e225 = cardAutumn_1[3u];
    let _e226 = (_e225 < 1f);
    phi_424_ = _e226;
    if _e226 {
        let _e228 = base[3u];
        phi_424_ = (_e228 > 0f);
    }
    let _e231 = phi_424_;
    phi_435_ = _e231;
    if _e231 {
        let _e232 = order;
        let _e236 = cardAutumn_1[3u];
        phi_435_ = (((_e232 * 0.998f) + 0.001f) >= _e236);
    }
    let _e239 = phi_435_;
    if _e239 {
        let _e240 = (*cell_2);
        let _e243 = unnamed.impostorShape[2u];
        let _e246 = place;
        param_7 = _e246;
        param_8 = (_e240 + vec2<f32>(0f, _e243));
        let _e247 = (*lod_1);
        param_9 = _e247;
        let _e248 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_7), (&param_8), (&param_9));
        uv = _e248;
        let _e249 = uv;
        let _e250 = (*lod_1);
        let _e251 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e249, _e250);
        base = _e251;
    }
    let _e253 = (*view)[3u];
    let _e255 = base[3u];
    weight = (_e253 * _e255);
    let _e257 = weight;
    if (_e257 <= 0f) {
        return;
    }
    let _e259 = weight;
    let _e261 = (*sum).alpha;
    (*sum).alpha = (_e261 + _e259);
    let _e264 = weight;
    let _e265 = reach;
    let _e268 = (*sum).reach;
    (*sum).reach = (_e268 + (_e264 * _e265));
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var lod_2: f32;
    var ray: vec3<f32>;
    var range: f32;
    var toward_1: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_10: vec4<f32>;
    var param_11: vec2<f32>;
    var param_12: vec3<f32>;
    var param_13: f32;
    var param_14: ImpostorPoint;
    var param_15: vec4<f32>;
    var param_16: vec2<f32>;
    var param_17: vec3<f32>;
    var param_18: f32;
    var param_19: ImpostorPoint;
    var param_20: vec4<f32>;
    var param_21: vec2<f32>;
    var param_22: vec3<f32>;
    var param_23: f32;
    var param_24: ImpostorPoint;
    var share: f32;
    var param_25: f32;

    let _e92 = unnamed.impostorTile;
    let _e97 = unnamed.impostorCenter[3u];
    let _e100 = unnamed.impostorShape[0u];
    texels = ((_e92.xy * 0.5f) / vec2<f32>(_e97, _e100));
    let _e103 = cardPoint_1;
    let _e104 = dpdx(_e103);
    dx = _e104;
    let _e105 = cardPoint_1;
    let _e106 = dpdy(_e105);
    dy = _e106;
    let _e107 = dx;
    let _e108 = dx;
    let _e110 = dy;
    let _e111 = dy;
    let _e118 = texels[0u];
    let _e120 = texels[1u];
    let _e127 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e107, _e108), dot(_e110, _e111)), 0.000000000001f))) + log2(max(_e118, _e120))) - 0.5f), 0f, _e127);
    let _e129 = cardEye_1;
    let _e131 = cardPoint_1;
    ray = (_e129.xyz - _e131);
    let _e133 = ray;
    range = length(_e133);
    let _e135 = ray;
    let _e136 = range;
    toward_1 = (_e135 / vec3(_e136));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e140 = viewColumns_1[0u];
    let _e142 = viewRows_1[0u];
    let _e144 = view0_1;
    param_10 = _e144;
    param_11 = vec2<f32>(_e140, _e142);
    let _e145 = toward_1;
    param_12 = _e145;
    let _e146 = lod_2;
    param_13 = _e146;
    let _e147 = sum_1;
    param_14 = _e147;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e148 = param_14;
    sum_1 = _e148;
    let _e150 = sum_1.alpha;
    let _e152 = view1_1[3u];
    let _e155 = view2_1[3u];
    if (((_e150 + _e152) + _e155) >= 0.49f) {
        let _e159 = viewColumns_1[1u];
        let _e161 = viewRows_1[1u];
        let _e163 = view1_1;
        param_15 = _e163;
        param_16 = vec2<f32>(_e159, _e161);
        let _e164 = toward_1;
        param_17 = _e164;
        let _e165 = lod_2;
        param_18 = _e165;
        let _e166 = sum_1;
        param_19 = _e166;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e167 = param_19;
        sum_1 = _e167;
    }
    let _e169 = sum_1.alpha;
    let _e171 = view2_1[3u];
    if ((_e169 + _e171) >= 0.49f) {
        let _e175 = viewColumns_1[2u];
        let _e177 = viewRows_1[2u];
        let _e179 = view2_1;
        param_20 = _e179;
        param_21 = vec2<f32>(_e175, _e177);
        let _e180 = toward_1;
        param_22 = _e180;
        let _e181 = lod_2;
        param_23 = _e181;
        let _e182 = sum_1;
        param_24 = _e182;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e183 = param_24;
        sum_1 = _e183;
    }
    let _e185 = sum_1.alpha;
    share = (1f / max(_e185, 0.001f));
    let _e189 = sum_1.color;
    let _e190 = share;
    (*color) = (_e189 * _e190);
    let _e193 = sum_1.normal;
    (*normal) = _e193;
    let _e195 = sum_1.material;
    let _e196 = share;
    (*material) = (_e195 * _e196);
    let _e198 = cardPoint_1;
    let _e199 = toward_1;
    let _e201 = sum_1.reach;
    let _e202 = share;
    (*point) = (_e198 + (_e199 * (_e201 * _e202)));
    let _e207 = sum_1.reach;
    let _e208 = share;
    let _e210 = range;
    cardLift = min(((_e207 * _e208) / _e210), 0.95f);
    let _e213 = cardLift;
    param_25 = _e213;
    let _e214 = impostorDepth_u0028_f1_u003b((&param_25));
    gl_FragDepth = _e214;
    let _e216 = sum_1.alpha;
    return _e216;
}

fn main_1() {
    var color_1: vec3<f32>;
    var normal_1: vec3<f32>;
    var material_1: vec4<f32>;
    var point_1: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec3<f32>;
    var param_28: vec4<f32>;
    var param_29: vec3<f32>;
    var before: vec4<f32>;
    var current: vec2<f32>;
    var previous: vec2<f32>;
    var local_1: vec4<f32>;

    let _e74 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_26), (&param_27), (&param_28), (&param_29));
    let _e75 = param_26;
    color_1 = _e75;
    let _e76 = param_27;
    normal_1 = _e76;
    let _e77 = param_28;
    material_1 = _e77;
    let _e78 = param_29;
    point_1 = _e78;
    if (_e74 < 0.5f) {
        discard;
    }
    let _e80 = previousClip_1;
    let _e81 = previousEye_1;
    let _e82 = impostorLift_u0028_();
    before = mix(_e80, _e81, vec4(_e82));
    let _e85 = currentClip_1;
    let _e88 = currentClip_1[3u];
    current = (_e85.xy / vec2(_e88));
    let _e91 = before;
    let _e94 = before[3u];
    previous = (_e91.xy / vec2(max(_e94, 0.000001f)));
    let _e99 = before[3u];
    if (_e99 > 0.000001f) {
        let _e101 = current;
        let _e102 = previous;
        let _e103 = (_e101 - _e102);
        let _e104 = gl_FragDepth;
        local_1 = vec4<f32>(_e103.x, _e103.y, _e104, 1f);
    } else {
        let _e108 = gl_FragDepth;
        local_1 = vec4<f32>(0f, 0f, _e108, 0.5f);
    }
    let _e110 = local_1;
    motion = _e110;
    return;
}

@fragment
fn main(@location(5) previousClip: vec4<f32>, @location(0) @interpolate(flat) previousEye: vec4<f32>, @location(4) currentClip: vec4<f32>, @location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> FragmentOutput {
    previousClip_1 = previousClip;
    previousEye_1 = previousEye;
    currentClip_1 = currentClip;
    cardPoint_1 = cardPoint;
    cardAutumn_1 = cardAutumn;
    viewColumns_1 = viewColumns;
    cardEye_1 = cardEye;
    gl_FragCoord_1 = gl_FragCoord;
    view0_1 = view0_;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e26 = motion;
    let _e27 = gl_FragDepth;
    return FragmentOutput(_e26, _e27);
}
