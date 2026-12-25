// Grains in a box around the camera. The wind carries each along, so moving the camera moves through them. The vertex color holds the
// place in the box and a random number.
void vertex(inout Vertex v, VertexInput i) {
    const vec3 box = vec3(22., 7., 22.);
    vec3 own = i.color.rgb;
    float r = i.color.a;
    vec3 fly = blown.xyz * (.8 + .4 * r);
    vec3 at = own * box + fly + .3 * vec3(sin(i.time * (1.1 + r) + own.y * 40.), .6 * sin(i.time * (1.7 + r) + own.x * 40.), cos(i.time * (1.3 + r) + own.z * 40.));
    vec3 from = mod(at - i.eye, box) - box * .5, there = i.eye + from;
    vec3 to = normalize(-from), way = normalize(vec3(breeze.x, breeze.y * .2 - .001, breeze.z));
    vec3 along = normalize(way - to * dot(way, to)), side = cross(to, along);
    float size = max(mix(.002, mix(.0025, .0048, cold.x), r * r), .0009 * length(from));
    v.position = there + along * i.local.x * mix(.012, mix(.05, .018, cold.x), own.y * own.y) + side * i.local.y * size;
    v.normal = to;
    vec3 rim = abs(from) / (box * .5);
    float fade = (1. - smoothstep(.7, 1., max(rim.x, max(rim.y, rim.z)))) * smoothstep(1.2, 3., length(from));
    v.color = vec4(own, fade * step(r, cold.y) * mix(.15, .6, own.x));
}
