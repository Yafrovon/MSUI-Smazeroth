shader_type spatial;
uniform vec4 tint : source_color;
varying vec3 plank;
void vertex() { plank=VERTEX; }
void fragment() {
    vec2 p=vec2(plank.x,plank.y+plank.z);
    float knots=length((p-vec2(.23,.013))*vec2(3.,24.));
    float v=p.y*440.+1.6*sin(p.x*4.+p.y*12.)+sin(knots*7.)*exp(-knots);
    float grain=.76+.115*sin(v)+.12*sin(v*.36)+.08*cos(v*3.1);
    ALBEDO=tint.rgb*grain*(1.-.62*exp(-knots*2.));
    ROUGHNESS=.86;
}
