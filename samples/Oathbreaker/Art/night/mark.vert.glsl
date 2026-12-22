// A thin box around a mark. The surface function needs its axes, which travel as the normal and the color.
void vertex(inout Vertex v, VertexInput i) {
    v.normal = normalize(i.transform[1].xyz);
    v.color = vec4(normalize(i.transform[2].xyz), length(i.transform[2].xyz) * .5);
}
