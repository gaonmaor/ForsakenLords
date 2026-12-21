shader_type canvas_item;

// Forsaken Lords Living Fantasy Sprite 2D Shader (GLES3 / gl_compatibility & Forward+ safe)
// Provides organic wind/cape sway, breathing swell, faction armor tinting, rim-lighting,
// selective emissive magic/fire glow, hit-flash, heal shimmer, and bottom-up construction reveal.

uniform float u_time = 0.0;
uniform float u_sway_amp = 0.010;
uniform float u_sway_speed = 2.6;
uniform float u_breath_amp = 0.016;
uniform vec4 u_team_col : source_color = vec4(0.24, 0.56, 0.96, 1.0);
uniform float u_team_tint = 0.0;
uniform vec4 u_rim_col : source_color = vec4(0.45, 0.78, 1.0, 1.0);
uniform float u_rim_strength = 0.24;
uniform vec4 u_emissive_col : source_color = vec4(0.40, 0.92, 1.0, 1.0);
uniform float u_emissive_boost = 0.0;
uniform float u_hit_flash = 0.0;
uniform float u_heal_flash = 0.0;
uniform float u_build_pct = 1.0;

varying vec4 v_mod;

void vertex() {
    v_mod = COLOR;
}

void fragment() {
    vec2 uv = UV;
    // Sway upper half of sprite more (trees, banners, capes, flames)
    float top_mask = clamp(1.0 - uv.y, 0.0, 1.0);
    top_mask = top_mask * top_mask;

    if (u_sway_amp > 0.0005) {
        uv.x += sin(u_time * u_sway_speed + uv.y * 4.5) * u_sway_amp * top_mask;
    }
    if (u_breath_amp > 0.0005) {
        float br = sin(u_time * 3.1) * u_breath_amp;
        uv.y = (uv.y - 0.85) * (1.0 - br) + 0.85;
        uv.x = (uv.x - 0.50) * (1.0 + br * 0.45) + 0.50;
    }

    vec4 tex = texture(TEXTURE, clamp(uv, vec2(0.002), vec2(0.998)));
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0 || tex.a <= 0.02) {
        COLOR = vec4(0.0);
    } else {
        vec3 rgb = tex.rgb * v_mod.rgb;
        float alpha = tex.a * v_mod.a;
        float lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

        // Faction color shift (enemy crimson / neutral bronze) targeting cool blue/mid-tone cloth & steel
        if (u_team_tint > 0.01) {
            float blue_bias = clamp((tex.b - max(tex.r * 0.85, tex.g * 0.85)) * 2.8, 0.0, 1.0);
            float mask = clamp(max(blue_bias, 0.28) * (1.0 - smoothstep(0.75, 0.98, lum) * 0.55), 0.0, 1.0);
            vec3 tinted = mix(rgb, u_team_col.rgb * (0.42 + lum * 1.15), u_team_tint * mask);
            rgb = tinted;
        }

        // Emissive magic/fire core boost (Sanctum crystal, Watchtower brazier, Acolyte staff)
        if (u_emissive_boost > 0.01 && lum > 0.58) {
            float pulse = 0.78 + 0.22 * sin(u_time * 5.2);
            float em = smoothstep(0.58, 0.96, lum) * u_emissive_boost * pulse;
            rgb += mix(tex.rgb, u_emissive_col.rgb, 0.55) * (em * 0.75);
        }

        // Directional top-rim highlight for crisp silhouette separation over dark terrain
        if (u_rim_strength > 0.01) {
            float below_a = texture(TEXTURE, clamp(uv + vec2(0.0, -0.022), vec2(0.002), vec2(0.998))).a;
            float rim_edge = clamp((tex.a - below_a) * 2.2, 0.0, 1.0);
            rgb += u_rim_col.rgb * (rim_edge * u_rim_strength);
        }

        // Construction bottom-up blueprint reveal
        if (u_build_pct < 0.995) {
            float height_from_bottom = 1.0 - uv.y;
            if (height_from_bottom > u_build_pct) {
                float gray = dot(rgb, vec3(0.299, 0.587, 0.114));
                rgb = mix(vec3(gray * 0.75), vec3(0.52, 0.66, 0.85), 0.28);
                alpha *= 0.42;
            }
        }

        // Heal emerald shimmer
        if (u_heal_flash > 0.01) {
            float hf = clamp(u_heal_flash, 0.0, 1.0);
            rgb = mix(rgb, vec3(0.32, 1.0, 0.68), hf * 0.55);
        }

        // Crisp impact hit flash
        if (u_hit_flash > 0.01) {
            float fk = clamp(u_hit_flash, 0.0, 1.0);
            rgb = mix(rgb, vec3(1.25, 1.16, 0.98), fk * 0.65);
        }

        COLOR = vec4(rgb, alpha);
    }
}
