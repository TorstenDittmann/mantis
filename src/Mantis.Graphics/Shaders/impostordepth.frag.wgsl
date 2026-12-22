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
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewColumns_1: vec3<f32>;
var<private> viewRows_1: vec3<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at: ptr<function, vec2<f32>>, cell: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e42 = (*lod);
    let _e47 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e42)))) / _e47.xy);
    let _e51 = (*cell);
    let _e52 = (*at);
    let _e53 = inset;
    let _e54 = inset;
    let _e60 = unnamed.impostorShape;
    return ((_e51 + clamp(_e52, _e53, (vec2(1f) - _e54))) / _e60.yz);
}

fn impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b(view: ptr<function, vec4<f32>>, cell_1: ptr<function, vec2<f32>>, toward: ptr<function, vec3<f32>>, lod_1: ptr<function, f32>, sum: ptr<function, ImpostorPoint>) {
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
    var param_3: vec2<f32>;
    var param_4: vec2<f32>;
    var param_5: f32;
    var base: vec4<f32>;
    var weight: f32;
    var phi_237_: bool;

    let _e66 = (*view)[3u];
    if (_e66 <= 0f) {
        return;
    }
    let _e68 = (*view);
    d = _e68.xyz;
    let _e71 = d[2u];
    let _e73 = d[0u];
    right = normalize(vec3<f32>(_e71, 0f, -(_e73)));
    let _e77 = d;
    let _e78 = right;
    up = cross(_e77, _e78);
    let _e80 = d;
    level = length(_e80.xz);
    let _e85 = unnamed.impostorCenter[3u];
    wide = _e85;
    let _e88 = unnamed.impostorShape[0u];
    tall = _e88;
    let _e89 = wide;
    let _e90 = tall;
    let _e91 = level;
    let _e93 = wide;
    let _e95 = d[1u];
    size = vec2<f32>(_e89, ((_e90 * _e91) + (_e93 * _e95)));
    let _e99 = wide;
    let _e100 = level;
    let _e102 = tall;
    let _e104 = d[1u];
    deep = ((_e99 * _e100) + (_e102 * _e104));
    let _e107 = (*toward);
    let _e108 = d;
    lean = max(dot(_e107, _e108), 0.3f);
    let _e111 = cardPoint_1;
    let _e112 = right;
    let _e114 = cardPoint_1;
    let _e115 = up;
    at_1 = vec2<f32>(dot(_e111, _e112), dot(_e114, _e115));
    let _e118 = (*toward);
    let _e119 = right;
    let _e121 = (*toward);
    let _e122 = up;
    along = vec2<f32>(dot(_e118, _e119), dot(_e121, _e122));
    let _e125 = at_1;
    let _e127 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e125) / _e127));
    let _e130 = uv;
    param = _e130;
    let _e131 = (*cell_1);
    param_1 = _e131;
    let _e132 = (*lod_1);
    param_2 = _e132;
    let _e133 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e134 = (*lod_1);
    let _e135 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e133, _e134);
    depth = ((_e135.z * 2f) - 1f);
    let _e139 = depth;
    let _e140 = deep;
    let _e142 = cardPoint_1;
    let _e143 = d;
    let _e146 = lean;
    reach = (((_e139 * _e140) - dot(_e142, _e143)) / _e146);
    let _e148 = at_1;
    let _e149 = along;
    let _e150 = reach;
    let _e154 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e148 + (_e149 * _e150))) / _e154));
    let _e157 = uv;
    let _e159 = any((_e157 < vec2<f32>(0f, 0f)));
    phi_237_ = _e159;
    if !(_e159) {
        let _e161 = uv;
        phi_237_ = any((_e161 > vec2<f32>(1f, 1f)));
    }
    let _e165 = phi_237_;
    if _e165 {
        return;
    }
    let _e166 = uv;
    param_3 = _e166;
    let _e167 = (*cell_1);
    param_4 = _e167;
    let _e168 = (*lod_1);
    param_5 = _e168;
    let _e169 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e169;
    let _e170 = uv;
    let _e171 = (*lod_1);
    let _e172 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e170, _e171);
    base = _e172;
    let _e174 = (*view)[3u];
    let _e176 = base[3u];
    weight = (_e174 * _e176);
    let _e178 = weight;
    if (_e178 <= 0f) {
        return;
    }
    let _e180 = weight;
    let _e182 = (*sum).alpha;
    (*sum).alpha = (_e182 + _e180);
    return;
}

fn impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b(color: ptr<function, vec3<f32>>, normal: ptr<function, vec3<f32>>, material: ptr<function, vec4<f32>>, point: ptr<function, vec3<f32>>) -> f32 {
    var texels: vec2<f32>;
    var dx: vec3<f32>;
    var dy: vec3<f32>;
    var lod_2: f32;
    var toward_1: vec3<f32>;
    var sum_1: ImpostorPoint;
    var param_6: vec4<f32>;
    var param_7: vec2<f32>;
    var param_8: vec3<f32>;
    var param_9: f32;
    var param_10: ImpostorPoint;
    var param_11: vec4<f32>;
    var param_12: vec2<f32>;
    var param_13: vec3<f32>;
    var param_14: f32;
    var param_15: ImpostorPoint;
    var param_16: vec4<f32>;
    var param_17: vec2<f32>;
    var param_18: vec3<f32>;
    var param_19: f32;
    var param_20: ImpostorPoint;
    var share: f32;

    let _e65 = unnamed.impostorTile;
    let _e70 = unnamed.impostorCenter[3u];
    let _e73 = unnamed.impostorShape[0u];
    texels = ((_e65.xy * 0.5f) / vec2<f32>(_e70, _e73));
    let _e76 = cardPoint_1;
    let _e77 = dpdx(_e76);
    dx = _e77;
    let _e78 = cardPoint_1;
    let _e79 = dpdy(_e78);
    dy = _e79;
    let _e80 = dx;
    let _e81 = dx;
    let _e83 = dy;
    let _e84 = dy;
    let _e91 = texels[0u];
    let _e93 = texels[1u];
    let _e100 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e80, _e81), dot(_e83, _e84)), 0.000000000001f))) + log2(max(_e91, _e93))) - 0.5f), 0f, _e100);
    let _e102 = cardEye_1;
    let _e103 = cardPoint_1;
    toward_1 = normalize((_e102 - _e103));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e107 = viewColumns_1[0u];
    let _e109 = viewRows_1[0u];
    let _e111 = view0_1;
    param_6 = _e111;
    param_7 = vec2<f32>(_e107, _e109);
    let _e112 = toward_1;
    param_8 = _e112;
    let _e113 = lod_2;
    param_9 = _e113;
    let _e114 = sum_1;
    param_10 = _e114;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_6), (&param_7), (&param_8), (&param_9), (&param_10));
    let _e115 = param_10;
    sum_1 = _e115;
    let _e117 = sum_1.alpha;
    let _e119 = view1_1[3u];
    let _e122 = view2_1[3u];
    if (((_e117 + _e119) + _e122) >= 0.49f) {
        let _e126 = viewColumns_1[1u];
        let _e128 = viewRows_1[1u];
        let _e130 = view1_1;
        param_11 = _e130;
        param_12 = vec2<f32>(_e126, _e128);
        let _e131 = toward_1;
        param_13 = _e131;
        let _e132 = lod_2;
        param_14 = _e132;
        let _e133 = sum_1;
        param_15 = _e133;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_11), (&param_12), (&param_13), (&param_14), (&param_15));
        let _e134 = param_15;
        sum_1 = _e134;
    }
    let _e136 = sum_1.alpha;
    let _e138 = view2_1[3u];
    if ((_e136 + _e138) >= 0.49f) {
        let _e142 = viewColumns_1[2u];
        let _e144 = viewRows_1[2u];
        let _e146 = view2_1;
        param_16 = _e146;
        param_17 = vec2<f32>(_e142, _e144);
        let _e147 = toward_1;
        param_18 = _e147;
        let _e148 = lod_2;
        param_19 = _e148;
        let _e149 = sum_1;
        param_20 = _e149;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
        let _e150 = param_20;
        sum_1 = _e150;
    }
    let _e152 = sum_1.alpha;
    share = (1f / max(_e152, 0.001f));
    let _e156 = sum_1.color;
    let _e157 = share;
    (*color) = (_e156 * _e157);
    let _e160 = sum_1.normal;
    (*normal) = _e160;
    let _e162 = sum_1.material;
    let _e163 = share;
    (*material) = (_e162 * _e163);
    let _e165 = cardPoint_1;
    let _e166 = toward_1;
    let _e168 = sum_1.reach;
    let _e169 = share;
    (*point) = (_e165 + (_e166 * (_e168 * _e169)));
    let _e174 = sum_1.alpha;
    return _e174;
}

fn main_1() {
    var color_1: vec3<f32>;
    var normal_1: vec3<f32>;
    var material_1: vec4<f32>;
    var point_1: vec3<f32>;
    var param_21: vec3<f32>;
    var param_22: vec3<f32>;
    var param_23: vec4<f32>;
    var param_24: vec3<f32>;

    let _e46 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24));
    let _e47 = param_21;
    color_1 = _e47;
    let _e48 = param_22;
    normal_1 = _e48;
    let _e49 = param_23;
    material_1 = _e49;
    let _e50 = param_24;
    point_1 = _e50;
    if (_e46 < 0.5f) {
        discard;
    }
    return;
}

@fragment
fn main(@location(6) cardPoint: vec3<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec3<f32>, @location(12) @interpolate(flat) viewRows: vec3<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) {
    cardPoint_1 = cardPoint;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewColumns_1 = viewColumns;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
}
