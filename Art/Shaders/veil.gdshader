shader_type canvas_item;
render_mode unshaded;
uniform vec4 hue : source_color;
uniform float strength = 0.5;
uniform float drift = 1.0;
uniform int zone = 0;
uniform float heat = 0.0;

void fragment() {
    vec2 p = SCREEN_UV * 2.0 - 1.0;
    float t = TIME * drift * 0.17;
    float mist = sin(p.x*4.0 + t + sin(5.0*p.y-t)) * sin(8.0*p.y + p.x*1.5 + t);
    float edge = smoothstep(0.28, 1.8, dot(p,p));
    float haze = (0.045 + 0.029*mist) * strength;
    float shade = edge * 0.36 * strength;
    // One sparse screen grid. No emitters or world-space particle updates.
    float fall = zone == 3 ? -1.5 : zone == 1 || zone == 4 ? -0.55 : 0.72;
    vec2 q = SCREEN_UV * vec2(12.,7.) + vec2(sin(t)*.4+t*.42, t*fall);
    float seed = fract(sin(dot(floor(q),vec2(71.7,39.3)))*913.7);
    vec2 v = fract(q)-vec2(.22+.55*seed,.5+.25*sin(seed*44.+t));
    float fleck = step(length(v*vec2(1.,zone==2 ? .46 : 1.)),zone==1 ? .034 : .018)
        * step(seed,.75*strength) * (1.-smoothstep(.2,.46,abs(v.y)));
    COLOR = vec4(mix(hue.rgb,mix(vec3(0.016,0.018,0.04),vec3(0.49,0.09,0.055),heat),shade/(haze+shade+0.001)),haze+shade);
    COLOR = mix(COLOR,vec4(hue.rgb,.48),fleck);
}
