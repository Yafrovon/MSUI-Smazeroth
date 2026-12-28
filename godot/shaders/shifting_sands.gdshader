shader_type canvas_item;
render_mode unshaded;

uniform float elapsed;
uniform float aspect;
uniform float seconds;
uniform bool steady;

float hash(vec2 p) {
    vec3 a=fract(vec3(p.xyx)*vec3(.1031,.11369,.13787));
    a+=dot(a,a.yzx+19.19);
    return fract((a.x+a.y)*a.z);
}
float grain(vec2 p) {
    vec2 i=floor(p), f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
               mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);
}
float stone(vec2 p) {
    return .56*grain(p)+.28*grain(p*2.19)+.16*grain(p*5.27);
}
float band(float d,float r) {
    return 1.-smoothstep(r,r+.0015,abs(d));
}

// Weathered, stepped towers. Light falls from the breach onto their inner faces.
vec3 pylon(vec3 sky, vec2 p, float light, float patina) {
    float x=abs(p.x), y=p.y;
    float roof=.09+.33*x;
    float width=.061+.086*y+.026*band(y-.173,.022)+.015*band(y-.218,.008);
    if (y>roof && x<width) {
        float face=step(0.,p.x);
        float bevel=band(x-width,.006)+.4*band(x-width+.014,.002);
        float joint=step(.965,fract(y*11.+.4));
        float gold=band(y-.174,.004)+band(y-.214,.002)+band(y-.56,.006);
        float cut=abs(p.x)+.44*abs(y-.35);
        gold+=band(cut-.046,.002)+.6*band(cut-.033,.001);
        gold+=band(p.x,.002)*step(.24,y)*step(y,.53);
        float l=(.24+.19*patina+.35*bevel-.09*joint-.18*face)*(.48+light*.52);
        return vec3(.29,.155,.115)*l+vec3(.98,.55,.18)*(.26*gold+.12*bevel)*(.4+patina);
    }
    return sky;
}
vec3 siege(vec2 uv, float t) {
    float shut=smoothstep(7.,13.5,t);
    vec2 p=(uv-vec2(0,.51))/(.86+(steady?4.:t)*.025)+vec2(0,.51);
    float x=abs(p.x),y=p.y;
    float dust=stone(p*vec2(3.,11.)-vec2(t*.076,0.));
    float patina=stone(p*62.);
    vec3 sky=mix(vec3(.26,.063,.063),vec3(1.28,.65,.22),smoothstep(-.06,.61,y));
    float sun=length(p-vec2(0.,.376));
    sky+=vec3(1.,.71,.36)*(.022/(sun+.018)+.93*(1.-smoothstep(.132,.134,sun)));
    sky*=.74+.52*dust;
    for(int i=0;i<3;i++) {
        float n=float(i);
        float ridge=.46+n*.067+.175*(grain(vec2(p.x*(4.+n),n*22.))-.5)+.046*patina;
        if (y>ridge) sky=mix(sky,vec3(.41,.12,.075)*(.92-.22*n),.42+.19*n);
    }
    // The two halves of the seal approach each other across the sun.
    float gap=.187*(1.-shut);
    float edge=x-gap;
    if (edge>0. && y>.243+.16*edge && x<.74) {
        float trim=band(edge-.009,.003)+band(edge-.017,.0015);
        float seal=length(vec2(edge,y-.421));
        trim+=band(seal-.099,.003)+band(seal-.089,.0015);
        trim+=band(edge+abs(y-.421)-.073,.002);
        float bars=step(.97,fract(edge*37.))*.3+step(.99,fract(y*19.))*.4;
        sky=vec3(.124,.051,.047)*(.68+patina-bars)+vec3(.94,.44,.095)*trim*(.38+.45*patina);
        sky+=vec3(1.,.48,.13)*exp(-edge*91.)*(.86-.81*shut);
    }
    sky=pylon(sky,vec2(x-.55,y-.125)*1.14,.35,patina);
    sky=pylon(sky,vec2(x-.287,y),1.,patina);
    sky=mix(sky,vec3(.95,.365,.103),smoothstep(.43,.75,y)*dust);
    for(int i=0;i<3;i++) {
        float n=float(i);
        float bank=.614+n*.09+.054*sin(p.x*7.+4.*n)+.027*grain(vec2(p.x*11.,n));
        float d=y-bank;
        if(d>0.) sky=vec3(.46,.153,.069)*(.41+.74*exp(-d*25.)-.135*n)*(.78+.35*patina);
    }
    // Columns on the ridge, lances breaking the skyline.
    for(int i=0;i<2;i++) {
        float n=float(i);
        float rank=.614+.09*n+.054*sin(p.x*7.+4.*n);
        float size=.012+.013*n;
        float march=(p.x+.026*n)/size;
        float h=hash(vec2(floor(march),17.));
        float q=fract(march)-.5+.17*(h-.5);
        float height=(rank+.019-y)/size+.14*sin(h*40.+t*2.);
        if (h>.13 && height>0. && height<3.3 && x>.045) {
            float spear=abs(q+.30+(h-.5)*height*.13);
            bool pike=spear<.035 && height<2.4+.82*h;
            bool head=length(vec2(q,height-1.52))<.173;
            bool cloak=abs(q)<.28-.075*height && height<1.4;
            bool shield=length(vec2(q-.12,height-.99)*vec2(1.28,1.))<.38;
            if (pike||head||cloak||shield)sky=mix(sky,vec3(.065,.024,.026),.7+.27*n);
        }
    }
    // Foreground pennants, torn at the fly and lifted by the wind.
    float mast=x-.533+.065*(y-.45);
    float rise=.295+.054*mast+.019*sin(mast*21.-t*3.6)*smoothstep(0.,.14,mast);
    if(y>.223 && band(mast,.006)>.5) sky=vec3(.038,.015,.023);
    if(abs(y-.226)*.41+abs(mast)<.017)sky=vec3(.054,.019,.019);
    if(mast>0. && mast<.229-.68*abs(y-rise-.071)+.021*patina && y>rise && y<rise+.145) {
        sky=vec3(.40,.033,.026)*(.33+.36*patina+.21*sin(mast*45.-t*2.));
        sky+=vec3(.50,.25,.063)*band(abs(mast-.054)+abs(y-rise-.073)-.032,.0025);
    }
    sky+=vec3(.86,.32,.10)*smoothstep(.36,.79,y)*smoothstep(.38,.79,dust)*.57;
    return sky;
}

vec3 below(vec2 p,float t) {
    p.y-=.46;
    if(!steady) p/=1.+.046*(t-17.);
    float r=length(p);
    float a=atan(p.y,p.x+.00001);
    float iris=stone(vec2(a*32.,r*14.-t*.32));
    float openness=smoothstep(16.,20.7,t);
    float lid=.167*openness*(1.-pow(min(1.,abs(p.x)*2.48),1.6))-abs(p.y);
    float edge=lid+.005*iris;
    float veins=stone(vec2(a*8.,r*28.+iris));
    vec3 col=vec3(.13,.045,.033)*veins*(.54+.76*iris);
    col+=vec3(.72,.19,.043)*exp(-abs(edge)*55.)*(.15+.85*openness);
    if(edge>0. && abs(p.x)<.405) {
        float slit=length(vec2(p.x*4.1,p.y));
        float ring=exp(-abs(r-.147)*50.);
        col=vec3(1.,.28,.04)*(.28+iris*iris*1.65+ring*.46)*exp(-max(r-.16,0.)*14.);
        col+=vec3(1.,.72,.22)*exp(-abs(slit-.142)*17.)*.95;
        col*=smoothstep(.132,.14,slit)*smoothstep(0.,.054,edge);
        col+=vec3(1.,.82,.55)*exp(-length((p-vec2(-.061,-.062))*vec2(1.,2.))*68.);
    }
    return col;
}

// A second, lower route. The ledge gives way from the front of the file back.
vec3 crossing(vec3 sky,vec2 p,float t){
    if(p.y<.24) return sky;
    float x=p.x;
    float grit=stone(p*vec2(21.,46.));
    float slope=.56-.09*x+.05*sin(4.*x);
    float lip=slope+.038*(grit-.5);
    float failure=smoothstep(3.45,4.8,t+.95*x);
    float depth=(1.-smoothstep(.21,.34,abs(x-.025)))*failure;
    float ground=lip+.49*depth;
    vec3 umber=vec3(.115,.037,.029);
    if(p.y>slope-.039) sky=mix(sky,umber*.45,smoothstep(slope-.039,slope,p.y));
    if(p.y>ground){
        float d=p.y-ground;
        float seams=grain(vec2(26.*x+d*8.,3.*p.y));
        sky=umber*(.35+grit*seams*3.)+vec3(.83,.36,.125)*exp(-d*28.)*(.28+grit);
    }
    // Nine moving silhouettes with pikes, shields and moving feet.
    float walk=min(t,3.65)*.068;
    float cell=(p.x+.56-walk)/.079;
    float id=floor(cell);
    if(id>=0.&&id<9.){
        float h=hash(vec2(id,9.));
        float q=fract(cell)-.5;
        float drop=smoothstep(3.58,4.73,t+.121*(id-4.));
        float y=(slope-p.y+drop*drop*.53)/.079;
        q-=drop*.6*(y-.25);
        float stride=sin(10.*t+h*7.);
        float k=y+.047*abs(stride);
        bool head=length(vec2(q-.03,k-1.29))<.155;
        bool helmet=length(vec2(q+.03,k-1.39)*vec2(.8,1.7))<.153;
        bool leg=abs(abs(q)-(.07+.42*abs(stride)*(.48-k)))<.057&&k<.59&&k>0.;
        bool cape=abs(q+.092)<.33-.16*k&&k>.36&&k<1.15;
        bool shield=length(vec2(q-.12,(k-.82)*.74))<.227;
        bool spear=abs(q-.32+.064*k)<.023&&k>0.&&k<2.21+.4*h;
        if(head||helmet||leg||cape||shield||spear){
            sky=vec3(.066,.024,.028);
            if(shield) sky+=vec3(.39,.18,.07)*band(length(vec2(q-.12,(k-.82)*.74))-.186,.014);
            if(helmet||head) sky+=vec3(.65,.28,.085)*smoothstep(.06,.19,q);
        }
    }
    float plume=smoothstep(3.48,5.85,t);
    float smoke=stone(vec2(x*5.-t*.52,p.y*6.+t*1.45));
    float billow=length(vec2(x-.036,(p.y-.6)*1.48))+.23*(smoke-.5);
    float haze=plume*(1.-.83*smoothstep(6.,15.,t));
    sky=mix(sky,vec3(.92,.39,.115)*(.48+smoke),haze*(1.-smoothstep(.37*plume,.54*plume+.001,billow)));
    return sky;
}
float knock(float t,float hit){
    float age=t-hit;
    return step(0.,age)*exp(-max(0.,age)*9.);
}
float stroke(float t,float hit){
    return smoothstep(hit-.34,hit-.115,t)*(1.-smoothstep(hit-.115,hit,t));
}
float segment(vec2 p,vec2 a,vec2 b){
    vec2 v=b-a;
    return length(p-a-v*clamp(dot(p-a,v)/dot(v,v),0.,1.));
}
// A close section through the fallen shelf. A gauntlet and the hammer sit
// above the seam. The echo disturbs grains on the lower edge independently.
vec3 sounding(vec2 p,float t){
    if(!steady)p=vec2(0,.42)+(p-vec2(0,.42))/(1.+.017*(t-8.));
    float strike=knock(t,10.86)+knock(t,11.24);
    float reply=knock(t,13.55)+knock(t,13.98)+knock(t,14.41);
    float grit=stone(p*vec2(15.,36.));
    float grainy=stone(p*96.);
    float x=p.x;
    vec3 ember=vec3(.99,.415,.127);
    vec3 ink=vec3(.055,.017,.022);
    float top=.39+.12*x+.057*sin(6.*x)+.04*(grit-.5);
    float seam=.565+.055*sin(x*8.)+.058*(grit-.5);
    float split=abs(x-.042-(p.y-.38)*.65+.059*(grit-.5));
    vec3 c=ember*(.43+grit*.36)+vec3(1.,.69,.2)*exp(-length(p-vec2(.26,.34))*5.);
    c=mix(c,ink,smoothstep(.22,.28,p.y-.095*grain(vec2(x*5.,1.)))*.6);
    if(p.y>top){
        float d=p.y-top;
        c=ink*(.69+grit*2.6)+ember*exp(-d*21.)*(grit+.38);
        if(p.y<seam) c+=ember*.76*exp(-split*185.)*(.08+strike)*step(.18,p.y);
        if(p.y>seam){
            float lip=p.y-seam;
            c=ink*.43+ember*exp(-abs(lip-.065)*43.)*(.18+grainy*.41);
            if(lip>.064)c+=ink*(1.+grit*1.6);
            c+=ember*reply*exp(-length((p-vec2(.21,seam+.024))*vec2(1.,2.7))*6.)*3.2;
        }
        c+=ember*strike*exp(-length(p-vec2(.04,.417))*12.)*2.;
    }
    // Forearm, leather cuff with gilt piping and fingers wrapped around a haft.
    float lift=stroke(t,10.86)+stroke(t,11.24);
    float approach=1.-smoothstep(7.25,9.45,t);
    float retreat=smoothstep(11.54,12.75,t);
    vec2 fist=vec2(-.248-.26*approach-.25*retreat,.235-.095*lift-.09*approach+.03*retreat);
    vec2 tip=fist+vec2(.289-.065*lift,.138-.21*lift-.1*approach-.14*retreat);
    vec2 axis=normalize(tip-fist);
    vec2 across=vec2(-axis.y,axis.x);
    vec2 local=vec2(dot(p-tip,axis),dot(p-tip,across));
    float handle=segment(p,fist-axis*.19,tip);
    if(handle<.016)c=ink+ember*(.21*grit+.27*band(handle-.013,.002));
    float head=max(abs(local.x)-.046+local.y*.06,abs(local.y)-.056);
    if(head<.0){
        float bevel=band(head+.004,.002)+.58*band(abs(local.y)-.041,.003);
        float boss=band(abs(local.x)+abs(local.y)-.018,.002);
        c=ink*(.6+grainy)+ember*(.22*step(local.y,-.021)+.64*bevel+.46*boss);
    }
    vec2 arm=p-fist;
    float cuff=abs(arm.y-arm.x*.22)-.072+.13*arm.x;
    if(arm.x<-.034&&cuff<0.){
        c=ink*(.8+grit)+vec3(.38,.076,.034)*grainy;
        c+=ember*(band(arm.x+.138,.007)+band(arm.x+.162,.002)+band(cuff+.004,.003))*.55;
    }
    if(length(arm*vec2(.87,1.))<.076)c=ink;
    for(int i=0;i<4;i++){
        vec2 finger=arm-vec2(float(i)*.036-.052,.022);
        float knuckle=length(finger*vec2(2.45,1.));
        if(knuckle<.046)c=ink+ember*(.055+.22*grainy+.26*smoothstep(.026,.046,knuckle));
    }
    if(segment(arm,vec2(-.043,-.041),vec2(.038,-.009))<.025)c=ink+ember*(.14+.23*grainy);
    // Brief spray above the struck rock, then at each answering blow below.
    vec2 spray=p-vec2(t<12.?.04:.21,t<12.?.4:.67);
    float pulse=strike+reply;
    float sand=hash(floor((spray+vec2(0.,.075*pulse))*174.));
    c+=ember*step(.915,sand)*pulse*4.5*exp(-length(spray*vec2(1.,2.))*7.);
    return c*(.75+.47*grainy);
}

void fragment() {
    vec2 p=vec2((UV.x-.5)*aspect,UV.y);
    vec3 c;
    if(seconds>=7.&&seconds<15.){
        c=sounding(p,seconds);
    }else if(elapsed<15.){
        c=siege(p,elapsed);
        c=crossing(c,p,seconds);
        c*=1.-smoothstep(13.55,15.,elapsed);
    }else{
        c=below(p,elapsed);
        float return_signal=knock(seconds,26.12)+knock(seconds,26.62)+knock(seconds,27.12);
        c+=vec3(1.,.56,.17)*return_signal*exp(-length((p-vec2(.21,.62))*vec2(1.,1.75))*6.);
        c*=smoothstep(15.,16.,elapsed)*(1.-smoothstep(21.5,23.,elapsed));
    }
    vec2 ash=p*vec2(35.,22.)+elapsed*vec2(1.86,.59);
    float speck=hash(floor(ash));
    c+=vec3(1.,.61,.27)*band(length(fract(ash)-.5),.036)*step(.86,speck)*.67;
    c*=1.-.6*smoothstep(.32,1.,length(p-vec2(0,.45)));
    c*=1.-.96*smoothstep(.62,.864,p.y);
    c*=smoothstep(0.,.07,p.y)*smoothstep(0.,1.6,elapsed);
    c+=(hash(floor(p*900.))-.5)*.046;
    COLOR=vec4(c,1.);
}
