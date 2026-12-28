shader_type canvas_item;

uniform sampler2D fog_tex : filter_linear, repeat_disable;
uniform vec4 unexplored_color : source_color = vec4(0.032, 0.036, 0.056, 0.94);
uniform vec4 explored_color : source_color = vec4(0.058, 0.064, 0.098, 0.48);
uniform float u_time = 0.0;

float fog_hash(vec2 p) {
    // Sin-free FP16-safe hash for mobile GLES3 / WebGL2 (avoids mediump sin*43758 banding)
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float fog_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = fog_hash(i);
    float b = fog_hash(i + vec2(1.0, 0.0));
    float c = fog_hash(i + vec2(0.0, 1.0));
    float d = fog_hash(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
    vec2 texel = 1.0 / vec2(textureSize(fog_tex, 0));
    // Soft 9-tap Gaussian-weighted blur across neighboring fog tiles
    float v = 0.0;
    v += texture(fog_tex, UV).r * 0.25;
    v += texture(fog_tex, UV + vec2(texel.x, 0.0)).r * 0.125;
    v += texture(fog_tex, UV - vec2(texel.x, 0.0)).r * 0.125;
    v += texture(fog_tex, UV + vec2(0.0, texel.y)).r * 0.125;
    v += texture(fog_tex, UV - vec2(0.0, texel.y)).r * 0.125;
    v += texture(fog_tex, UV + vec2(texel.x, texel.y)).r * 0.0625;
    v += texture(fog_tex, UV + vec2(-texel.x, texel.y)).r * 0.0625;
    v += texture(fog_tex, UV + vec2(texel.x, -texel.y)).r * 0.0625;
    v += texture(fog_tex, UV + vec2(-texel.x, -texel.y)).r * 0.0625;

    // Gentle drifting wispy mist FBM modulation on fogged edges (skip fully clear & solid shroud pixels)
    float wisp = 0.0;
    if (v > 0.02 && v < 0.98) {
        vec2 mist_uv = UV * 16.0 + vec2(u_time * 0.045, u_time * 0.022);
        float mist = (fog_noise(mist_uv) * 0.65 + fog_noise(mist_uv * 2.1 - vec2(u_time * 0.03, 0.0)) * 0.35) - 0.5;
        wisp = (1.0 - smoothstep(0.65, 0.98, v)) * mist * 0.08;
    }
    float s = clamp(v + wisp, 0.0, 1.0);

    vec4 col = mix(unexplored_color, explored_color, smoothstep(0.10, 0.48, s));
    col = mix(col, vec4(0.0, 0.0, 0.0, 0.0), smoothstep(0.54, 0.94, s));
    COLOR = col;
}
