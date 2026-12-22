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
var<private> cardEye_1: vec3<f32>;
var<private> view0_1: vec4<f32>;
var<private> viewColumns_1: vec3<f32>;
var<private> viewRows_1: vec3<f32>;
var<private> view1_1: vec4<f32>;
var<private> view2_1: vec4<f32>;

fn impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b(at: ptr<function, vec2<f32>>, cell: ptr<function, vec2<f32>>, lod: ptr<function, f32>) -> vec2<f32> {
    var inset: vec2<f32>;

    let _e47 = (*lod);
    let _e52 = unnamed.impostorTile;
    inset = (vec2((0.5f * exp2(ceil(_e47)))) / _e52.xy);
    let _e56 = (*cell);
    let _e57 = (*at);
    let _e58 = inset;
    let _e59 = inset;
    let _e65 = unnamed.impostorShape;
    return ((_e56 + clamp(_e57, _e58, (vec2(1f) - _e59))) / _e65.yz);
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
    var phi_279_: bool;

    let _e71 = (*view)[3u];
    if (_e71 <= 0f) {
        return;
    }
    let _e73 = (*view);
    d = _e73.xyz;
    let _e76 = d[2u];
    let _e78 = d[0u];
    right = normalize(vec3<f32>(_e76, 0f, -(_e78)));
    let _e82 = d;
    let _e83 = right;
    up = cross(_e82, _e83);
    let _e85 = d;
    level = length(_e85.xz);
    let _e90 = unnamed.impostorCenter[3u];
    wide = _e90;
    let _e93 = unnamed.impostorShape[0u];
    tall = _e93;
    let _e94 = wide;
    let _e95 = tall;
    let _e96 = level;
    let _e98 = wide;
    let _e100 = d[1u];
    size = vec2<f32>(_e94, ((_e95 * _e96) + (_e98 * _e100)));
    let _e104 = wide;
    let _e105 = level;
    let _e107 = tall;
    let _e109 = d[1u];
    deep = ((_e104 * _e105) + (_e107 * _e109));
    let _e112 = (*toward);
    let _e113 = d;
    lean = max(dot(_e112, _e113), 0.3f);
    let _e116 = cardPoint_1;
    let _e117 = right;
    let _e119 = cardPoint_1;
    let _e120 = up;
    at_1 = vec2<f32>(dot(_e116, _e117), dot(_e119, _e120));
    let _e123 = (*toward);
    let _e124 = right;
    let _e126 = (*toward);
    let _e127 = up;
    along = vec2<f32>(dot(_e123, _e124), dot(_e126, _e127));
    let _e130 = at_1;
    let _e132 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * _e130) / _e132));
    let _e135 = uv;
    param = _e135;
    let _e136 = (*cell_1);
    param_1 = _e136;
    let _e137 = (*lod_1);
    param_2 = _e137;
    let _e138 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param), (&param_1), (&param_2));
    let _e139 = (*lod_1);
    let _e140 = textureSampleLevel(impostorSurfaceTexture, impostorSurfaceSampler, _e138, _e139);
    depth = ((_e140.z * 2f) - 1f);
    let _e144 = depth;
    let _e145 = deep;
    let _e147 = cardPoint_1;
    let _e148 = d;
    let _e151 = lean;
    reach = (((_e144 * _e145) - dot(_e147, _e148)) / _e151);
    let _e153 = at_1;
    let _e154 = along;
    let _e155 = reach;
    let _e159 = size;
    uv = (vec2<f32>(0.5f, 0.5f) + ((vec2<f32>(0.5f, -0.5f) * (_e153 + (_e154 * _e155))) / _e159));
    let _e162 = uv;
    let _e164 = any((_e162 < vec2<f32>(0f, 0f)));
    phi_279_ = _e164;
    if !(_e164) {
        let _e166 = uv;
        phi_279_ = any((_e166 > vec2<f32>(1f, 1f)));
    }
    let _e170 = phi_279_;
    if _e170 {
        return;
    }
    let _e171 = uv;
    param_3 = _e171;
    let _e172 = (*cell_1);
    param_4 = _e172;
    let _e173 = (*lod_1);
    param_5 = _e173;
    let _e174 = impostorTexel_u0028_vf2_u003b_vf2_u003b_f1_u003b((&param_3), (&param_4), (&param_5));
    uv = _e174;
    let _e175 = uv;
    let _e176 = (*lod_1);
    let _e177 = textureSampleLevel(impostorColorTexture, impostorColorSampler, _e175, _e176);
    base = _e177;
    let _e179 = (*view)[3u];
    let _e181 = base[3u];
    weight = (_e179 * _e181);
    let _e183 = weight;
    if (_e183 <= 0f) {
        return;
    }
    let _e185 = weight;
    let _e187 = (*sum).alpha;
    (*sum).alpha = (_e187 + _e185);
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

    let _e70 = unnamed.impostorTile;
    let _e75 = unnamed.impostorCenter[3u];
    let _e78 = unnamed.impostorShape[0u];
    texels = ((_e70.xy * 0.5f) / vec2<f32>(_e75, _e78));
    let _e81 = cardPoint_1;
    let _e82 = dpdx(_e81);
    dx = _e82;
    let _e83 = cardPoint_1;
    let _e84 = dpdy(_e83);
    dy = _e84;
    let _e85 = dx;
    let _e86 = dx;
    let _e88 = dy;
    let _e89 = dy;
    let _e96 = texels[0u];
    let _e98 = texels[1u];
    let _e105 = unnamed.impostorTile[2u];
    lod_2 = clamp((((0.5f * log2(max(max(dot(_e85, _e86), dot(_e88, _e89)), 0.000000000001f))) + log2(max(_e96, _e98))) - 0.5f), 0f, _e105);
    let _e107 = cardEye_1;
    let _e108 = cardPoint_1;
    toward_1 = normalize((_e107 - _e108));
    sum_1 = ImpostorPoint(vec3<f32>(0f, 0f, 0f), 0f, vec3<f32>(0f, 0f, 0f), vec4<f32>(0f, 0f, 0f, 0f), 0f);
    let _e112 = viewColumns_1[0u];
    let _e114 = viewRows_1[0u];
    let _e116 = view0_1;
    param_6 = _e116;
    param_7 = vec2<f32>(_e112, _e114);
    let _e117 = toward_1;
    param_8 = _e117;
    let _e118 = lod_2;
    param_9 = _e118;
    let _e119 = sum_1;
    param_10 = _e119;
    impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_6), (&param_7), (&param_8), (&param_9), (&param_10));
    let _e120 = param_10;
    sum_1 = _e120;
    let _e122 = sum_1.alpha;
    let _e124 = view1_1[3u];
    let _e127 = view2_1[3u];
    if (((_e122 + _e124) + _e127) >= 0.49f) {
        let _e131 = viewColumns_1[1u];
        let _e133 = viewRows_1[1u];
        let _e135 = view1_1;
        param_11 = _e135;
        param_12 = vec2<f32>(_e131, _e133);
        let _e136 = toward_1;
        param_13 = _e136;
        let _e137 = lod_2;
        param_14 = _e137;
        let _e138 = sum_1;
        param_15 = _e138;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_11), (&param_12), (&param_13), (&param_14), (&param_15));
        let _e139 = param_15;
        sum_1 = _e139;
    }
    let _e141 = sum_1.alpha;
    let _e143 = view2_1[3u];
    if ((_e141 + _e143) >= 0.49f) {
        let _e147 = viewColumns_1[2u];
        let _e149 = viewRows_1[2u];
        let _e151 = view2_1;
        param_16 = _e151;
        param_17 = vec2<f32>(_e147, _e149);
        let _e152 = toward_1;
        param_18 = _e152;
        let _e153 = lod_2;
        param_19 = _e153;
        let _e154 = sum_1;
        param_20 = _e154;
        impostorView_u0028_vf4_u003b_vf2_u003b_vf3_u003b_f1_u003b_struct_u002d_ImpostorPoint_u002d_vf3_u002d_f1_u002d_vf3_u002d_vf4_u002d_f11_u003b((&param_16), (&param_17), (&param_18), (&param_19), (&param_20));
        let _e155 = param_20;
        sum_1 = _e155;
    }
    let _e157 = sum_1.alpha;
    share = (1f / max(_e157, 0.001f));
    let _e161 = sum_1.color;
    let _e162 = share;
    (*color) = (_e161 * _e162);
    let _e165 = sum_1.normal;
    (*normal) = _e165;
    let _e167 = sum_1.material;
    let _e168 = share;
    (*material) = (_e167 * _e168);
    let _e170 = cardPoint_1;
    let _e171 = toward_1;
    let _e173 = sum_1.reach;
    let _e174 = share;
    (*point) = (_e170 + (_e171 * (_e173 * _e174)));
    let _e179 = sum_1.alpha;
    return _e179;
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
    var current: vec2<f32>;
    var previous: vec2<f32>;
    var local: vec4<f32>;

    let _e54 = impostorAt_u0028_vf3_u003b_vf3_u003b_vf4_u003b_vf3_u003b((&param_21), (&param_22), (&param_23), (&param_24));
    let _e55 = param_21;
    color_1 = _e55;
    let _e56 = param_22;
    normal_1 = _e56;
    let _e57 = param_23;
    material_1 = _e57;
    let _e58 = param_24;
    point_1 = _e58;
    if (_e54 < 0.5f) {
        discard;
    }
    let _e60 = currentClip_1;
    let _e63 = currentClip_1[3u];
    current = (_e60.xy / vec2(_e63));
    let _e66 = previousClip_1;
    let _e69 = previousClip_1[3u];
    previous = (_e66.xy / vec2(max(_e69, 0.000001f)));
    let _e74 = previousClip_1[3u];
    if (_e74 > 0.000001f) {
        let _e76 = current;
        let _e77 = previous;
        let _e78 = (_e76 - _e77);
        let _e80 = gl_FragCoord_1[2u];
        local = vec4<f32>(_e78.x, _e78.y, _e80, 1f);
    } else {
        let _e85 = gl_FragCoord_1[2u];
        local = vec4<f32>(0f, 0f, _e85, 0.5f);
    }
    let _e87 = local;
    motion = _e87;
    return;
}

@fragment
fn main(@location(4) currentClip: vec4<f32>, @location(5) previousClip: vec4<f32>, @builtin(position) gl_FragCoord: vec4<f32>, @location(6) cardPoint: vec3<f32>, @location(7) @interpolate(flat) cardEye: vec3<f32>, @location(8) @interpolate(flat) view0_: vec4<f32>, @location(11) @interpolate(flat) viewColumns: vec3<f32>, @location(12) @interpolate(flat) viewRows: vec3<f32>, @location(9) @interpolate(flat) view1_: vec4<f32>, @location(10) @interpolate(flat) view2_: vec4<f32>) -> @location(0) vec4<f32> {
    currentClip_1 = currentClip;
    previousClip_1 = previousClip;
    gl_FragCoord_1 = gl_FragCoord;
    cardPoint_1 = cardPoint;
    cardEye_1 = cardEye;
    view0_1 = view0_;
    viewColumns_1 = viewColumns;
    viewRows_1 = viewRows;
    view1_1 = view1_;
    view2_1 = view2_;
    main_1();
    let _e21 = motion;
    return _e21;
}
