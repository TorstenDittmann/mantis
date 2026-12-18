// Plaited horsehair. The vertex colour carries the fibre tangent, so the two
// longitudinal highlights follow each strand rather than the ribbon.
void surface(inout Surface s, SurfaceInput i) {
    vec3 fibre = normalize(i.color.xyz + vec3(0., 1e-5, 0.));
    vec3 v = i.view, toSun = normalize(sun.xyz);
    float hue = fract(i.uv.x * .618);
    vec3 brown = mix(vec3(.041, .012, .006), vec3(.158, .054, .017), hue);
    float shaft = dot(fibre, normalize(toSun + v));
    float top = dot(fibre, normalize(vec3(.38, .92, .25) + v));
    float core = exp(-79. * (top + .19) * (top + .19));
    float secondary = exp(-56. * (shaft - .116) * (shaft - .116));
    float glint = pow(clamp(1. - abs(dot(s.normal, v)), 0., 1.), 3.);
    s.baseColor = brown * (.62 + .36 * i.uv.y) * 1.5;
    s.metallic = 0.;
    s.roughness = .5;
    s.emissive = (brown * 1.08 * secondary + vec3(.091, .064, .044) * core) * (.33 + .64 * hue) * .6
        + vec3(.62, .81, 1.) * glint * .05 * hue;
}
