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
var<private> cardPlace_1: vec4<f32>;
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
        let _e72 = cardPlace_1[3u];
        let _e74 = gl_FragCoord_1[3u];
        let _e76 = (*lift);
        local = clamp((_e70 + ((_e72 * _e74) / (1f - _e76))), 0f, 1f);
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
    var phi_368_: bool;
    var phi_402_: bool;
    var phi_408_: bool;
    var phi_427_: bool;
    var phi_438_: bool;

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
    let _e141 = cardPlace_1;
    let _e143 = right;
    let _e145 = cardPlace_1;
    let _e147 = up;
    at_1 = vec2<f32>(dot(_e141.xyz, _e143), dot(_e145.xyz, _e147));
    let _e150 = (*toward);
    let _e151 = right;
    let _e153 = (*toward);
    let _e154 = up;
    along = vec2<f32>(dot(_e150, _e151), dot(_e153, _e154));
    let _e157 = at_1;
    let _e159 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e157) / _e159));
    let _e162 = uv;
    param = _e162;
    let _e163 = (*cell_2);
    param_1 = _e163;
    let _e164 = (*lod_1);
    param_2 = _e164;
    let _e165 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e166 = (*lod_1);
    let _e167 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e165, _e166);
    depth = ((_e167.z * 2f) - 1f);
    let _e171 = depth;
    let _e172 = deep;
    let _e174 = cardPlace_1;
    let _e176 = d;
    let _e179 = lean;
    reach = (((_e171 * _e172) - dot(_e174.xyz, _e176)) / _e179);
    let _e181 = at_1;
    let _e182 = along;
    let _e183 = reach;
    let _e187 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e181 + (_e182 * _e183))) / _e187));
    let _e190 = uv;
    let _e192 = any((_e190 < vec2<f32>(0f, 0f)));
    phi_368_ = _e192;
    if !(_e192) {
        let _e194 = uv;
        phi_368_ = any((_e194 > vec2<f32>(1f, 1f)));
    }
    let _e198 = phi_368_;
    if _e198 {
        return;
    }
    let _e199 = uv;
    place = _e199;
    let _e200 = uv;
    param_3 = _e200;
    let _e201 = (*cell_2);
    param_4 = _e201;
    let _e202 = (*lod_1);
    param_5 = _e202;
    let _e203 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e203;
    let _e204 = uv;
    let _e205 = (*lod_1);
    let _e206 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e204, _e205);
    base = _e206;
    order = 0f;
    let _e208 = cardAutumn_1[3u];
    let _e209 = (_e208 < 1f);
    phi_402_ = _e209;
    if !(_e209) {
        let _e212 = viewColumns_1[3u];
        phi_402_ = (_e212 > 0f);
    }
    let _e215 = phi_402_;
    phi_408_ = _e215;
    if _e215 {
        let _e217 = base[3u];
        phi_408_ = (_e217 > 0f);
    }
    let _e220 = phi_408_;
    if _e220 {
        let _e221 = cardPlace_1;
        let _e223 = (*toward);
        let _e224 = reach;
        param_6 = (_e221.xyz + (_e223 * _e224));
        let _e227 = impostorOrder_u0028_vf3_u003b((&param_6));
        order = _e227;
    }
    let _e229 = cardAutumn_1[3u];
    let _e230 = (_e229 < 1f);
    phi_427_ = _e230;
    if _e230 {
        let _e232 = base[3u];
        phi_427_ = (_e232 > 0f);
    }
    let _e235 = phi_427_;
    phi_438_ = _e235;
    if _e235 {
        let _e236 = order;
        let _e240 = cardAutumn_1[3u];
        phi_438_ = (((_e236 * 0.998f) + 0.001f) >= _e240);
    }
    let _e243 = phi_438_;
    if _e243 {
        let _e244 = (*cell_2);
        let _e247 = unnamed.impostorShape[2u];
        let _e250 = place;
        param_7 = _e250;
        param_8 = (_e244 + vec2<f32>(0f, _e247));
        let _e251 = (*lod_1);
        param_9 = _e251;
        let _e252 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_7), (&param_8), (&param_9));
        uv = _e252;
        let _e253 = uv;
        let _e254 = (*lod_1);
        let _e255 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e253, _e254);
        base = _e255;
    }
    let _e257 = (*view)[3u];
    let _e259 = base[3u];
    weight = (_e257 * _e259);
    let _e261 = weight;
    if (_e261 <= 0f) {
        return;
    }
    let _e263 = weight;
    let _e265 = (*sum).alpha;
    (*sum).alpha = (_e265 + _e263);
    let _e268 = weight;
    let _e269 = reach;
    let _e272 = (*sum).reach;
    (*sum).reach = (_e272 + (_e268 * _e269));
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
    let _e103 = cardPlace_1;
    let _e105 = dpdx(_e103.xyz);
    dx = _e105;
    let _e106 = cardPlace_1;
    let _e108 = dpdy(_e106.xyz);
    dy = _e108;
    let _e109 = dx;
    let _e110 = dx;
    let _e112 = dy;
    let _e113 = dy;
    let _e120 = texels[0u];
    let _e122 = texels[1u];
    let _e129 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e109, _e110), dot(_e112, _e113)), 0.000000000001f))) + log2(max(_e120, _e122))) - 0.5f), 0f, _e129);
    let _e131 = cardEye_1;
    let _e133 = cardPlace_1;
    ray = (_e131.xyz - _e133.xyz);
    let _e136 = ray;
    range = length(_e136);
    let _e138 = ray;
    let _e139 = range;
    toward_1 = (_e138 / vec3(_e139));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e143 = viewColumns_1[0u];
    let _e145 = viewRows_1[0u];
    let _e147 = view0_1;
    param_10 = _e147;
    param_11 = vec2<f32>(_e143, _e145);
    let _e148 = toward_1;
    param_12 = _e148;
    let _e149 = lod_2;
    param_13 = _e149;
    let _e150 = sum_1;
    param_14 = _e150;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e151 = param_14;
    sum_1 = _e151;
    let _e153 = sum_1.alpha;
    let _e155 = view1_1[3u];
    let _e158 = view2_1[3u];
    if (((_e153 + _e155) + _e158) >= 0.49f) {
        let _e162 = viewColumns_1[1u];
        let _e164 = viewRows_1[1u];
        let _e166 = view1_1;
        param_15 = _e166;
        param_16 = vec2<f32>(_e162, _e164);
        let _e167 = toward_1;
        param_17 = _e167;
        let _e168 = lod_2;
        param_18 = _e168;
        let _e169 = sum_1;
        param_19 = _e169;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e170 = param_19;
        sum_1 = _e170;
    }
    let _e172 = sum_1.alpha;
    let _e174 = view2_1[3u];
    if ((_e172 + _e174) >= 0.49f) {
        let _e178 = viewColumns_1[2u];
        let _e180 = viewRows_1[2u];
        let _e182 = view2_1;
        param_20 = _e182;
        param_21 = vec2<f32>(_e178, _e180);
        let _e183 = toward_1;
        param_22 = _e183;
        let _e184 = lod_2;
        param_23 = _e184;
        let _e185 = sum_1;
        param_24 = _e185;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e186 = param_24;
        sum_1 = _e186;
    }
    let _e188 = sum_1.alpha;
    share = (1f / max(_e188, 0.001f));
    let _e192 = sum_1.color;
    let _e193 = share;
    (*color) = (_e192 * _e193);
    let _e196 = sum_1.normal;
    (*normal) = _e196;
    let _e198 = sum_1.material;
    let _e199 = share;
    (*material) = (_e198 * _e199);
    let _e201 = cardPlace_1;
    let _e203 = toward_1;
    let _e205 = sum_1.reach;
    let _e206 = share;
    (*point) = (_e201.xyz + (_e203 * (_e205 * _e206)));
    let _e211 = sum_1.reach;
    let _e212 = share;
    let _e214 = range;
    cardLift = min(((_e211 * _e212) / _e214), 0.95f);
    let _e217 = cardLift;
    param_25 = _e217;
    let _e218 = impostorDepth_u0028_f1_u003b((&param_25));
    gl_FragDepth = _e218;
    let _e219 = gl_FragDepth;
    let _e221 = gl_FragCoord_1[2u];
    gl_FragDepth = min(_e219, _e221);
    let _e224 = sum_1.alpha;
    return _e224;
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
fn main(@location(5) previousClip: vec4<f32>, @location(0) @interpolate(flat) previousEye: vec4<f32>, @location(4) currentClip: vec4<f32>, @location(6) cardPlace: vec4<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> FragmentOutput {
    previousClip_1 = previousClip;
    previousEye_1 = previousEye;
    currentClip_1 = currentClip;
    cardPlace_1 = cardPlace;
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
