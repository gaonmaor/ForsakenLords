shader_type canvas_item;

// Forsaken Lords v0.7.0 GPU Hand-Painted Terrain Splatmap Shader (GLES3 / gl_compatibility & WebGL2 safe)
// Blends 4 seamless hand-painted Nano Banana tile textures (grass, dirt, animated water, stone)
// driven by a tiny 64x44 RGBA8 splatmap (R=Dirt, G=Water, B=Stone, A=ForestFloor) for razor-sharp
// 2560x1440 detail, flowing river caustics, wet shoreline sand, foam lines, and <0.05 ms tile updates.

uniform sampler2D u_splat_tex : filter_linear, repeat_disable;
uniform sampler2D u_lava_mask : filter_linear, repeat_disable;
uniform sampler2D u_grass_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D u_grass_lush_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D u_dirt_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D u_water_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D u_lava_tex : filter_linear_mipmap, repeat_enable;
uniform sampler2D u_stone_tex : filter_linear_mipmap, repeat_enable;
uniform vec2 u_map_tiles = vec2(64.0, 44.0);
uniform vec3 u_biome_tint = vec3(1.0, 1.0, 1.0);
uniform float u_time = 0.0;
uniform float u_is_lava = 0.0;
uniform float u_night = 0.0;

float fl_hash2(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float fl_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = fl_hash2(i);
    float b = fl_hash2(i + vec2(1.0, 0.0));
    float c = fl_hash2(i + vec2(0.0, 1.0));
    float d = fl_hash2(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
    vec2 wt = UV * u_map_tiles;
    vec4 splat = texture(u_splat_tex, UV);
    float dirt_w = splat.r;
    float water_w = splat.g;
    float stone_w = splat.b;
    float forest_w = splat.a;
    float lava_w = texture(u_lava_mask, UV).r;

    // Dual-scale & rotated sampling eliminates tiling repetition while preserving crisp painted grass blades!
    vec2 uv_a = wt * 0.34;
    vec2 uv_b = wt * 0.14 + vec2(3.7, 1.9);
    // Rotate secondary grass sample by ~37° so blade clusters never lock to a horizontal/vertical grid
    vec2 wt_r = vec2(wt.x * 0.7986 - wt.y * 0.6018, wt.x * 0.6018 + wt.y * 0.7986);
    vec2 uv_gr = wt_r * 0.24 + vec2(5.1, 2.3);
    // Precompute UV derivatives outside non-uniform splat branches for GLSL ES 3.00 mipmap safety
    vec2 dx_a = dFdx(uv_a);
    vec2 dy_a = dFdy(uv_a);
    vec2 dx_b = dFdx(uv_b);
    vec2 dy_b = dFdy(uv_b);
    vec2 dx_gr = dFdx(uv_gr);
    vec2 dy_gr = dFdy(uv_gr);

    // Organic dual-biome meadow grass: lush emerald turf blended across sweeping sunlit wildflower patches
    vec3 g_primary = textureGrad(u_grass_tex, uv_a, dx_a, dy_a).rgb;
    vec3 g_rot = textureGrad(u_grass_tex, uv_gr, dx_gr, dy_gr).rgb;
    vec3 g_lush_a = textureGrad(u_grass_lush_tex, uv_a * 0.92 + vec2(1.4, 2.7), dx_a * 0.92, dy_a * 0.92).rgb;
    vec3 g_lush_b = textureGrad(u_grass_lush_tex, uv_gr * 0.85, dx_gr * 0.85, dy_gr * 0.85).rgb;
    float lush_patch = smoothstep(0.32, 0.70, fl_noise(wt * 0.16 + vec2(4.3, 8.1)) * 0.68 + fl_noise(wt * 0.44 + vec2(11.7, 2.9)) * 0.32);
    vec3 g_base = mix(g_primary, g_rot, 0.28);
    vec3 g_meadow = mix(g_lush_a, g_lush_b, 0.30);
    // Gentle painterly blade-contrast lift so grass reads crisply instead of flat olive-green wash
    vec3 grass = mix(g_base, g_meadow, lush_patch * (1.0 - u_is_lava) * 0.82);
    grass = mix(grass, smoothstep(vec3(0.05), vec3(0.92), grass), 0.24 * (1.0 - u_is_lava));
    vec3 dirt = vec3(0.0);
    if (dirt_w > 0.04) {
        // Rotated dual-scale dirt breaks up repeating pebbles across wide roads & clearings
        vec3 d_a = textureGrad(u_dirt_tex, uv_a * 1.15, dx_a * 1.15, dy_a * 1.15).rgb;
        vec3 d_r = textureGrad(u_dirt_tex, uv_gr * 0.96 + vec2(2.4, 6.1), dx_gr * 0.96, dy_gr * 0.96).rgb;
        float d_var = smoothstep(0.28, 0.72, fl_noise(wt * 0.30 + vec2(7.2, 3.5)));
        dirt = mix(d_a, d_r, 0.42 + d_var * 0.16);
    }
    vec3 stone = vec3(0.0);
    if (stone_w > 0.06) {
        // Rotated dual-scale stone prevents repeating boulder patterns along highland cliff ridges
        stone = mix(textureGrad(u_stone_tex, uv_a * 1.08, dx_a * 1.08, dy_a * 1.08).rgb, textureGrad(u_stone_tex, uv_gr * 0.90 + vec2(1.9, 4.3), dx_gr * 0.90, dy_gr * 0.90).rgb, 0.38);
    }

    // Animated dual-counterflow river water & independent viscous molten magma (can coexist on custom maps!)
    vec3 water = vec3(0.0);
    if (water_w > 0.01) {
        vec2 w_uv1 = wt * 0.26 + vec2(u_time * 0.075, u_time * 0.032);
        vec2 w_uv2 = wt * 0.19 - vec2(u_time * 0.048, -u_time * 0.055);
        water = mix(textureGrad(u_water_tex, w_uv1, dx_a * 0.963, dy_a * 0.963).rgb, textureGrad(u_water_tex, w_uv2, dx_a * 0.704, dy_a * 0.704).rgb, 0.44);
    }
    vec3 lava = vec3(0.0);
    if (lava_w > 0.01) {
        vec2 l_uv1 = wt * 0.26 + vec2(u_time * 0.033, u_time * 0.014);
        vec2 l_uv2 = wt * 0.19 - vec2(u_time * 0.021, -u_time * 0.024);
        lava = mix(textureGrad(u_lava_tex, l_uv1, dx_a * 0.963, dy_a * 0.963).rgb, textureGrad(u_lava_tex, l_uv2, dx_a * 0.704, dy_a * 0.704).rgb, 0.44);
    }

    // Subtle organic noise modulation along biome blend seams (skip solid interior pixels!)
    float seam_n = 0.0;
    bool on_seam = (dirt_w > 0.01 && dirt_w < 0.99) || (stone_w > 0.01 && stone_w < 0.99)
        || (forest_w > 0.01 && forest_w < 0.99) || (water_w > 0.01 && water_w < 0.99)
        || (lava_w > 0.01 && lava_w < 0.99);
    if (on_seam) {
        seam_n = (fl_noise(wt * 1.65) - 0.5) * 0.18 + (fl_noise(wt * 3.8 + vec2(9.2, 4.1)) - 0.5) * 0.08;
    }
    float d_m = smoothstep(0.18, 0.62, dirt_w + seam_n);
    float s_m = smoothstep(0.20, 0.58, stone_w + seam_n * 0.8);
    float f_m = smoothstep(0.14, 0.64, forest_w + seam_n * 0.6);
    float w_m = smoothstep(0.24, 0.56, water_w + seam_n * 0.35);
    float l_m = smoothstep(0.24, 0.56, lava_w + seam_n * 0.35);

    // Rich meadow macro dappling (sunlit emerald glades vs cool mossy hollows + gentle cloud-shadow breeze drift)
    float macro = fl_noise(wt * 0.20) * 0.16 + fl_noise(wt * 0.58 + vec2(12.3, 5.7)) * 0.08 - 0.12;
    float sun_dapple = sin(wt.x * 0.22 + wt.y * 0.15 + u_time * 0.24) * 0.032 + (fl_noise(wt * 0.12 + vec2(u_time * 0.035, u_time * 0.018)) - 0.5) * 0.095;
    vec3 base_grass = grass * (1.02 + macro * 1.35 + sun_dapple * (1.0 - u_is_lava));
    // Warm sunlit golden tint in meadow peaks & subtle mossy coolness in shaded hollows
    base_grass *= mix(vec3(0.90, 0.99, 0.96), vec3(1.09, 1.04, 0.86), clamp(lush_patch * 0.65 + (macro + 0.12) * 2.2, 0.0, 1.0) * (1.0 - u_is_lava));
    // Darkened cool mossy earth beneath forest canopies
    vec3 col = mix(base_grass, base_grass * vec3(0.48, 0.66, 0.50), f_m * 0.90);
    // Subtle dark mossy-root AO seam where worn dirt roads cut through living grass turf
    float dirt_ao = smoothstep(0.06, 0.24, dirt_w) * (1.0 - smoothstep(0.26, 0.54, dirt_w)) * (1.0 - u_is_lava);
    col *= (1.0 - dirt_ao * 0.18);
    // Pulsing living magma fissure seams inside Obsidian Caldera volcanic rock (glows warmly even at Night!)
    float caldera_vein = 0.0;
    if (u_is_lava > 0.5) {
        float warm_seam = clamp((g_base.r - g_base.b - 0.030) * 8.5, 0.0, 1.0);
        float crack_n = abs(fl_noise(wt * 0.72 + vec2(1.3, 2.7)) * 2.0 - 1.0);
        float crack_line = (1.0 - smoothstep(0.02, 0.14, crack_n)) * smoothstep(0.32, 0.72, fl_noise(wt * 0.34 - vec2(4.1, 0.9)));
        float vein_pulse = 0.72 + 0.28 * sin(u_time * 1.9 + wt.x * 0.55 + wt.y * 0.42);
        caldera_vein = clamp(max(warm_seam, crack_line * 0.88), 0.0, 1.0) * (1.0 - d_m) * (1.0 - s_m) * (1.0 - f_m) * vein_pulse;
        col += mix(vec3(1.0, 0.28, 0.03), vec3(1.0, 0.68, 0.18), caldera_vein) * caldera_vein * (0.68 + u_night * 0.95);
    }
    // Worn cobblestone/earth roads & clearings (warm charred basalt-ash tinted on Obsidian Caldera for crisp night contrast)
    vec3 road_dirt = mix(dirt, dirt * vec3(0.56, 0.44, 0.40), u_is_lava);
    col = mix(col, road_dirt * (0.97 + macro * 0.55), d_m);
    // Highland basalt cliffs/ridges
    col = mix(col, stone * (0.96 + macro * 0.48), s_m);

    // Independent wet shoreline sand (Water) & charred basalt crust (Lava)
    float water_shore = smoothstep(0.05, 0.28, water_w) * (1.0 - smoothstep(0.32, 0.62, water_w));
    col = mix(col, col * vec3(0.76, 0.74, 0.64), water_shore * 0.78);
    float lava_shore = smoothstep(0.05, 0.28, lava_w) * (1.0 - smoothstep(0.32, 0.62, lava_w));
    col = mix(col, col * vec3(0.38, 0.30, 0.28), lava_shore * 0.78);

    // Shallow turquoise vs deep cobalt river water + glowing magma core (gate shoreline foam noise to actual shorelines!)
    float foam_wave = 0.0;
    if (water_w > 0.20 || lava_w > 0.20) {
        foam_wave = 0.5 + 0.5 * sin(u_time * 2.8 + wt.x * 2.6 + wt.y * 2.1 + fl_noise(wt * 2.4) * 5.0);
    }
    if (water_w > 0.01) {
        float deep_w = smoothstep(0.58, 0.96, water_w);
        vec3 river_col = mix(water * vec3(0.86, 1.12, 1.10), water * vec3(0.62, 0.76, 0.98), deep_w);
        col = mix(col, river_col, w_m);
        float water_foam = smoothstep(0.24, 0.42, water_w) * (1.0 - smoothstep(0.44, 0.62, water_w)) * smoothstep(0.45, 0.88, foam_wave);
        col = mix(col, vec3(0.78, 0.94, 1.0), water_foam * 0.42);
        // Subtle animated sunlit caustic sparkles shimmering on open river & archipelago water during daytime
        if (water_w > 0.36 && u_night < 0.78) {
            float glint_n = fl_noise(wt * 3.1 + vec2(u_time * 0.62, -u_time * 0.44)) * fl_noise(wt * 2.4 - vec2(u_time * 0.38, u_time * 0.56));
            float glint = smoothstep(0.46, 0.68, glint_n) * (1.0 - u_night * 0.82);
            col += vec3(0.38, 0.52, 0.56) * glint * 0.45;
        }
    }

    float lava_foam = 0.0;
    if (lava_w > 0.01) {
        float deep_l = smoothstep(0.58, 0.96, lava_w);
        float lava_pulse = 0.90 + 0.16 * sin(u_time * 2.2 + wt.x * 1.4 + wt.y * 1.1);
        float night_emissive = 1.0 + u_night * 0.55;
        vec3 lava_col = mix(lava * vec3(1.22, 0.44, 0.08), lava * vec3(1.38, 0.86, 0.28), deep_l) * (lava_pulse * night_emissive);
        col = mix(col, lava_col, l_m);
        lava_foam = smoothstep(0.24, 0.42, lava_w) * (1.0 - smoothstep(0.44, 0.62, lava_w)) * smoothstep(0.45, 0.88, foam_wave);
        col = mix(col, vec3(1.0, 0.62, 0.16) * night_emissive, lava_foam * 0.62);
    }

    // Biome tint for TwinFords / ShatteredHighland / CrownBasin / SunkenCitadel
    col *= u_biome_tint;

    // Balanced ground exposure so lush painted blades & wildflowers read clearly while bright units/rings pop effortlessly
    col *= mix(0.94, 1.06, l_m);

    // Smooth outer 2.6-tile deep-forest vignette edge (never a hard void border)
    float edge_d = min(min(wt.x, u_map_tiles.x - wt.x), min(wt.y, u_map_tiles.y - wt.y));
    if (edge_d < 2.6) {
        float ef = clamp(edge_d / 2.6, 0.0, 1.0);
        float vig = 0.30 + 0.70 * (ef * ef * (3.0 - 2.0 * ef));
        col = mix(vec3(0.028, 0.055, 0.036), col, vig);
    }

    // Preserve emissive headroom for molten lava, glowing shore crusts & caldera rock veins so CanvasModulate never dulls them at Night!
    float em = clamp(l_m + lava_foam + caldera_vein * 0.90, 0.0, 1.0);
    vec3 night_comp = mix(vec3(1.0), vec3(1.0 + u_night * 1.45, 1.0 + u_night * 0.95, 1.0), em);
    COLOR = vec4(clamp(col * night_comp, vec3(0.0), mix(vec3(1.0), vec3(2.6), em)), 1.0);
}
