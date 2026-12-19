#version 450
// The level read by this step, then the larger level an upsample blends into.
layout(set = 2, binding = 0) uniform sampler2D source;
layout(set = 2, binding = 1) uniform sampler2D detail;
// Automatic exposure in stops at texel (0, 0). Read by the prefilter when step.z is 1.
layout(set = 2, binding = 2) uniform sampler2D exposureMap;
// Threshold, soft knee, scatter and intensity. See Mantis.Rendering.Bloom.
layout(location = 0) flat in vec4 bloom;
layout(location = 1) in vec2 texCoord;
// Step: 0 prefilters the world, 1 halves a level, 2 upsamples onto a larger one. Then exposure,
// then 1 to multiply by the automatic exposure.
layout(location = 2) flat in vec4 step;
layout(location = 0) out vec4 pixel;

// Thirteen bilinear taps over a 6x6 texel footprint (Jimenez 2014). Halving without it shimmers.
vec3 downsample(vec2 uv) {
    vec2 t = 1. / vec2(textureSize(source, 0));
    vec3 center = texture(source, uv).rgb;
    vec3 inner = texture(source, uv + t * vec2(-1., -1.)).rgb + texture(source, uv + t * vec2(1., -1.)).rgb
               + texture(source, uv + t * vec2(-1., 1.)).rgb + texture(source, uv + t * vec2(1., 1.)).rgb;
    vec3 corners = texture(source, uv + t * vec2(-2., -2.)).rgb + texture(source, uv + t * vec2(2., -2.)).rgb
                 + texture(source, uv + t * vec2(-2., 2.)).rgb + texture(source, uv + t * vec2(2., 2.)).rgb;
    vec3 edges = texture(source, uv + t * vec2(0., -2.)).rgb + texture(source, uv + t * vec2(-2., 0.)).rgb
               + texture(source, uv + t * vec2(2., 0.)).rgb + texture(source, uv + t * vec2(0., 2.)).rgb;
    return center * .125 + inner * .125 + corners * .03125 + edges * .0625;
}

// A 3x3 tent over the smaller level.
vec3 upsample(vec2 uv) {
    vec2 t = 1. / vec2(textureSize(source, 0));
    vec3 sum = texture(source, uv).rgb * 4.;
    sum += (texture(source, uv + vec2(t.x, 0.)).rgb + texture(source, uv - vec2(t.x, 0.)).rgb
          + texture(source, uv + vec2(0., t.y)).rgb + texture(source, uv - vec2(0., t.y)).rgb) * 2.;
    sum += texture(source, uv + t).rgb + texture(source, uv - t).rgb
         + texture(source, uv + vec2(t.x, -t.y)).rgb + texture(source, uv + vec2(-t.x, t.y)).rgb;
    return sum / 16.;
}

void main() {
    vec3 rgb;
    if (step.x < .5) {
        // Exposed linear light, capped so a single hot texel cannot flash the whole frame.
        float exposure = step.y * (step.z > .5 ? exp2(texelFetch(exposureMap, ivec2(0), 0).x) : 1.);
        rgb = min(max(downsample(texCoord), vec3(0.)) * exposure, vec3(256.));
        float brightness = max(rgb.r, max(rgb.g, rgb.b));
        float knee = bloom.y;
        float soft = clamp(brightness - bloom.x + knee, 0., 2. * knee);
        soft = soft * soft / (4. * knee + 1e-5);
        rgb *= max(soft, brightness - bloom.x) / max(brightness, 1e-5);
    } else if (step.x < 1.5) {
        rgb = downsample(texCoord);
    } else {
        rgb = mix(texture(detail, texCoord).rgb, upsample(texCoord), mix(.05, .95, bloom.z));
    }
    pixel = vec4(rgb, 1.);
}
