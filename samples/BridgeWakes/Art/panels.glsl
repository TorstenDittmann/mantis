// Architectural surfaces are mip-filtered PBR swatches. A warm practical
// behind a window throws more light than the weathered concrete around it.
void surface(inout Surface s, SurfaceInput i) {
    float depth = length(i.position-cameraPosition());
    vec3 photo = s.baseColor;
    float bright = max(photo.r,max(photo.g,photo.b));
    vec3 facade = photo*(.82+1.42*smoothstep(.09,.48,bright));
    float air = 1.-exp(-.004*max(0.,depth-49.));
    s.emissive = mix(facade,vec3(.036,.079,.149),air);
    s.baseColor = photo*.65;
    s.metallic = .27;
    s.roughness = .52;
    s.alpha = 1.;
}
