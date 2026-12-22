struct ImpostorPoint {
    color: vec3<f32>,
    alpha: f32,
    normal: vec3<f32>,
    material: vec4<f32>,
    reach: f32,
}

struct Card {
    cameraData: array<vec4<f32>, 20>,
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
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewRows_1: vec4<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn impostorOrder_u0028_vf3_u003b(p: ptr<function, vec3<f32>>) -> f32 {
    var cell: vec3<i32>;
    var h: u32;

    let _e55 = (*p);
    let _e58 = unnamed.impostorTile[0u];
    let _e62 = unnamed.impostorCenter[3u];
    cell = (vec3<i32>(floor(((_e55 * _e58) / vec3((6f * _e62))))) + vec3(512i));
    let _e71 = cell[0u];
    let _e75 = cell[1u];
    let _e80 = cell[2u];
    h = (((bitcast<u32>(_e71) * 2654435761u) ^ (bitcast<u32>(_e75) * 2246822519u)) ^ (bitcast<u32>(_e80) * 3266489917u));
    let _e84 = h;
    let _e85 = h;
    h = ((_e84 ^ (_e85 >> u32(15i))) * 2146121005u);
    let _e90 = h;
    let _e91 = h;
    h = ((_e90 ^ (_e91 >> u32(14i))) * 2221713035u);
    let _e96 = h;
    let _e97 = h;
    return (f32(((_e96 ^ (_e97 >> u32(16i))) >> u32(8i))) / 16777216f);
}

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at: ptr<function, vec2<f32>>, cell_1: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e56 = (*lod);
    let _e61 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e56)))) / _e61.xy);
    let _e65 = (*cell_1);
    let _e66 = (*at);
    let _e67 = inset;
    let _e68 = inset;
    let _e75 = unnamed.impostorShape[1u];
    let _e78 = unnamed.impostorShape[2u];
    let _e81 = unnamed.impostorTile[3u];
    return ((_e65 + clamp(_e66, _e67, (vec2(1f) - _e68))) / vec2<f32>(_e75, (_e78 * (1f + _e81))));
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
    var phi_311_: bool;
    var phi_347_: bool;
    var phi_353_: bool;
    var phi_371_: bool;
    var phi_382_: bool;

    let _e86 = (*view)[3u];
    if (_e86 <= 0f) {
        return;
    }
    let _e88 = (*view);
    d = _e88.xyz;
    let _e91 = d[2u];
    let _e93 = d[0u];
    right = normalize(vec3<f32>(_e91, 0f, -(_e93)));
    let _e97 = d;
    let _e98 = right;
    up = cross(_e97, _e98);
    let _e100 = d;
    level = length(_e100.xz);
    let _e105 = unnamed.impostorCenter[3u];
    wide = _e105;
    let _e108 = unnamed.impostorShape[0u];
    tall = _e108;
    let _e109 = wide;
    let _e110 = tall;
    let _e111 = level;
    let _e113 = wide;
    let _e115 = d[1u];
    size = vec2<f32>(_e109, ((_e110 * _e111) + (_e113 * _e115)));
    let _e119 = wide;
    let _e120 = level;
    let _e122 = tall;
    let _e124 = d[1u];
    deep = ((_e119 * _e120) + (_e122 * _e124));
    let _e127 = (*toward);
    let _e128 = d;
    lean = max(dot(_e127, _e128), 0.3f);
    let _e131 = cardPoint_1;
    let _e132 = right;
    let _e134 = cardPoint_1;
    let _e135 = up;
    at_1 = vec2<f32>(dot(_e131, _e132), dot(_e134, _e135));
    let _e138 = (*toward);
    let _e139 = right;
    let _e141 = (*toward);
    let _e142 = up;
    along = vec2<f32>(dot(_e138, _e139), dot(_e141, _e142));
    let _e145 = at_1;
    let _e147 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e145) / _e147));
    let _e150 = uv;
    param = _e150;
    let _e151 = (*cell_2);
    param_1 = _e151;
    let _e152 = (*lod_1);
    param_2 = _e152;
    let _e153 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e154 = (*lod_1);
    let _e155 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e153, _e154);
    depth = ((_e155.z * 2f) - 1f);
    let _e159 = depth;
    let _e160 = deep;
    let _e162 = cardPoint_1;
    let _e163 = d;
    let _e166 = lean;
    reach = (((_e159 * _e160) - dot(_e162, _e163)) / _e166);
    let _e168 = at_1;
    let _e169 = along;
    let _e170 = reach;
    let _e174 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e168 + (_e169 * _e170))) / _e174));
    let _e177 = uv;
    let _e179 = any((_e177 < vec2<f32>(0f, 0f)));
    phi_311_ = _e179;
    if !(_e179) {
        let _e181 = uv;
        phi_311_ = any((_e181 > vec2<f32>(1f, 1f)));
    }
    let _e185 = phi_311_;
    if _e185 {
        return;
    }
    let _e186 = uv;
    place = _e186;
    let _e187 = uv;
    param_3 = _e187;
    let _e188 = (*cell_2);
    param_4 = _e188;
    let _e189 = (*lod_1);
    param_5 = _e189;
    let _e190 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e190;
    let _e191 = uv;
    let _e192 = (*lod_1);
    let _e193 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e191, _e192);
    base = _e193;
    order = 0f;
    let _e195 = cardAutumn_1[3u];
    let _e196 = (_e195 < 1f);
    phi_347_ = _e196;
    if !(_e196) {
        let _e199 = viewColumns_1[3u];
        phi_347_ = (_e199 > 0f);
    }
    let _e202 = phi_347_;
    phi_353_ = _e202;
    if _e202 {
        let _e204 = base[3u];
        phi_353_ = (_e204 > 0f);
    }
    let _e207 = phi_353_;
    if _e207 {
        let _e208 = cardPoint_1;
        let _e209 = (*toward);
        let _e210 = reach;
        param_6 = (_e208 + (_e209 * _e210));
        let _e213 = impostorOrder_u0028_vf3_u003b((&param_6));
        order = _e213;
    }
    let _e215 = cardAutumn_1[3u];
    let _e216 = (_e215 < 1f);
    phi_371_ = _e216;
    if _e216 {
        let _e218 = base[3u];
        phi_371_ = (_e218 > 0f);
    }
    let _e221 = phi_371_;
    phi_382_ = _e221;
    if _e221 {
        let _e222 = order;
        let _e226 = cardAutumn_1[3u];
        phi_382_ = (((_e222 * 0.998f) + 0.001f) >= _e226);
    }
    let _e229 = phi_382_;
    if _e229 {
        let _e230 = (*cell_2);
        let _e233 = unnamed.impostorShape[2u];
        let _e236 = place;
        param_7 = _e236;
        param_8 = (_e230 + vec2<f32>(0f, _e233));
        let _e237 = (*lod_1);
        param_9 = _e237;
        let _e238 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_7), (&param_8), (&param_9));
        uv = _e238;
        let _e239 = uv;
        let _e240 = (*lod_1);
        let _e241 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e239, _e240);
        base = _e241;
    }
    let _e243 = (*view)[3u];
    let _e245 = base[3u];
    weight = (_e243 * _e245);
    let _e247 = weight;
    if (_e247 <= 0f) {
        return;
    }
    let _e249 = weight;
    let _e251 = (*sum).alpha;
    (*sum).alpha = (_e251 + _e249);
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

    let _e79 = unnamed.impostorTile;
    let _e84 = unnamed.impostorCenter[3u];
    let _e87 = unnamed.impostorShape[0u];
    texels = ((_e79.xy * 0.5f) / vec2<f32>(_e84, _e87));
    let _e90 = cardPoint_1;
    let _e91 = dpdx(_e90);
    dx = _e91;
    let _e92 = cardPoint_1;
    let _e93 = dpdy(_e92);
    dy = _e93;
    let _e94 = dx;
    let _e95 = dx;
    let _e97 = dy;
    let _e98 = dy;
    let _e105 = texels[0u];
    let _e107 = texels[1u];
    let _e114 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e94, _e95), dot(_e97, _e98)), 0.000000000001f))) + log2(max(_e105, _e107))) - 0.5f), 0f, _e114);
    let _e116 = cardEye_1;
    let _e117 = cardPoint_1;
    toward_1 = normalize((_e116 - _e117));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e121 = viewColumns_1[0u];
    let _e123 = viewRows_1[0u];
    let _e125 = view0_1;
    param_10 = _e125;
    param_11 = vec2<f32>(_e121, _e123);
    let _e126 = toward_1;
    param_12 = _e126;
    let _e127 = lod_2;
    param_13 = _e127;
    let _e128 = sum_1;
    param_14 = _e128;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_10), (&param_11), (&param_12), (&param_13), (&param_14));
    let _e129 = param_14;
    sum_1 = _e129;
    let _e131 = sum_1.alpha;
    let _e133 = view1_1[3u];
    let _e136 = view2_1[3u];
    if (((_e131 + _e133) + _e136) >= 0.49f) {
        let _e140 = viewColumns_1[1u];
        let _e142 = viewRows_1[1u];
        let _e144 = view1_1;
        param_15 = _e144;
        param_16 = vec2<f32>(_e140, _e142);
        let _e145 = toward_1;
        param_17 = _e145;
        let _e146 = lod_2;
        param_18 = _e146;
        let _e147 = sum_1;
        param_19 = _e147;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_15), (&param_16), (&param_17), (&param_18), (&param_19));
        let _e148 = param_19;
        sum_1 = _e148;
    }
    let _e150 = sum_1.alpha;
    let _e152 = view2_1[3u];
    if ((_e150 + _e152) >= 0.49f) {
        let _e156 = viewColumns_1[2u];
        let _e158 = viewRows_1[2u];
        let _e160 = view2_1;
        param_20 = _e160;
        param_21 = vec2<f32>(_e156, _e158);
        let _e161 = toward_1;
        param_22 = _e161;
        let _e162 = lod_2;
        param_23 = _e162;
        let _e163 = sum_1;
        param_24 = _e163;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_20), (&param_21), (&param_22), (&param_23), (&param_24));
        let _e164 = param_24;
        sum_1 = _e164;
    }
    let _e166 = sum_1.alpha;
    share = (1f / max(_e166, 0.001f));
    let _e170 = sum_1.color;
    let _e171 = share;
    (*color) = (_e170 * _e171);
    let _e174 = sum_1.normal;
    (*normal) = _e174;
    let _e176 = sum_1.material;
    let _e177 = share;
    (*material) = (_e176 * _e177);
    let _e179 = cardPoint_1;
    let _e180 = toward_1;
    let _e182 = sum_1.reach;
    let _e183 = share;
    (*point) = (_e179 + (_e180 * (_e182 * _e183)));
    let _e188 = sum_1.alpha;
    return _e188;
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

    let _e60 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_25), (&param_26), (&param_27), (&param_28));
    let _e61 = param_25;
    color_1 = _e61;
    let _e62 = param_26;
    normal_1 = _e62;
    let _e63 = param_27;
    material_1 = _e63;
    let _e64 = param_28;
    point_1 = _e64;
    if (_e60 < 0.5f) {
        discard;
    }
    return;
}

@fragment
fn main(@location(6) cardPoint: vec3<f32>, @location(14) @interpolate(flat) cardAutumn: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec4<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(12) @interpolate(flat) viewRows: vec4<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) {
    cardPoint_1 = cardPoint;
    cardAutumn_1 = cardAutumn;
    viewColumns_1 = viewColumns;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
}
