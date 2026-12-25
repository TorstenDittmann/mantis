// Cloth beats in the wind where it is loose, which the alpha of the vertex colour says.
void vertex(inout Vertex v, VertexInput i) {
    float loose = i.color.a;
    if (loose > .001) {
        vec3 wind = windAt(v.position, i.time);
        float speed = min(length(wind.xz), 30.), t = i.time * (3. + .32 * speed);
        vec2 q = i.uv * 2.1;
        float wave = sin(q.x * 2.7 + q.y * 1.3 - t * 2.1) + .6 * sin(q.x * 5.1 - q.y * 3.7 - t * 3.7 + 1.) + .35 * sin(q.y * 9.1 - t * 6.3);
        v.position += v.normal * wave * loose * (.004 + .0042 * speed) + vec3(wind.x, 0., wind.z) * loose * .0035;
        v.normal += (cos(q.x * 2.7 + q.y * 1.3 - t * 2.1) * loose * .012 * speed) * vec3(.7, .2, -.6);
    }
}
