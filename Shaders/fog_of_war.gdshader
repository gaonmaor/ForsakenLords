shader_type canvas_item;

uniform sampler2D fog_tex : filter_linear, repeat_disable;
uniform vec4 unexplored_color : source_color = vec4(0.035, 0.038, 0.058, 0.94);
uniform vec4 explored_color : source_color = vec4(0.06, 0.065, 0.095, 0.50);

void fragment() {
    float v = texture(fog_tex, UV).r;
    if (v < 0.25) {
        COLOR = unexplored_color;
    } else if (v < 0.75) {
        float t = smoothstep(0.25, 0.5, v);
        COLOR = mix(unexplored_color, explored_color, t);
    } else {
        float t = smoothstep(0.75, 1.0, v);
        COLOR = mix(explored_color, vec4(0.0, 0.0, 0.0, 0.0), t);
    }
}
