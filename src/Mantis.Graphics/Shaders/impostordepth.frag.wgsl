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
        let _e67 = gl_FragCoord_1[2u];
        let _e69 = cardEye_1[3u];
        let _e71 = (*lift);
        local = clamp((_e65 + ((_e67 - _e69) / (1f - _e71))), 0f, 1f);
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
    var phi_315_: bool;
    var phi_351_: bool;
    var phi_357_: bool;
    var phi_375_: bool;
    var phi_386_: bool;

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
    phi_315_ = _e184;
    if !(_e184) {
        let _e186 = uv;
        phi_315_ = any((_e186 > vec2<f32>(1f, 1f)));
    }
    let _e190 = phi_315_;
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
    phi_351_ = _e201;
    if !(_e201) {
        let _e204 = viewColumns_1[3u];
        phi_351_ = (_e204 > 0f);
    }
    let _e207 = phi_351_;
    phi_357_ = _e207;
    if _e207 {
        let _e209 = base[3u];
        phi_357_ = (_e209 > 0f);
    }
    let _e212 = phi_357_;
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
    phi_375_ = _e221;
    if _e221 {
        let _e223 = base[3u];
        phi_375_ = (_e223 > 0f);
    }
    let _e226 = phi_375_;
    phi_386_ = _e226;
    if _e226 {
        let _e227 = order;
        let _e231 = cardAutumn_1[3u];
        phi_386_ = (((_e227 * 0.998f) + 0.001f) >= _e231);
    }
    let _e234 = phi_386_;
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
    let _e259 = weight;
    let _e260 = reach;
    let _e263 = (*sum).reach;
    (*sum).reach = (_e263 + (_e259 * _e260));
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
    let _e98 = cardPoint_1;
    let _e99 = dpdx(_e98);
    dx = _e99;
    let _e100 = cardPoint_1;
    let _e101 = dpdy(_e100);
    dy = _e101;
    let _e102 = dx;
    let _e103 = dx;
    let _e105 = dy;
    let _e106 = dy;
    let _e113 = texels[0u];
    let _e115 = texels[1u];
    let _e122 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e102, _e103), dot(_e105, _e106)), 0.000000000001f))) + log2(max(_e113, _e115))) - 0.5f), 0f, _e122);
    let _e124 = cardEye_1;
    let _e126 = cardPoint_1;
    ray = (_e124.xyz - _e126);
    let _e128 = ray;
    range = length(_e128);
    let _e130 = ray;
    let _e131 = range;
    toward_1 = (_e130 / vec3(_e131));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e135 = viewColumns_1[0u];
    let _e137 = viewRows_1[0u];
    let _e139 = view0_1;
    param_10 = _e139;
    param_11 = vec2<f32>(_e135, _e137);
    let _e140 = toward_1;
    param_12 = _e140;
    let _e141 = lod_2;
    param_13 = _e141;
    let _e142 = sum_1;
    param_14 = _e142;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e143 = param_14;
    sum_1 = _e143;
    let _e145 = sum_1.alpha;
    let _e147 = view1_1[3u];
    let _e150 = view2_1[3u];
    if (((_e145 + _e147) + _e150) >= 0.49f) {
        let _e154 = viewColumns_1[1u];
        let _e156 = viewRows_1[1u];
        let _e158 = view1_1;
        param_15 = _e158;
        param_16 = vec2<f32>(_e154, _e156);
        let _e159 = toward_1;
        param_17 = _e159;
        let _e160 = lod_2;
        param_18 = _e160;
        let _e161 = sum_1;
        param_19 = _e161;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e162 = param_19;
        sum_1 = _e162;
    }
    let _e164 = sum_1.alpha;
    let _e166 = view2_1[3u];
    if ((_e164 + _e166) >= 0.49f) {
        let _e170 = viewColumns_1[2u];
        let _e172 = viewRows_1[2u];
        let _e174 = view2_1;
        param_20 = _e174;
        param_21 = vec2<f32>(_e170, _e172);
        let _e175 = toward_1;
        param_22 = _e175;
        let _e176 = lod_2;
        param_23 = _e176;
        let _e177 = sum_1;
        param_24 = _e177;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e178 = param_24;
        sum_1 = _e178;
    }
    let _e180 = sum_1.alpha;
    share = (1f / max(_e180, 0.001f));
    let _e184 = sum_1.color;
    let _e185 = share;
    (*color) = (_e184 * _e185);
    let _e188 = sum_1.normal;
    (*normal) = _e188;
    let _e190 = sum_1.material;
    let _e191 = share;
    (*material) = (_e190 * _e191);
    let _e193 = cardPoint_1;
    let _e194 = toward_1;
    let _e196 = sum_1.reach;
    let _e197 = share;
    (*point) = (_e193 + (_e194 * (_e196 * _e197)));
    let _e202 = sum_1.reach;
    let _e203 = share;
    let _e205 = range;
    cardLift = min(((_e202 * _e203) / _e205), 0.95f);
    let _e208 = cardLift;
    param_25 = _e208;
    let _e209 = impostorDepth_u0028_f1_u003b((&param_25));
    gl_FragDepth = _e209;
    let _e211 = sum_1.alpha;
    return _e211;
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
fn main(@location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @builtin(frag_depth) f32 {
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
    let _e19 = gl_FragDepth;
    return _e19;
}
