shader_type canvas_item;
render_mode unshaded;
uniform vec4 hue : source_color;
uniform float strength = 0.5;
uniform float drift = 1.0;

void fragment() {
    vec2 p = SCREEN_UV * 2.0 - 1.0;
    float t = TIME * drift * 0.17;
    float mist = sin(p.x*4.0 + t + sin(5.0*p.y-t)) * sin(8.0*p.y + p.x*1.5 + t);
    float edge = smoothstep(0.28, 1.8, dot(p,p));
    float haze = (0.045 + 0.029*mist) * strength;
    float shade = edge * 0.36 * strength;
    COLOR = vec4(mix(hue.rgb,vec3(0.016,0.018,0.04),shade/(haze+shade+0.001)),haze+shade);
}
