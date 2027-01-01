// Adapted from https://vgpu.sh/primitives/thin-film-iridescence (MIT, see vgpu-LICENSE.txt).
// Belcour and Barla (2017), two-interface Airy sum. Complex values use (real, imaginary).
vec2 vgpuFilmAmplitude(vec2 a, vec2 b) {
    vec2 d = a + b;
    return vec2(dot(a - b, d), 2. * (a.y * b.x - a.x * b.y)) / dot(d, d);
}

// |(a + b exp(i phase)) / (1 + a b exp(i phase))|^2. Front amplitude a is real.
float vgpuFilmPower(float a, vec2 b, vec2 phase) {
    float interference = 2. * a * dot(b, phase);
    float power = dot(b, b);
    return (a * a + power + interference) / max(1e-12, 1. + a * a * power + interference);
}

// CIE 1931 multi-lobe fit of Wyman, Sloan and Shirley (2013).
// Copyright (c) 2013 JournalOfComputerGraphicsTechniques (MIT, see vgpu-LICENSE.txt).
float vgpuFilmLobe(float nm, float center, float below, float above) {
    float x = (nm - center) * (nm < center ? below : above);
    return exp(-.5 * x * x);
}

vec3 vgpuFilmWeight(float nm) {
    vec3 xyz = vec3(
        .362 * vgpuFilmLobe(nm, 442., .0624, .0374) + 1.056 * vgpuFilmLobe(nm, 599.8, .0264, .0323)
            - .065 * vgpuFilmLobe(nm, 501.1, .049, .0382),
        .821 * vgpuFilmLobe(nm, 568.8, .0213, .0247) + .286 * vgpuFilmLobe(nm, 530.9, .0613, .0322),
        1.217 * vgpuFilmLobe(nm, 437., .0845, .0278) + .681 * vgpuFilmLobe(nm, 459., .0385, .0725));
    return mat3(3.2404542, -.969266, .0556434, -1.5371385, 1.8760108, -.2040259,
                -.4985314, .041556, 1.0572252) * xyz;
}

float vgpuFilmIndex(vec3 rgb, float nm) {
    float t = clamp((nm - 450.) / 100., 0., 2.);
    return t < 1. ? mix(rgb.b, rgb.g, t) : mix(rgb.g, rgb.r, t - 1.);
}

vec3 vgpuThinFilmFresnel(float cosine, float thickness, float film, vec3 eta, vec3 kappa) {
    float c1 = clamp(cosine, 0., 1.);
    float sin2 = 1. - c1 * c1;
    if (c1 == 0. || sin2 >= film * film) return vec3(1.);
    float c2 = sqrt(1. - sin2 / (film * film));
    float rs = (c1 - film * c2) / (c1 + film * c2);
    float rp = (film * c1 - c2) / (film * c1 + c2);
    float path = 12.56637061436 * film * thickness * c2;
    vec3 color = vec3(0.), white = vec3(0.);
    for (int j = 0; j < 32; ++j) {
        float nm = 380. + (float(j) + .5) * 12.5;
        float n = vgpuFilmIndex(eta, nm), k = vgpuFilmIndex(kappa, nm);
        vec2 n2 = vec2(n * n - k * k, 2. * n * k);
        // n_base * cos(theta_base) by Snell's law. Take the principal complex square root.
        vec2 q = n2 - vec2(sin2, 0.);
        float large = sqrt(.5 * (length(q) + abs(q.x)));
        float small = q.y / max(2. * large, 1e-20);
        vec2 nc = q.x >= 0. ? vec2(large, small) : vec2(small, large);
        vec2 s = vgpuFilmAmplitude(vec2(film * c2, 0.), nc);
        vec2 p = vgpuFilmAmplitude(n2 * c2, nc * film);
        vec2 phase = vec2(cos(path / nm), -sin(path / nm));
        vec3 w = vgpuFilmWeight(nm);
        color += w * .5 * (vgpuFilmPower(rs, s, phase) + vgpuFilmPower(rp, p, phase));
        white += w;
    }
    return color / white;
}

vec3 vgpuThinFilmFresnel(float cosine, float thickness, float film, float baseIndex) {
    return vgpuThinFilmFresnel(cosine, thickness, film, vec3(baseIndex), vec3(0.));
}
