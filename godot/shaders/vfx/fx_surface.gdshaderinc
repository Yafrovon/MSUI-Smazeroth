// Shared body of fx_surface.gdshader and fx_surface_top.gdshader (see those files).
#include "res://shaders/vfx/fx_common.gdshaderinc"

uniform int mode = 0;          // 0 glow, 1 ring, 2 arc slash, 3 beam, 4 decal, 6 fresnel, 7 pillar, 8 streak
uniform int pattern = 0;       // decal: 0 glyph, 1 frost, 2 cracks, 3 radiance, 4 swirl
uniform vec4 hot : source_color = vec4(1.0, 0.95, 0.8, 1.0);
uniform vec4 mid : source_color = vec4(1.0, 0.5, 0.15, 1.0);
uniform vec4 cool : source_color = vec4(0.5, 0.08, 0.02, 1.0);
uniform float energy = 2.0;    // HDR multiplier
uniform float progress = 0.0;
uniform float fade_in = 0.08;  // fraction of life spent fading in
uniform float fade_out = 0.45; // fraction of life spent fading out
uniform float width = 0.25;    // ring/arc band width (0..1 of radius)
uniform float scroll = 1.0;
uniform float seed = 0.0;
uniform float alpha = 1.0;
uniform float spin = 0.0;
uniform bool billboard = false;
uniform float ember = 1.0;     // light held in fractures and char; near 0 for plain earth
uniform vec2 slide = vec2(0.0); // pattern offset over projected ground (ConformingGround.Glide)
varying vec3 vnormal;
varying vec3 vview;
varying vec3 vaxis;
varying float vfacet;

void vertex() {
    if (billboard) {
        MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
        MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0, 0, 0), vec4(0, length(MODEL_MATRIX[1].xyz), 0, 0), vec4(0, 0, length(MODEL_MATRIX[2].xyz), 0), vec4(0, 0, 0, 1));
        MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
    }
    vnormal = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
    vview = normalize(-(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz);
    vaxis = (MODELVIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz;
    vfacet = COLOR.r;
}

float life_fade(float p) {
    float a = smoothstep(0.0, max(0.001, fade_in), p);
    return a * (1.0 - smoothstep(1.0 - fade_out, 1.0, p));
}

void fragment() {
    float t = TIME * scroll + seed * 13.0;
    vec2 uv = UV + slide;
    float a = 0.0;
    float heat = 0.0; // 1 = hot core colour, 0 = cool edge colour
    float shade = 0.0; // floor darkening, used by fx_surface_ground only
    if (mode == 0) { // soft glow
        float r = length(uv * 2.0 - 1.0);
        a = pow(clamp(1.0 - r, 0.0, 1.0), 2.2);
        heat = a * a; // only the very centre reaches the hot colour; the body keeps the element hue
        a *= life_fade(progress);
    } else if (mode == 1) { // Broken pressure front and trailing dust
        vec2 c=uv*2.-1.;
        float r=length(c);
        vec2 dir=c/max(.04,r);
        float ridge=fbm(dir*4.7+seed*53.+r*.8);
        float grit=fxn(c*34.-dir*t*1.5);
        // The front breaks apart and thins as it spreads; it must never settle into a closed band.
        float gone=smoothstep(.2,.95,progress);
        float gaps=smoothstep(.3,.64,fbm(dir*2.6+seed*17.+3.));
        float front=mix(.06,.98,sqrt(progress))*(.9+.13*ridge);
        float d=(r-front)/max(.018,width*(1.-.52*progress));
        float crest=exp(-d*d*16.)*smoothstep(.38,.86,ridge*.7+grit*.3)*mix(1.,gaps,.2+.7*gone);
        float dust=exp(-(d+.53)*(d+.53)*1.6)*ridge*ridge;
        a=(crest*.92+dust*.22)*(1.-.5*gone)*(1.-smoothstep(.8,1.,r))*life_fade(progress);
        heat=.12+.7*crest+.08*grit;
    } else if (mode == 2) { // crescent slash: uv.x along the arc, uv.y inner(0)->outer(1)
        float head = progress * 1.55;
        float tail = head - 0.75;
        // The blade's edge is brightest just inside the rim and feathers out past it; light that stops at the
        // mesh boundary reads as an opaque white arc. The trail narrows to a point and tears into streaks.
        float trail = clamp((uv.x - tail) / 0.75, 0.0, 1.0);
        float along = smoothstep(0.0, 0.62, trail) * (1.0 - smoothstep(head - 0.12, head, uv.x));
        along *= smoothstep(0.0, 0.1, uv.x) * (1.0 - smoothstep(0.86, 1.0, uv.x));
        float inner = mix(0.62, 0.0, trail);
        float y = clamp((uv.y - inner) / (1.0 - inner), 0.0, 1.0);
        float rim = 1.0 - smoothstep(0.74, 1.0, uv.y);
        float streak = fbm(vec2(uv.x * 5.0 - t * 1.6, uv.y * 17.0 + seed * 9.0));
        float torn = smoothstep(0.26, 0.7, streak);
        a = along * pow(y, 2.0) * rim * mix(0.3, 1.9, torn);
        heat = pow(y, 3.0) * rim * along * (0.35 + 0.9 * torn);
        a *= 1.0 - smoothstep(0.75, 1.0, progress);
    } else if (mode == 3) { // beam: uv.x along, uv.y across
        float across = 1.0 - abs(uv.y * 2.0 - 1.0);
        float core = pow(across, 6.0);
        float flow = fbm(vec2(uv.x * 9.0 - t * 5.0, uv.y * 3.0 + seed * 5.0));
        a = (pow(across, 1.6) * mix(0.35, 1.0, flow) + core) * smoothstep(0.0, 0.04, uv.x) * smoothstep(1.0, 0.95, uv.x);
        heat = core + flow * 0.25;
        if (pattern == 1) {
            // Broad, faint corona keeps a subpixel filament connected at gameplay zoom.
            float surge = 1.0 - smoothstep(0.0, 0.31, abs(uv.x - progress * 2.6));
            float envelope = smoothstep(0.0, 0.04, uv.x) * (1.0 - smoothstep(0.95, 1.0, uv.x));
            a = (0.28 * across + pow(across, 3.5) * (1.1 + surge)) * envelope;
            heat = 0.14 * flow + pow(across, 2.4) + surge * 0.27;
        }
        if(pattern==2){
            float wisp=fbm(vec2(uv.x*23.-t*1.4,uv.y*2.+seed*7.));
            a*=smoothstep(.34,.72,wisp)*.46;
            heat*=.6;
        }
        if(pattern==6){ // Ribbon behind a moving effect: uv.x is age, 0 at the head
            float flow=fbm(vec2(uv.x*4.5-t*2.2,uv.y*2.6+seed*7.));
            float left=1.-uv.x;
            float sway=across+(flow-.47)*uv.x*1.2;
            a=pow(clamp(sway,0.,1.),mix(1.1,2.6,uv.x))*left*left*mix(.45,1.5,smoothstep(.25,.68,flow))*smoothstep(0.,.03,uv.x);
            heat=pow(across,3.)*left*left;
        }
        if(pattern==5){ // Cone front: a feathered leading edge torn into outward rays, with no cut ends
            float ends=smoothstep(0.,.24,uv.x)*(1.-smoothstep(.76,1.,uv.x));
            float torn=smoothstep(.27,.7,fbm(vec2(uv.x*15.+seed*7.,uv.y*1.4-t*1.1)));
            a=ends*pow(uv.y,1.7)*(1.-smoothstep(.7,1.,uv.y))*mix(.22,1.7,torn);
            heat=.18+.62*pow(uv.y,3.)*torn;
        }
        if(pattern==3||pattern==4){
            // Raised circles (halos, seals, wind bands; 4 has open ends): arcs of light drift around the
            // path and dissolve. A solid core here would read as a wire hoop hung in the air.
            float turn=uv.x*6.2831853;
            vec2 around=vec2(cos(turn),sin(turn));
            float drift=fbm(vec2(cos(turn-t*.8),sin(turn-t*.8))*1.5+seed*11.);
            float arcs=smoothstep(.36,.68,drift);
            float grain=fbm(around*8.+vec2(uv.y*1.5,seed*7.-t*.6));
            // Wind bands spin with their node, so they are one long-tailed streak rather than several arcs.
            if(pattern==4)arcs=pow(smoothstep(.15,.88,uv.x),2.6)*(1.-smoothstep(.88,1.,uv.x));
            a=pow(across,2.)*(pattern==4?arcs:.03+.97*arcs)*mix(.6,1.1,grain);
            heat=.2+.6*pow(across,4.)*arcs;
        }
        a *= life_fade(progress);
    } else if(mode==9){ // Danger keeps an unbroken extent until impact.
        vec2 p=uv*2.-1.;
        float r=length(p);
        float edge=1.-smoothstep(.005,.058,abs(r-.96));
        float moving=1.-smoothstep(0.,.14,abs(r-.95*progress));
        float embers=fbm(p*7.+seed*18.-t*.5);
        a=(edge*(.46+.45*embers)+moving*embers*.61+smoothstep(.52,.83,embers)*.27)*(1.-smoothstep(.96,1.,r));
        heat=.34+.49*edge+.21*moving;
    } else if (mode == 4) { // ground decal
        vec2 c = uv * 2.0 - 1.0; float r = length(c); float ang = atan(c.y, c.x) + spin * TIME;
        float haze=fbm(c*5.+seed*27.+t*.19);
        float disc=(1.-smoothstep(.63,1.,r+(haze-.5)*.19))*(pattern==5?1.:smoothstep(.03,.29,r));
        vec2 outward=c/max(.04,r);
        vec2 warp=vec2(fxn(c*21.+seed*31.),fxn(c*21.+seed*47.+9.))-.5; // chips the edges; a slower warp bends splits into worms
        if(pattern==0){ // Revolving fragments with a feathered falloff
            float phase=ang*3.+r*4.7+haze*1.3;
            float stream=pow(max(0.,cos(phase)),11.);
            float echo=pow(max(0.,cos(phase*2.-r*4.)),26.);
            float shards=pow(max(0.,cos(ang*29.+haze*2.)),8.);
            float trail=smoothstep(.31,.72,haze);
            a=(.51*stream+.26*echo+.29*shards*trail+.095*haze)*(.32+trail);
            heat=.22+.48*stream+.33*shards;
        }else if(pattern==1){ // Frost veins
            vec2 k=fissures((c+warp*.03)*5.+seed,outward);
            float veins=(1.-smoothstep(0.,mix(.085,.03,r),k.x))*smoothstep(.12,.66,k.y);
            float rays=pow(abs(sin(ang*11.+haze*4.)),18.)*max(0.,1.-r);
            a=(veins*.5+rays*.5+(1.-r)*.13)*(.16+1.15*haze*haze+.2*haze);
            heat=.23+rays;
        }else if(pattern==2){ // Fractures
            // Splits run outward, taper, cool and draw back from the rim.
            vec2 k=fissures((c+warp*.035)*3.6+seed*3.,outward);
            float spent=r+(haze-.5)*.7+.42*smoothstep(.55,1.,progress);
            float whole=max(smoothstep(.08,.46,k.y)*(1.-smoothstep(.6,1.02,spent)),1.-smoothstep(.12,.34,r));
            float taper=mix(.07,.026,smoothstep(.05,.9,r))*width*4.;
            float seam=(1.-smoothstep(taper*.2,taper,k.x))*whole;
            float bank=(1.-smoothstep(0.,taper*3.6,k.x))*whole;
            float warm=1.-smoothstep(.04,.6,progress);
            a=seam*ember*(.05+.95*warm)*(.3+.9*haze);
            heat=.2+.6*seam*warm;
            shade=seam*.8+bank*.36;
        }else if(pattern==5){ // Char left by a blast, with a few dying embers
            float burnt=1.-smoothstep(.15,.95,r+(haze-.5)*1.1);
            float coal=smoothstep(.66,.93,fxn(c*19.+seed*5.)*.62+haze*.5);
            shade=burnt*.42;
            a=coal*burnt*ember*(1.-smoothstep(.05,.55,progress))*.8;
            heat=.3+.4*coal;
        }else if(pattern==3){ // Radiance
            float rays=pow(abs(sin(ang*8.+t*.4)),10.)*max(0.,1.-r);
            a=(.68*rays+.22*max(0.,1.-r))*(.2+haze);
            heat=.35+.65*rays;
        }else{
            float theta=ang+r*5.-t*.5;
            // Drawn-out strands with the floor visible between them, never a filled spiral.
            vec2 at=vec2(cos(theta),sin(theta))*r;
            float s=fbm(at*4.+seed), fine=smoothstep(.3,.72,fbm(at*13.+seed*5.+t*.15));
            float strand=pow(clamp(1.-abs(s-.52)*6.5,0.,1.),2.)*fine;
            a=strand*.6+smoothstep(.46,.9,s)*fine*.3;
            heat=.16+.62*strand;
        }
        a *= disc * life_fade(progress);
        shade *= disc * life_fade(progress);
    } else if (mode == 6) { // fresnel shell (shields, orbs, ice)
        // A complete rim reads as a drawn ring around the hero. Let light drift over parts of it, ease
        // out at the silhouette and fade toward the floor.
        float facing = abs(dot(normalize(vnormal), normalize(vview)));
        float turn = uv.x * 6.2831853;
        float swirl = fbm(vec2(cos(turn), sin(turn)) * 1.7 + vec2(uv.y * 3.0 - t * 0.35, t * 0.22 + seed * 9.0));
        float sheet = smoothstep(0.34, 0.68, swirl);
        float f = pow(1.0 - facing, 2.0) * smoothstep(0.0, 0.3, facing);
        vec2 skin = vec2(cos(turn), sin(turn)) * 1.9 + vec2(uv.y * 4.2, uv.y * 2.9);
        float inside = smoothstep(0.0, 0.45, facing);
        float mark;
        float low = uv.y;
        if (pattern == 1) { // ice: VfxBuild.IceShell, flat facets that catch the light one at a time. UV is barycentric.
            float corner = min(min(uv.x, uv.y), 1.0 - uv.x - uv.y);
            float glint = pow(0.5 + 0.5 * sin(vfacet * 40.0 + t * 0.9), 12.0);
            float frost = fxn(uv * 7.0 + vfacet * 31.0);
            mark = (1.0 - smoothstep(0.0, 0.045, corner)) * (0.1 + 0.4 * vfacet) + vfacet * vfacet * mix(0.1, 0.26, frost) + glint * 0.3;
            low = 0.5; inside = 1.0; sheet = 0.7;
        } else { // energy: thin veins of light crawling over the surface
            float n = fbm(skin * 1.25 + vec2(seed * 6.0, -t * 0.42));
            float vein = pow(clamp(1.0 - abs(n - 0.47) * 7.0, 0.0, 1.0), 2.0);
            mark = vein * (0.2 + 0.8 * sheet) * 0.42;
        }
        a = (f * (0.06 + 0.62 * sheet) + mark * inside) * mix(1.15, 0.22, smoothstep(0.35, 0.92, low));
        heat = 0.26 + 0.6 * mark + 0.3 * f * sheet;
        a *= life_fade(progress);
    } else if (mode == 7) { // pillar of light (uv.y 0 top)
        // Fade at the silhouette from every side. The mesh UV would leave a hard slab edge.
        vec3 axis = normalize(vaxis); vec3 side = vview - axis * dot(vview, axis);
        float across = abs(dot(normalize(vnormal), side / max(0.001, length(side))));
        float up = 1.0 - uv.y;
        // Separate shafts slide past each other inside the column.
        float round_it = uv.x * 6.2831853;
        vec2 rim_at = vec2(cos(round_it + t * 0.25), sin(round_it + t * 0.25));
        float shafts = smoothstep(0.3, 0.72, fbm(rim_at * 3.4 + vec2(0.0, uv.y * 1.3 + t * 0.5) + seed * 4.0));
        float flow = fbm(vec2(uv.x * 9.0, uv.y * 7.0 + t * 3.0));
        a = 0.5 * pow(across, 2.0) * mix(0.16, 1.2, shafts) * mix(0.65, 1.15, flow) * pow(1.0 - up, 0.6) * smoothstep(0.0, 0.3, up);
        heat = pow(across, 6.0) * (1.0 - up * 0.5);
        a *= life_fade(progress);
    } else { // streak (speed lines / thrusts): uv.x along
        float across = 1.0 - abs(uv.y * 2.0 - 1.0);
        float head = progress * 1.4;
        float along = smoothstep(head - 0.8, head, uv.x);
        float point = 1.0 - smoothstep(head - 0.22, head + 0.05, uv.x);
        float torn = fbm(vec2(uv.x * 5.0 - t * 3.0, uv.y * 7.0 + seed * 9.0));
        a = pow(across, mix(5.0, 2.4, point)) * along * smoothstep(0.0, 0.6, point) * mix(smoothstep(0.32, 0.62, torn), 1.0, along * along);
        heat = pow(across, 8.0);
        a *= 1.0 - smoothstep(0.7, 1.0, progress);
    }
    vec3 col = ramp3(hot.rgb, mid.rgb, cool.rgb, clamp(heat, 0.0, 1.0));
    a = clamp(a * alpha, 0.0, 4.0);
    ALBEDO = col * a * energy;
#ifdef FX_GROUND
    // The phone renderer blends display values, where the same alpha looks far blacker.
    float dark = clamp(shade, 0.0, 0.8);
    ALPHA = OUTPUT_IS_SRGB ? 1.0 - pow(1.0 - dark, 1.0 / 2.2) : dark;
#endif
}
