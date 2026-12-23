// The builders put all detail into the vertices. Single hairs differ a little in tone.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb;
}
