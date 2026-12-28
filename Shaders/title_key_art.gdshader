shader_type canvas_item;

// Forsaken Lords — Living Title Key-Art Shader (v1.0.3, GLES3 / gl_compatibility / WebGL2 safe)
// Animates localized regions of title_key_art_16x9.jpg with zero extra texture lookups:
//   - Dragon fire breath directional FBM turbulence & ember shimmer
//   - Dragon upper wing-tip breathing undulation
//   - Fluttering Iron Crown castle banners & cavalry pennants
//   - Pulsing Xeno Hive bio-plasma green veins & eyes
//   - Violet Starfall meteor corona shimmer
//   - Catapult fireball & castle rampart fire flicker
//   - Sunlit valley river shimmer
//   - Periodic distant storm cloud lightning flash

uniform float u_time = 0.0;
uniform float u_lightning = 0.0;

varying vec4 v_mod;

void vertex() {
    v_mod = COLOR;
}

float tka_hash(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
}

float tka_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = tka_hash(i);
    float b = tka_hash(i + vec2(1.0, 0.0));
    float c = tka_hash(i + vec2(0.0, 1.0));
    float d = tka_hash(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float tka_fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.55;
    v += tka_noise(p) * amp; p *= 2.03; amp *= 0.5;
    v += tka_noise(p) * amp; p *= 2.01; amp *= 0.5;
    v += tka_noise(p) * amp;
    return v;
}

float tka_box(vec2 uv, vec2 lo, vec2 hi, float feather) {
    vec2 s1 = smoothstep(lo - feather, lo + feather, uv);
    vec2 s2 = 1.0 - smoothstep(hi - feather, hi + feather, uv);
    return s1.x * s1.y * s2.x * s2.y;
}

void fragment() {
    vec2 uv = UV;
    float t = u_time;

    // 1. Dragon upper wing-tip breathing undulation (zero impact on castle below)
    float wing_mask = tka_box(uv, vec2(0.30, 0.00), vec2(0.71, 0.37), 0.06);
    float wing_height = clamp((0.36 - uv.y) / 0.34, 0.0, 1.0);
    float wing_span = clamp(abs(uv.x - 0.52) / 0.22, 0.0, 1.0);
    float wing_wave = sin(t * 1.45 - wing_span * 1.6) * 0.0068 * wing_mask * wing_height;
    uv.y += wing_wave;

    // 2. Dragon fire breath directional turbulent flow (outward from jaws toward bottom-right; guarded to flame box)
    float breath_box = tka_box(uv, vec2(0.56, 0.25), vec2(0.78, 0.62), 0.045);
    vec4 base_peek = texture(TEXTURE, uv);
    float warm_mask = smoothstep(0.52, 0.85, base_peek.r) * smoothstep(0.22, 0.56, base_peek.g) * (1.0 - smoothstep(0.22, 0.68, base_peek.b));
    float fire_mask = breath_box * warm_mask;
    float fire_n = 0.5;
    if (breath_box > 0.001) {
        vec2 flow_dir = normalize(vec2(0.62, 0.78));
        float fn1 = tka_fbm(uv * 11.0 - flow_dir * (t * 2.15));
        float fn2 = tka_fbm(uv * 21.0 - flow_dir * (t * 3.35) + vec2(4.2, -1.7));
        fire_n = fn1 * 0.65 + fn2 * 0.35;
        uv += vec2(fire_n - 0.5, (fn2 - 0.5) * 0.8) * 0.011 * fire_mask;
    }

    // 3. Catapult fireball & rampart fires subtle heat shimmer
    float cat_box = tka_box(uv, vec2(0.47, 0.50), vec2(0.66, 0.67), 0.035);
    float ramp_box = tka_box(uv, vec2(0.28, 0.44), vec2(0.45, 0.70), 0.04);
    float small_fire_mask = (cat_box + ramp_box) * warm_mask;
    uv.y += (tka_noise(vec2(uv.x * 26.0, uv.y * 22.0 - t * 4.5)) - 0.5) * 0.0055 * small_fire_mask;

    // 4. Valley river gentle horizontal shimmer
    float river_box = tka_box(uv, vec2(0.52, 0.64), vec2(0.71, 0.89), 0.03);
    float river_luma = dot(base_peek.rgb, vec3(0.3, 0.59, 0.11));
    float river_mask = river_box * smoothstep(0.35, 0.68, river_luma);
    uv.x += sin(uv.y * 95.0 - t * 3.8 + tka_noise(uv * 16.0) * 3.0) * 0.0022 * river_mask;

    // 5. Fluttering Iron Crown blue banners & cavalry pennants
    float b_castle = tka_box(uv, vec2(0.32, 0.22), vec2(0.50, 0.54), 0.03);
    float b_cav = tka_box(uv, vec2(0.33, 0.60), vec2(0.60, 0.84), 0.03);
    float is_blue = smoothstep(0.06, 0.18, base_peek.b - base_peek.r * 1.15) * smoothstep(0.02, 0.12, base_peek.b - base_peek.g * 1.04);
    float banner_mask = (b_castle + b_cav) * is_blue;
    uv.y += sin(uv.x * 58.0 - t * 5.6 + uv.y * 12.0) * 0.0042 * banner_mask;

    // Sample final pixel
    vec4 col = texture(TEXTURE, clamp(uv, vec2(0.001), vec2(0.999)));

    // --- Localized Dynamic Emissive & Atmospheric Lighting ---

    // Dragon fire roaring brightness pulse
    float fire_pulse = 0.82 + 0.52 * fire_n + 0.14 * sin(t * 7.4);
    col.rgb += vec3(1.0, 0.58, 0.14) * fire_mask * (fire_pulse - 0.82) * 0.85;

    // Catapult bolt & castle rampart fire flicker
    float c_flick = 0.65 + 0.55 * tka_noise(vec2(t * 6.2, uv.x * 14.0));
    col.rgb += vec3(1.0, 0.50, 0.10) * small_fire_mask * (c_flick - 0.58) * 0.72;

    // Xeno Hive pulsing bioluminescent green plasma veins & Leviathan eyes
    float xeno_box = tka_box(uv, vec2(0.72, 0.06), vec2(1.0, 0.96), 0.05);
    float is_xeno_green = smoothstep(0.05, 0.22, col.g - col.r * 1.18) * smoothstep(0.02, 0.18, col.g - col.b * 1.08);
    float bio_wave = 0.5 + 0.5 * sin(uv.y * 18.0 + t * 2.8 + tka_noise(uv * 8.0 + vec2(0.0, t * 0.5)) * 2.6);
    col.rgb += vec3(0.24, 1.0, 0.42) * xeno_box * is_xeno_green * (0.18 + 0.52 * bio_wave);

    // Violet Starfall meteor corona shimmer
    float meteor_box = tka_box(uv, vec2(0.68, 0.00), vec2(0.88, 0.30), 0.04);
    float is_violet = smoothstep(0.08, 0.26, col.b - col.g * 1.15) * smoothstep(0.22, 0.60, col.r);
    float m_pulse = 0.55 + 0.45 * sin(t * 5.2 + (uv.x - uv.y) * 14.0);
    col.rgb += vec3(0.76, 0.34, 1.0) * meteor_box * is_violet * (0.16 + 0.44 * m_pulse);

    // Valley river sunlit glint (NaN-safe polynomial power — avoids pow(0.0, 6.0) artifacts on ANGLE/Adreno)
    float g = max(0.0, sin(uv.y * 120.0 - t * 4.5 + uv.x * 30.0));
    float g2 = g * g;
    float glint = g2 * g2 * g2;
    col.rgb += vec3(1.0, 0.94, 0.72) * river_mask * glint * 0.22;

    // Distant storm cloud lightning illumination
    if (u_lightning > 0.001) {
        float sky_mask = (1.0 - smoothstep(0.08, 0.50, uv.y)) * tka_box(uv, vec2(0.02, 0.0), vec2(0.78, 0.48), 0.08);
        float cloud_luma = smoothstep(0.14, 0.52, dot(col.rgb, vec3(0.3, 0.59, 0.11)));
        col.rgb += vec3(0.78, 0.86, 1.0) * u_lightning * sky_mask * (0.35 + 0.65 * cloud_luma) * 0.42;
    }

    COLOR = col * v_mod;
}
