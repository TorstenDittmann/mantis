struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
}

struct Card {
    cameraData: array<vec4<f32>, 23>,
    impostorCenter: vec4<f32>,
    impostorShape: vec4<f32>,
    impostorTile: vec4<f32>,
    impostorSway: vec4<f32>,
}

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
var<private> cardEye_1: vec4<f32>;
var<private> gl_FragCoord_1: vec4<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewRows_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;
var<private> cardLift: f32;
var<private> gl_FragDepth: f32 = 0f;

fn impostorDepth_u0028_f1_u003b(lift: ptr<function, f32>) -> f32 {
    var local: f32;

    let _e60 = cardEye_1[3u];
    if (_e60 > 8f) {
        let _e63 = gl_FragCoord_1[2u];
        local = _e63;
    } else {
        let _e65 = cardEye_1[3u];
        let _e67 = cardPlace_1[3u];
        let _e69 = gl_FragCoord_1[3u];
        let _e71 = (*lift);
        local = clamp((_e65 + ((_e67 * _e69) / (1f - _e71))), 0f, 1f);
    }
    let _e76 = local;
    return _e76;
}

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
    var phi_318_: bool;
    var phi_353_: bool;
    var phi_359_: bool;
    var phi_378_: bool;
    var phi_389_: bool;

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
    let _e136 = cardPlace_1;
    let _e138 = right;
    let _e140 = cardPlace_1;
    let _e142 = up;
    at_1 = vec2<f32>(dot(_e136.xyz, _e138), dot(_e140.xyz, _e142));
    let _e145 = (*toward);
    let _e146 = right;
    let _e148 = (*toward);
    let _e149 = up;
    along = vec2<f32>(dot(_e145, _e146), dot(_e148, _e149));
    let _e152 = at_1;
    let _e154 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e152) / _e154));
    let _e157 = uv;
    param = _e157;
    let _e158 = (*cell_2);
    param_1 = _e158;
    let _e159 = (*lod_1);
    param_2 = _e159;
    let _e160 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e161 = (*lod_1);
    let _e162 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e160, _e161);
    depth = ((_e162.z * 2f) - 1f);
    let _e166 = depth;
    let _e167 = deep;
    let _e169 = cardPlace_1;
    let _e171 = d;
    let _e174 = lean;
    reach = (((_e166 * _e167) - dot(_e169.xyz, _e171)) / _e174);
    let _e176 = at_1;
    let _e177 = along;
    let _e178 = reach;
    let _e182 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e176 + (_e177 * _e178))) / _e182));
    let _e185 = uv;
    let _e187 = any((_e185 < vec2<f32>(0f, 0f)));
    phi_318_ = _e187;
    if !(_e187) {
        let _e189 = uv;
        phi_318_ = any((_e189 > vec2<f32>(1f, 1f)));
    }
    let _e193 = phi_318_;
    if _e193 {
        return;
    }
    let _e194 = uv;
    place = _e194;
    let _e195 = uv;
    param_3 = _e195;
    let _e196 = (*cell_2);
    param_4 = _e196;
    let _e197 = (*lod_1);
    param_5 = _e197;
    let _e198 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e198;
    let _e199 = uv;
    let _e200 = (*lod_1);
    let _e201 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e199, _e200);
    base = _e201;
    order = 0f;
    let _e203 = cardAutumn_1[3u];
    let _e204 = (_e203 < 1f);
    phi_353_ = _e204;
    if !(_e204) {
        let _e207 = viewColumns_1[3u];
        phi_353_ = (_e207 > 0f);
    }
    let _e210 = phi_353_;
    phi_359_ = _e210;
    if _e210 {
        let _e212 = base[3u];
        phi_359_ = (_e212 > 0f);
    }
    let _e215 = phi_359_;
    if _e215 {
        let _e216 = cardPlace_1;
        let _e218 = (*toward);
        let _e219 = reach;
        param_6 = (_e216.xyz + (_e218 * _e219));
        let _e222 = impostorOrder_u0028_vf3_u003b((&param_6));
        order = _e222;
    }
    let _e224 = cardAutumn_1[3u];
    let _e225 = (_e224 < 1f);
    phi_378_ = _e225;
    if _e225 {
        let _e227 = base[3u];
        phi_378_ = (_e227 > 0f);
    }
    let _e230 = phi_378_;
    phi_389_ = _e230;
    if _e230 {
        let _e231 = order;
        let _e235 = cardAutumn_1[3u];
        phi_389_ = (((_e231 * 0.998f) + 0.001f) >= _e235);
    }
    let _e238 = phi_389_;
    if _e238 {
        let _e239 = (*cell_2);
        let _e242 = unnamed.impostorShape[2u];
        let _e245 = place;
        param_7 = _e245;
        param_8 = (_e239 + vec2<f32>(0f, _e242));
        let _e246 = (*lod_1);
        param_9 = _e246;
        let _e247 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_7), (&param_8), (&param_9));
        uv = _e247;
        let _e248 = uv;
        let _e249 = (*lod_1);
        let _e250 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e248, _e249);
        base = _e250;
    }
    let _e252 = (*view)[3u];
    let _e254 = base[3u];
    weight = (_e252 * _e254);
    let _e256 = weight;
    if (_e256 <= 0f) {
        return;
    }
    let _e258 = weight;
    let _e260 = (*sum).alpha;
    (*sum).alpha = (_e260 + _e258);
    let _e263 = weight;
    let _e264 = reach;
    let _e267 = (*sum).reach;
    (*sum).reach = (_e267 + (_e263 * _e264));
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

    let _e87 = unnamed.impostorTile;
    let _e92 = unnamed.impostorCenter[3u];
    let _e95 = unnamed.impostorShape[0u];
    texels = ((_e87.xy * 0.5f) / vec2<f32>(_e92, _e95));
    let _e98 = cardPlace_1;
    let _e100 = dpdx(_e98.xyz);
    dx = _e100;
    let _e101 = cardPlace_1;
    let _e103 = dpdy(_e101.xyz);
    dy = _e103;
    let _e104 = dx;
    let _e105 = dx;
    let _e107 = dy;
    let _e108 = dy;
    let _e115 = texels[0u];
    let _e117 = texels[1u];
    let _e124 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e104, _e105), dot(_e107, _e108)), 0.000000000001f))) + log2(max(_e115, _e117))) - 0.5f), 0f, _e124);
    let _e126 = cardEye_1;
    let _e128 = cardPlace_1;
    ray = (_e126.xyz - _e128.xyz);
    let _e131 = ray;
    range = length(_e131);
    let _e133 = ray;
    let _e134 = range;
    toward_1 = (_e133 / vec3(_e134));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e138 = viewColumns_1[0u];
    let _e140 = viewRows_1[0u];
    let _e142 = view0_1;
    param_10 = _e142;
    param_11 = vec2<f32>(_e138, _e140);
    let _e143 = toward_1;
    param_12 = _e143;
    let _e144 = lod_2;
    param_13 = _e144;
    let _e145 = sum_1;
    param_14 = _e145;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e146 = param_14;
    sum_1 = _e146;
    let _e148 = sum_1.alpha;
    let _e150 = view1_1[3u];
    let _e153 = view2_1[3u];
    if (((_e148 + _e150) + _e153) >= 0.49f) {
        let _e157 = viewColumns_1[1u];
        let _e159 = viewRows_1[1u];
        let _e161 = view1_1;
        param_15 = _e161;
        param_16 = vec2<f32>(_e157, _e159);
        let _e162 = toward_1;
        param_17 = _e162;
        let _e163 = lod_2;
        param_18 = _e163;
        let _e164 = sum_1;
        param_19 = _e164;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e165 = param_19;
        sum_1 = _e165;
    }
    let _e167 = sum_1.alpha;
    let _e169 = view2_1[3u];
    if ((_e167 + _e169) >= 0.49f) {
        let _e173 = viewColumns_1[2u];
        let _e175 = viewRows_1[2u];
        let _e177 = view2_1;
        param_20 = _e177;
        param_21 = vec2<f32>(_e173, _e175);
        let _e178 = toward_1;
        param_22 = _e178;
        let _e179 = lod_2;
        param_23 = _e179;
        let _e180 = sum_1;
        param_24 = _e180;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e181 = param_24;
        sum_1 = _e181;
    }
    let _e183 = sum_1.alpha;
    share = (1f / max(_e183, 0.001f));
    let _e187 = sum_1.color;
    let _e188 = share;
    (*color) = (_e187 * _e188);
    let _e191 = sum_1.normal;
    (*normal) = _e191;
    let _e193 = sum_1.material;
    let _e194 = share;
    (*material) = (_e193 * _e194);
    let _e196 = cardPlace_1;
    let _e198 = toward_1;
    let _e200 = sum_1.reach;
    let _e201 = share;
    (*point) = (_e196.xyz + (_e198 * (_e200 * _e201)));
    let _e206 = sum_1.reach;
    let _e207 = share;
    let _e209 = range;
    cardLift = min(((_e206 * _e207) / _e209), 0.95f);
    let _e212 = cardLift;
    param_25 = _e212;
    let _e213 = impostorDepth_u0028_f1_u003b((&param_25));
    gl_FragDepth = _e213;
    let _e214 = gl_FragDepth;
    let _e216 = gl_FragCoord_1[2u];
    gl_FragDepth = min(_e214, _e216);
    let _e219 = sum_1.alpha;
    return _e219;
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

    let _e65 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_26), (&param_27), (&param_28), (&param_29));
    let _e66 = param_26;
    color_1 = _e66;
    let _e67 = param_27;
    normal_1 = _e67;
    let _e68 = param_28;
    material_1 = _e68;
    let _e69 = param_29;
    point_1 = _e69;
    if (_e65 < 0.5f) {
        discard;
    }
    return;
}

@fragment
fn main(@location(6) cardPlace: vec4<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @builtin(frag_depth) f32 {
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
    let _e19 = gl_FragDepth;
    return _e19;
}
