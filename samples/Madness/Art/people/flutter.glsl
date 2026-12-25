// The skirt of the parka and other loose edges in the wind. What is left of the alpha between two fabrics says how loose a place is.
void vertex(inout Vertex v, VertexInput i) {
    float a = i.color.a * 8., kind = floor(a), loose = clamp((fract(a) - .02) / .9, 0., 1.);
    if (kind == 5. || loose < .01) return;
    vec3 wind = i.instance.xyz; float force = length(wind); if (force < .05) return;
    vec3 way = wind / force; float along = dot(v.position, way), t = i.time * (2.2 + min(force, 20.) * .28);
    float beat = sin(along * 9. - t * 3.1 + v.position.y * 5.) * .6 + sin(along * 17. - t * 5.3 + i.local.x * 7.) * .4;
    // It lifts towards the hidden side, and the side to the wind is pressed on.
    float hidden = .35 + .65 * smoothstep(-.4, .8, dot(normalize(v.normal), way)), lift = min(force * .0075, .13);
    vec3 blown = loose * hidden * (way * (lift + beat * lift * .42) + vec3(0., 1., 0.) * (lift * .35 + beat * lift * .15)), away = normalize(v.normal);
    // Cloth that is blown at the body slides along it and does not go into it.
    v.position += blown - away * min(0., dot(blown, away));
}
