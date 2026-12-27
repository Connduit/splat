shader_type canvas_item;
render_mode blend_add, unshaded;

void fragment() {
    float t = TIME * 3.4 + UV.y * 1.7;
    COLOR.a *= 0.82 + 0.1 * sin(t) + 0.08 * sin(t * 2.7);
}
