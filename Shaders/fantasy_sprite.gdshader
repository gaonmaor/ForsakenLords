shader_type canvas_item;

// Forsaken Lords Living Fantasy Sprite 2D Shader v0.7.0 (GLES3 / gl_compatibility & WebGL2 safe)
// Provides archetype-aware kinematics (u_anim_mode: 0=humanoid, 1=dragon, 2=ballista, 3=cavalry),
// 8-direction 3D yaw banking, articulated walk/gallop/wing/wheel cycles, upper-body attack/chop/cast
// swings, organic cape/banner sway coupled with dynamic wind gusts, breathing swell, faction armor tinting,
// rim-lighting, selective emissive magic/fire/magma glow, hit-flash, heal shimmer, glowing bottom-up
// construction reveal, and procedural ember/ash dissolve for deaths & building destruction.

uniform float u_time = 0.0;
uniform float u_sway_amp = 0.010;
uniform float u_sway_speed = 2.6;
uniform float u_wind_gust = 0.0;
uniform float u_breath_amp = 0.016;
uniform float u_bank = 0.0;
uniform int u_anim_mode = 0;
uniform float u_wing_phase = 0.0;
uniform float u_walk_phase = 0.0;
uniform float u_walk_amp = 0.0;
uniform float u_action_swing = 0.0;
uniform vec4 u_uv_rect = vec4(0.0, 0.0, 1.0, 1.0);
uniform vec4 u_team_col : source_color = vec4(0.24, 0.56, 0.96, 1.0);
uniform float u_team_tint = 0.0;
uniform vec4 u_rim_col : source_color = vec4(0.45, 0.78, 1.0, 1.0);
uniform float u_rim_strength = 0.24;
uniform vec4 u_emissive_col : source_color = vec4(0.40, 0.92, 1.0, 1.0);
uniform float u_emissive_boost = 0.0;
uniform float u_hit_flash = 0.0;
uniform float u_heal_flash = 0.0;
uniform float u_build_pct = 1.0;
uniform vec4 u_build_col : source_color = vec4(1.0, 0.84, 0.34, 1.0);
uniform vec4 u_unbuilt_col : source_color = vec4(0.52, 0.66, 0.85, 1.0);
uniform float u_damage = 0.0;
uniform vec4 u_damage_col : source_color = vec4(1.0, 0.36, 0.08, 1.0);
uniform float u_dissolve = 0.0;
uniform vec4 u_dissolve_col : source_color = vec4(0.95, 0.42, 0.14, 1.0);

varying vec4 v_mod;

void vertex() {
    v_mod = COLOR;
}

float fl_hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float fl_vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = fl_hash21(i);
    float b = fl_hash21(i + vec2(1.0, 0.0));
    float c = fl_hash21(i + vec2(0.0, 1.0));
    float d = fl_hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
    vec2 uv = (UV - u_uv_rect.xy) / max(u_uv_rect.zw, vec2(0.0001));
    float bank_inner = 0.0;

    // 1. 8-direction 3D perspective yaw banking (smoothly blended across center — zero vertical seam!)
    if (abs(u_bank) > 0.005) {
        float dx = uv.x - 0.5;
        float side_blend = smoothstep(-0.14, 0.14, dx) * 2.0 - 1.0;
        bank_inner = clamp(side_blend * u_bank, -1.0, 1.0);
        float scale_x = 1.0 + mix(-0.06, 0.16, smoothstep(-1.0, 1.0, bank_inner)) * abs(u_bank);
        uv.x = 0.5 + dx * scale_x;
        uv.y += max(0.0, bank_inner) * abs(dx) * 0.06;
    }

    // 2. Archetype-aware motion cycles (continuous smoothstep blending — zero center-seam tearing!)
    if (u_anim_mode == 1) {
        // Flying Dragon/Griffin/Mutalisk: sweeping wing-membrane arc + subtle wing-tip flutter + serpentine tail whip
        float wing_mask = (1.0 - smoothstep(0.14, 0.62, uv.y)) * smoothstep(0.10, 0.44, abs(uv.x - 0.5));
        float side_s = smoothstep(-0.14, 0.14, uv.x - 0.5) * 2.0 - 1.0;
        float tip_mask = smoothstep(0.28, 0.48, abs(uv.x - 0.5)) * (1.0 - smoothstep(0.12, 0.55, uv.y));
        float tip_flutter = sin(u_wing_phase * 2.0 - 0.9) * 0.018 * tip_mask;
        uv.y += sin(u_wing_phase) * 0.056 * wing_mask + tip_flutter;
        uv.x += cos(u_wing_phase) * 0.022 * wing_mask * side_s;
        float tail_mask = smoothstep(0.58, 0.92, uv.y) * (1.0 - smoothstep(0.25, 0.68, uv.x));
        uv.x += sin(u_time * 4.2 + uv.y * 8.0) * 0.020 * tail_mask;
    } else if (u_anim_mode == 2) {
        // Wheeled Siege Ballista/Trebuchet: cobblestone axle rolling rumble + subtle wheel shimmer
        if (u_walk_amp > 0.001) {
            float rumble = sin(u_walk_phase * 2.5) * 0.005 * (u_walk_amp * 20.0);
            uv.y += rumble;
            float wheel_band = smoothstep(0.55, 0.88, uv.y);
            uv.x += sin(u_walk_phase * 3.0 + uv.y * 12.0) * 0.004 * wheel_band;
        }
    } else if (u_anim_mode == 3) {
        // Mounted Cavalry: smoothly blended foreleg/hindleg gallop scissor + rider plume ripple
        if (u_walk_amp > 0.001) {
            float leg_mask = smoothstep(0.58, 0.94, uv.y);
            float front_blend = smoothstep(-0.18, 0.18, uv.x - 0.5);
            float gp = u_walk_phase + (1.0 - front_blend) * 2.2;
            float gs = sin(gp);
            uv.x += gs * u_walk_amp * 0.90 * leg_mask;
            uv.y += max(0.0, gs) * u_walk_amp * 0.42 * leg_mask;
            float plume_mask = 1.0 - smoothstep(0.08, 0.36, uv.y);
            uv.x += sin(u_time * 8.5 + uv.y * 10.0) * u_walk_amp * 0.42 * plume_mask;
        }
    } else {
        // Fallback humanoid biped (when unit has no bespoke walk sprite sheet yet):
        // true counter-scissoring left/right leg stride + alternating foot lift + subtle hip sway
        if (u_walk_amp > 0.001) {
            float leg_mask = smoothstep(0.58, 0.86, uv.y);
            float foot_mask = smoothstep(0.74, 0.94, uv.y);
            float torso_mask = smoothstep(0.24, 0.50, uv.y) * (1.0 - smoothstep(0.52, 0.72, uv.y));
            float side = smoothstep(-0.08, 0.08, uv.x - 0.5) * 2.0 - 1.0; // -1 left leg, +1 right leg
            float stride = sin(u_walk_phase);
            float lift = cos(u_walk_phase);
            // Opposite-direction leg scissor (left forward while right pushes back)
            uv.x += stride * side * u_walk_amp * 1.15 * leg_mask;
            // Alternate foot lift on the forward-swinging leg only
            float swing_lift = max(0.0, lift * side);
            uv.y += swing_lift * u_walk_amp * 0.85 * foot_mask;
            // Subtle natural hip/torso counter-twist
            uv.x -= stride * u_walk_amp * 0.14 * torso_mask;
        }
    }

    // 3. Upper-body torso twist / bow-arm torsion flex / weapon-arm lunge
    if (abs(u_action_swing) > 0.002) {
        if (u_anim_mode == 2) {
            // Ballista torsion bow-arm flex (back during cocking, snaps forward on release)
            float arm_mask = 1.0 - smoothstep(0.18, 0.65, uv.y);
            float arm_side = mix(-0.6, 1.0, smoothstep(-0.14, 0.14, uv.x - 0.5));
            uv.x += u_action_swing * 0.036 * arm_mask * arm_side;
            uv.y += u_action_swing * 0.015 * arm_mask;
        } else {
            float upper = 1.0 - smoothstep(0.14, 0.72, uv.y);
            uv.x -= u_action_swing * 0.052 * upper;
            uv.y += abs(u_action_swing) * 0.020 * upper * (uv.x - 0.5);
        }
    }

    // 4. Organic upper sway coupled with live weather wind gusts (trees, grass, banners, capes, flames)
    float top_mask = clamp(1.0 - uv.y, 0.0, 1.0);
    top_mask = top_mask * top_mask;
    if (u_sway_amp > 0.0005 || u_wind_gust > 0.005) {
        float wind_wave = sin(u_time * (u_sway_speed + u_wind_gust * 2.2) + uv.y * 4.5);
        uv.x += (wind_wave * (u_sway_amp + u_wind_gust * 0.012) + u_wind_gust * 0.010) * top_mask;
    }

    // 5. Breathing swell
    if (u_breath_amp > 0.0005) {
        float br = sin(u_time * 3.1) * u_breath_amp;
        uv.y = (uv.y - 0.85) * (1.0 - br) + 0.85;
        uv.x = (uv.x - 0.50) * (1.0 + br * 0.45) + 0.50;
    }

    vec2 sample_uv = u_uv_rect.xy + clamp(uv, vec2(0.004), vec2(0.996)) * u_uv_rect.zw;
    vec4 tex = texture(TEXTURE, sample_uv);
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0 || tex.a <= 0.02) {
        COLOR = vec4(0.0);
    } else {
        vec3 rgb = tex.rgb * v_mod.rgb;
        float alpha = tex.a * v_mod.a;
        float lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));

        // Subtle directional shading when banked for strong 3D volume
        if (abs(bank_inner) > 0.01) {
            rgb *= (1.0 - max(0.0, bank_inner) * 0.10 + max(0.0, -bank_inner) * 0.06);
        }

        // Faction color shift focused tightly on saturated Iron Crown blue & Xeno bio-lime trim (keeps skin/wood/steel crisp!)
        if (u_team_tint > 0.01) {
            float blue_bias = clamp((tex.b - max(tex.r * 0.85, tex.g * 0.85)) * 3.0, 0.0, 1.0);
            float xeno_bias = clamp((tex.g - max(tex.r * 0.90, tex.b * 0.90)) * 2.8, 0.0, 1.0);
            float accent_bias = max(blue_bias, xeno_bias);
            float mask = clamp(max(accent_bias, 0.12) * (1.0 - smoothstep(0.75, 0.98, lum) * 0.60), 0.0, 1.0);
            vec3 tinted = mix(rgb, u_team_col.rgb * (0.42 + lum * 1.15), u_team_tint * mask);
            rgb = tinted;
        }

        // Emissive magic/fire core boost (Sanctum crystal, Watchtower brazier, Acolyte staff, Altar, Dragon magma)
        if (u_emissive_boost > 0.01) {
            if (u_anim_mode == 1 && u_emissive_col.r > 0.9 && u_emissive_col.b < 0.25 && tex.r > tex.g * 1.25 && tex.r > 0.35) {
                float breath_hot = smoothstep(1.1, 1.8, u_emissive_boost);
                float magma_pulse = 0.72 + 0.28 * sin(u_time * (7.5 + breath_hot * 5.0) + uv.y * 6.0);
                rgb += mix(vec3(1.0, 0.48, 0.10), vec3(1.0, 0.82, 0.28), breath_hot * 0.55) * (u_emissive_boost * magma_pulse * 0.72);
            } else if (lum > 0.58) {
                float pulse = 0.78 + 0.22 * sin(u_time * 5.2);
                float em = smoothstep(0.58, 0.96, lum) * u_emissive_boost * pulse;
                rgb += mix(tex.rgb, u_emissive_col.rgb, 0.55) * (em * 0.75);
            }
        }

        // Directional top-rim highlight for crisp silhouette separation over dark terrain
        if (u_rim_strength > 0.01) {
            vec2 rim_uv = u_uv_rect.xy + clamp(uv + vec2(0.0, -0.022), vec2(0.004), vec2(0.996)) * u_uv_rect.zw;
            float below_a = textureLod(TEXTURE, rim_uv, 0.0).a;
            float rim_edge = clamp((tex.a - below_a) * 2.2, 0.0, 1.0);
            rgb += u_rim_col.rgb * (rim_edge * u_rim_strength);
        }

        // Construction / Organic Bio-Morph bottom-up reveal with faction-accurate seam
        if (u_build_pct < 0.995) {
            float height_from_bottom = 1.0 - uv.y;
            float seam = 1.0 - smoothstep(0.0, 0.055, abs(height_from_bottom - u_build_pct));
            if (height_from_bottom > u_build_pct) {
                float gray = dot(rgb, vec3(0.299, 0.587, 0.114));
                rgb = mix(vec3(gray * 0.72), u_unbuilt_col.rgb, 0.34);
                alpha *= 0.40;
            }
            rgb += u_build_col.rgb * (seam * 0.95);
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

        // Progressive building battle-damage soot/scorch darkening & glowing ember cracks
        if (u_damage > 0.20) {
            float dmg_t = smoothstep(0.20, 0.90, u_damage);
            float soot = fl_vnoise(uv * 11.0 + vec2(3.1, 7.4));
            rgb *= mix(1.0, 0.62 + 0.16 * soot, dmg_t * 0.85);
            if (u_damage > 0.58) {
                float crack_n = abs(fl_vnoise(uv * 15.0) - 0.5);
                float crack = (1.0 - smoothstep(0.0, 0.065, crack_n)) * smoothstep(0.58, 0.95, u_damage);
                float ep = 0.72 + 0.28 * sin(u_time * 6.4 + uv.x * 12.0);
                rgb += u_damage_col.rgb * (crack * ep * 0.95);
            }
        }

        // Ember/ash dissolve for death & building destruction animations
        if (u_dissolve > 0.005) {
            float dn = fl_vnoise(uv * 9.0) * 0.65 + fl_vnoise(uv * 21.0) * 0.35;
            if (dn < u_dissolve) {
                alpha = 0.0;
            } else {
                float edge = 1.0 - smoothstep(u_dissolve, u_dissolve + 0.12, dn);
                rgb += mix(u_dissolve_col.rgb, vec3(1.0, 0.94, 0.62), edge) * (edge * 2.0);
            }
        }

        COLOR = vec4(rgb, alpha);
    }
}
