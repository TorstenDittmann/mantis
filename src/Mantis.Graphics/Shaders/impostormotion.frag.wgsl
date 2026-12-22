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

var<private> currentClip_1: vec4<f32>;
var<private> previousClip_1: vec4<f32>;
var<private> motion: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;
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
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewRows_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn impostorOrder_u0028_vf3_u003b(p: ptr<function, vec3<f32>>) -> f32 {
    var cell: vec3<i32>;
    var h: u32;

    let _e60 = (*p);
    let _e63 = unnamed.impostorTile[0u];
    let _e67 = unnamed.impostorCenter[3u];
    cell = (vec3<i32>(floor(((_e60 * _e63) / vec3((6f * _e67))))) + vec3(512i));
    let _e76 = cell[0u];
    let _e80 = cell[1u];
    let _e85 = cell[2u];
    h = (((bitcast<u32>(_e76) * 2654435761u) ^ (bitcast<u32>(_e80) * 2246822519u)) ^ (bitcast<u32>(_e85) * 3266489917u));
    let _e89 = h;
    let _e90 = h;
    h = ((_e89 ^ (_e90 >> u32(15i))) * 2146121005u);
    let _e95 = h;
    let _e96 = h;
    h = ((_e95 ^ (_e96 >> u32(14i))) * 2221713035u);
    let _e101 = h;
    let _e102 = h;
    return (f32(((_e101 ^ (_e102 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at: ptr<function, vec2<f32>>, cell_1: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e61 = (*lod);
    let _e66 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e61)))) / _e66.xy);
    let _e70 = (*cell_1);
    let _e71 = (*at);
    let _e72 = inset;
    let _e73 = inset;
    let _e80 = unnamed.impostorShape[1u];
    let _e83 = unnamed.impostorShape[2u];
    let _e86 = unnamed.impostorTile[3u];
    return ((_e70 + clamp(_e71, _e72, (vec2(1f) - _e73))) / vec2<f32>(_e80, (_e83 * (1f + _e86))));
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
    var phi_353_: bool;
    var phi_387_: bool;
    var phi_393_: bool;
    var phi_411_: bool;
    var phi_422_: bool;

    let _e91 = (*view)[3u];
    if (_e91 <= 0f) {
        return;
    }
    let _e93 = (*view);
    d = _e93.xyz;
    let _e96 = d[2u];
    let _e98 = d[0u];
    right = normalize(vec3<f32>(_e96, 0f, -(_e98)));
    let _e102 = d;
    let _e103 = right;
    up = cross(_e102, _e103);
    let _e105 = d;
    level = length(_e105.xz);
    let _e110 = unnamed.impostorCenter[3u];
    wide = _e110;
    let _e113 = unnamed.impostorShape[0u];
    tall = _e113;
    let _e114 = wide;
    let _e115 = tall;
    let _e116 = level;
    let _e118 = wide;
    let _e120 = d[1u];
    size = vec2<f32>(_e114, ((_e115 * _e116) + (_e118 * _e120)));
    let _e124 = wide;
    let _e125 = level;
    let _e127 = tall;
    let _e129 = d[1u];
    deep = ((_e124 * _e125) + (_e127 * _e129));
    let _e132 = (*toward);
    let _e133 = d;
    lean = max(dot(_e132, _e133), 0.3f);
    let _e136 = cardPoint_1;
    let _e137 = right;
    let _e139 = cardPoint_1;
    let _e140 = up;
    at_1 = vec2<f32>(dot(_e136, _e137), dot(_e139, _e140));
    let _e143 = (*toward);
    let _e144 = right;
    let _e146 = (*toward);
    let _e147 = up;
    along = vec2<f32>(dot(_e143, _e144), dot(_e146, _e147));
    let _e150 = at_1;
    let _e152 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e150) / _e152));
    let _e155 = uv;
    param = _e155;
    let _e156 = (*cell_2);
    param_1 = _e156;
    let _e157 = (*lod_1);
    param_2 = _e157;
    let _e158 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e159 = (*lod_1);
    let _e160 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e158, _e159);
    depth = ((_e160.z * 2f) - 1f);
    let _e164 = depth;
    let _e165 = deep;
    let _e167 = cardPoint_1;
    let _e168 = d;
    let _e171 = lean;
    reach = (((_e164 * _e165) - dot(_e167, _e168)) / _e171);
    let _e173 = at_1;
    let _e174 = along;
    let _e175 = reach;
    let _e179 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e173 + (_e174 * _e175))) / _e179));
    let _e182 = uv;
    let _e184 = any((_e182 < vec2<f32>(0f, 0f)));
    phi_353_ = _e184;
    if !(_e184) {
        let _e186 = uv;
        phi_353_ = any((_e186 > vec2<f32>(1f, 1f)));
    }
    let _e190 = phi_353_;
    if _e190 {
        return;
    }
    let _e191 = uv;
    place = _e191;
    let _e192 = uv;
    param_3 = _e192;
    let _e193 = (*cell_2);
    param_4 = _e193;
    let _e194 = (*lod_1);
    param_5 = _e194;
    let _e195 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e195;
    let _e196 = uv;
    let _e197 = (*lod_1);
    let _e198 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e196, _e197);
    base = _e198;
    order = 0f;
    let _e200 = cardAutumn_1[3u];
    let _e201 = (_e200 < 1f);
    phi_387_ = _e201;
    if !(_e201) {
        let _e204 = viewColumns_1[3u];
        phi_387_ = (_e204 > 0f);
    }
    let _e207 = phi_387_;
    phi_393_ = _e207;
    if _e207 {
        let _e209 = base[3u];
        phi_393_ = (_e209 > 0f);
    }
    let _e212 = phi_393_;
    if _e212 {
        let _e213 = cardPoint_1;
        let _e214 = (*toward);
        let _e215 = reach;
        param_6 = (_e213 + (_e214 * _e215));
        let _e218 = impostorOrder_u0028_vf3_u003b((&param_6));
        order = _e218;
    }
    let _e220 = cardAutumn_1[3u];
    let _e221 = (_e220 < 1f);
    phi_411_ = _e221;
    if _e221 {
        let _e223 = base[3u];
        phi_411_ = (_e223 > 0f);
    }
    let _e226 = phi_411_;
    phi_422_ = _e226;
    if _e226 {
        let _e227 = order;
        let _e231 = cardAutumn_1[3u];
        phi_422_ = (((_e227 * 0.998f) + 0.001f) >= _e231);
    }
    let _e234 = phi_422_;
    if _e234 {
        let _e235 = (*cell_2);
        let _e238 = unnamed.impostorShape[2u];
        let _e241 = place;
        param_7 = _e241;
        param_8 = (_e235 + vec2<f32>(0f, _e238));
        let _e242 = (*lod_1);
        param_9 = _e242;
        let _e243 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_7), (&param_8), (&param_9));
        uv = _e243;
        let _e244 = uv;
        let _e245 = (*lod_1);
        let _e246 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e244, _e245);
        base = _e246;
    }
    let _e248 = (*view)[3u];
    let _e250 = base[3u];
    weight = (_e248 * _e250);
    let _e252 = weight;
    if (_e252 <= 0f) {
        return;
    }
    let _e254 = weight;
    let _e256 = (*sum).alpha;
    (*sum).alpha = (_e256 + _e254);
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var lod_2: f32;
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

    let _e84 = unnamed.impostorTile;
    let _e89 = unnamed.impostorCenter[3u];
    let _e92 = unnamed.impostorShape[0u];
    texels = ((_e84.xy * 0.5f) / vec2<f32>(_e89, _e92));
    let _e95 = cardPoint_1;
    let _e96 = dpdx(_e95);
    dx = _e96;
    let _e97 = cardPoint_1;
    let _e98 = dpdy(_e97);
    dy = _e98;
    let _e99 = dx;
    let _e100 = dx;
    let _e102 = dy;
    let _e103 = dy;
    let _e110 = texels[0u];
    let _e112 = texels[1u];
    let _e119 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e99, _e100), dot(_e102, _e103)), 0.000000000001f))) + log2(max(_e110, _e112))) - 0.5f), 0f, _e119);
    let _e121 = cardEye_1;
    let _e122 = cardPoint_1;
    toward_1 = normalize((_e121 - _e122));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e126 = viewColumns_1[0u];
    let _e128 = viewRows_1[0u];
    let _e130 = view0_1;
    param_10 = _e130;
    param_11 = vec2<f32>(_e126, _e128);
    let _e131 = toward_1;
    param_12 = _e131;
    let _e132 = lod_2;
    param_13 = _e132;
    let _e133 = sum_1;
    param_14 = _e133;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e134 = param_14;
    sum_1 = _e134;
    let _e136 = sum_1.alpha;
    let _e138 = view1_1[3u];
    let _e141 = view2_1[3u];
    if (((_e136 + _e138) + _e141) >= 0.49f) {
        let _e145 = viewColumns_1[1u];
        let _e147 = viewRows_1[1u];
        let _e149 = view1_1;
        param_15 = _e149;
        param_16 = vec2<f32>(_e145, _e147);
        let _e150 = toward_1;
        param_17 = _e150;
        let _e151 = lod_2;
        param_18 = _e151;
        let _e152 = sum_1;
        param_19 = _e152;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e153 = param_19;
        sum_1 = _e153;
    }
    let _e155 = sum_1.alpha;
    let _e157 = view2_1[3u];
    if ((_e155 + _e157) >= 0.49f) {
        let _e161 = viewColumns_1[2u];
        let _e163 = viewRows_1[2u];
        let _e165 = view2_1;
        param_20 = _e165;
        param_21 = vec2<f32>(_e161, _e163);
        let _e166 = toward_1;
        param_22 = _e166;
        let _e167 = lod_2;
        param_23 = _e167;
        let _e168 = sum_1;
        param_24 = _e168;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e169 = param_24;
        sum_1 = _e169;
    }
    let _e171 = sum_1.alpha;
    share = (1f / max(_e171, 0.001f));
    let _e175 = sum_1.color;
    let _e176 = share;
    (*color) = (_e175 * _e176);
    let _e179 = sum_1.normal;
    (*normal) = _e179;
    let _e181 = sum_1.material;
    let _e182 = share;
    (*material) = (_e181 * _e182);
    let _e184 = cardPoint_1;
    let _e185 = toward_1;
    let _e187 = sum_1.reach;
    let _e188 = share;
    (*point) = (_e184 + (_e185 * (_e187 * _e188)));
    let _e193 = sum_1.alpha;
    return _e193;
}

fn main_1() {
    var color_1: vec3<f32>;
    var normal_1: vec3<f32>;
    var material_1: vec4<f32>;
    var point_1: vec3<f32>;
    var param_25: vec3<f32>;
    var param_26: vec3<f32>;
    var param_27: vec4<f32>;
    var param_28: vec3<f32>;
    var current: vec2<f32>;
    var previous: vec2<f32>;
    var local: vec4<f32>;

    let _e68 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_25), (&param_26), (&param_27), (&param_28));
    let _e69 = param_25;
    color_1 = _e69;
    let _e70 = param_26;
    normal_1 = _e70;
    let _e71 = param_27;
    material_1 = _e71;
    let _e72 = param_28;
    point_1 = _e72;
    if (_e68 < 0.5f) {
        discard;
    }
    let _e74 = currentClip_1;
    let _e77 = currentClip_1[3u];
    current = (_e74.xy / vec2(_e77));
    let _e80 = previousClip_1;
    let _e83 = previousClip_1[3u];
    previous = (_e80.xy / vec2(max(_e83, 0.000001f)));
    let _e88 = previousClip_1[3u];
    if (_e88 > 0.000001f) {
        let _e90 = current;
        let _e91 = previous;
        let _e92 = (_e90 - _e91);
        let _e94 = gl_FragCoord_1[2u];
        local = vec4<f32>(_e92.x, _e92.y, _e94, 1f);
    } else {
        let _e99 = gl_FragCoord_1[2u];
        local = vec4<f32>(0f, 0f, _e99, 0.5f);
    }
    let _e101 = local;
    motion = _e101;
    return;
}

@fragment
fn main(@location(4) currentClip: vec4<f32>, @location(5) previousClip: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @location(0) vec4<f32> {
    currentClip_1 = currentClip;
    previousClip_1 = previousClip;
    gl_FragCoord_1 = gl_FragCoord;
    cardPoint_1 = cardPoint;
    cardAutumn_1 = cardAutumn;
    viewColumns_1 = viewColumns;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e23 = motion;
    return _e23;
}
