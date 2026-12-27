// The ridge of an angry dog stands up (instance.w), and the coat of a wet one hangs down (instance.y). Only the dog is painted on its skin, the others wear fur over it.
void vertex(inout Vertex v, VertexInput i) {
    if (i.instance.x > .5 && (i.instance.x < 5.5 || i.instance.x > 6.5) || i.color.z > .5) return;
    v.position.y += .030 * i.instance.w * i.color.y - .006 * i.instance.y * step(.2, i.local.y);
}
