// Sparse, fine droplets crossing the lens. Project the streak onto the camera's
// direction of travel. Fine spray near the wheels and puddles on the road are in 3D.
float shower(vec2 uv, float seed, float scale, float speed, float slant, float clockTime) {
    vec2 down = normalize(vec2(slant,1.));
    vec2 cell = vec2(dot(uv,vec2(down.y,-down.x)),dot(uv,down)+clockTime*speed);
    cell *= scale*vec2(49.,6.7);
    vec2 id = floor(cell)+seed, c = fract(cell)-.5;
    float r = hash21(id);
    c.x += (hash21(id+37.)-.5)*.8;
    c.y += (hash21(id+2.1)-.5)*.62;
    float a = smoothstep(.37,.94,r);
    return a * exp(-c.x*c.x*535.-c.y*c.y*(84.+111.*r));
}
void screen(inout vec3 color, ScreenInput i) {
    vec2 p = i.uv-.5;
    float edge = dot(p,p);
    // Reduce stair-stepping on small, bright accents without softening flat paint.
    vec2 dx = vec2(1./i.size.x,0.), dy = vec2(0.,1./i.size.y);
    vec3 axisX = screenColor(i.uv-dx) + screenColor(i.uv+dx);
    vec3 axisY = screenColor(i.uv-dy) + screenColor(i.uv+dy);
    vec3 avg = .25*(axisX+axisY);
    vec3 delta = abs(color-avg);
    float sharp = smoothstep(.028,.21,max(delta.x,max(delta.y,delta.z)));
    color = mix(color,avg,sharp*.27);
    // A short exposure on the passing scenery only. Keep the tracked subject sharp.
    float falloff = smoothstep(.064,.285,edge)*travel.y;
    if (falloff>.005) {
        vec2 stepUV = (p*travel.z+vec2(travel.x*.56,.03))*falloff*.009;
        vec3 sum = screenColor(i.uv-stepUV)+screenColor(i.uv+stepUV)
            +screenColor(i.uv-stepUV*.48)+screenColor(i.uv+stepUV*.48);
        color = mix(color,sum*.25,falloff*.82);
    }
    // Refract three pressure fronts about the actual projected mouth.
    if(pressure.w>0.001) {
        vec2 d = i.uv - pressure.xy;
        vec2 aspect = vec2(i.size.x/i.size.y,1.);
        float r = length(d*aspect);
        float angle = atan(d.y,d.x+.00001);
        float rough = noise2(vec2(9.*angle, 26.*r-i.time*22.));
        float u = r+.022*(rough-.5) - pressure.z;
        float a = exp(-1130.*u*u);
        float b = exp(-2250.*(u+.135)*(u+.135));
        float c = exp(-720.*(u+.255)*(u+.255));
        float wave = (a-.73*b+.33*c)*pressure.w;
        vec2 v = d/max(r,.003);
        vec2 uv = i.uv - v*wave*(.018+.011*rough);
        vec3 bent = screenColor(uv);
        bent.r = screenColor(uv-.004*v*wave).r;
        bent.b = screenColor(uv+.006*v*wave).b;
        color = mix(color,bent,min(1.,abs(wave)*4.));
        color += vec3(.34,.51,.65)*(rough+.04)*(.74*a+.42*b+.23*c)*pressure.w;
    }
    // Project the field in metres. The disk, refraction and foreground
    // debris share the point between the blades, including on a direct seek.
    if(well.z>0.) {
        vec2 aspect=vec2(i.size.x/i.size.y,1.);
        vec3 unbent=color;
        vec2 d=(i.uv-well.xy)*aspect;
        float r=length(d);
        vec2 dir=d/max(r,.0001);
        float age=well.w;
        float time=age+3.5;
        // Keep the horizon inside the claws while the machine fights it.
        float build=.19*smoothstep(0.,.68,time)+.81*smoothstep(2.29,2.92,time);
        float crush=1.-smoothstep(-.66,-.092,age);
        float charge=smoothstep(0.,.31,time)*crush;
        float scale=well.z;
        float surge=1.+.46*smoothstep(2.47,2.87,time);
        float radius=min(.768,scale*(.23+15.31*build)*surge)*charge;
        float x=r/max(radius,.001);
        float flare=exp(-max(0.,age)*5.9)*smoothstep(-.032,.013,age);
        float shock=max(0.,age)*45.*scale;
        float waveLife=smoothstep(0.,.025,age)*(1.-smoothstep(.42,1.42,age));
        float turbulence=noise2(dir*9.+r*1.3-age*3.)-.5;
        float foam=noise2(dir*38.+r*11.-age*9.);
        float wave=r-shock*(1.+.061*turbulence+.017*foam);
        float w=.019+.059*max(age,0.);
        float z=wave/w;
        float front=exp(-z*z)*waveLife;
        float tail=exp(-(z+2.76)*(z+2.76))*.43*waveLife;
        float gravity=charge*(1.-smoothstep(.993,1.21,x));
        // Stretched and inverted copies of the skyline on the outer lip.
        float force=gravity*radius*(1.43/max(.91,x))+.058*(front-tail);
        vec2 bend=(dir+.39*gravity*vec2(-dir.y,dir.x))*force/aspect;
        vec2 sampleAt=clamp(i.uv-bend,vec2(.001),vec2(.999));
        vec3 lens=screenColor(sampleAt);
        lens.r=screenColor(sampleAt+.055*bend).r;
        lens.b=screenColor(sampleAt-.048*bend).b;
        color=mix(color,lens,min(1.,gravity+front+tail));
        vec3 cold=vec3(.058,.64,1.);
        vec3 hot=vec3(1.,.27,.039);
        vec3 white=vec3(.86,.96,1.);
        // The back of the disk wraps over the pole. Across the foreground
        // its hot inner edge passes in front of the dark core.
        if(charge>.001) {
            float a=atan(d.y,d.x+.00001);
            float rough=noise2(dir*19.+x*4.-time*4.);
            float fizz=noise2(dir*81.+x*11.+time*12.);
            float lip=x-1.+.006*(rough-.5);
            float ring=exp(-abs(lip)*125.);
            float halo=exp(-abs(lip)*9.8);
            float twirl=a+x*3.6+time*3.8;
            vec2 arms=vec2(cos(twirl),sin(twirl));
            float grain=noise2(arms*9.+x*17.+time*12.);
            float spiral=noise2(arms*3.6+x*7.+time*4.)*(.35+grain);
            float flow=exp(-abs(x-1.16)*4.4)*spiral*spiral;
            float jets=pow(noise2(dir*69.+time*2.),5.)*smoothstep(.71,1.,x)*exp(-abs(x-1.16)*2.);
            vec2 p1=d/max(radius,.001);
            vec2 s=vec2(p1.x*.957+p1.y*.29,p1.y*.957-p1.x*.29);
            float eq=s.y+.116+.061*sin(s.x*2.+time*1.8)-.021*turbulence;
            float back=abs(eq+.98*sqrt(max(0.,1.28-.65*s.x*s.x)));
            float disk=min(abs(eq),back+.025);
            float dust=noise2(vec2(s.x*3.-time*6.,disk*82.+time*4.));
            float layers=noise2(vec2(s.x*9.-time*4.,disk*172.+dust*1.4));
            float band=(.31+dust)*(.28+layers)*exp(-disk*19.)*(1.-smoothstep(.89,2.43,x));
            float fire=pow(max(0.,rough),2.)*exp(-abs(lip-.095)*13.);
            float rim=ring*(1.+.34*fizz)+halo*(.32+rough)*(.28+fizz);
            color*=1.-(.14+.32*(1.-smoothstep(1.,1.69,x)))*charge*build;
            color=mix(color,vec3(.001,.002,.009),charge*(1.-smoothstep(.976,1.003,x)));
            color+=charge*(cold*(.61*rim+flow*1.32+jets*.78)
                +white*(ring*1.91+band*band*1.47)
                +mix(hot,vec3(.17,.84,1.),smoothstep(-.76,.89,s.x))*(band*2.04+.11*halo)
                +hot*(fire*1.35+.52*flow));
            // Fold narrow images of the accretion belt inside the rim.
            float arc=exp(-abs(x-.815-.033*sin(3.*a+time*4.))*192.);
            float echoes=exp(-abs(x-.908+.012*rough)*72.)*(.18+.62*fizz);
            color+=charge*(cold*echoes*.27+mix(hot,cold,.5+.5*dir.x)*arc*.31)
                *(.44+.42*sin(a*2.+time*4.));
        }
        // A contracting pressure shell outruns the collapsing horizon.
        // Hold the blackout briefly before driving the shock through the lens.
        float pinch=smoothstep(-.66,-.31,age)*(1.-smoothstep(-.15,-.074,age));
        float fold=r-(.08+(1.03+scale*6.)*(1.-smoothstep(-.66,-.088,age)))*(1.+.043*turbulence);
        float line=exp(-abs(d.y)*205.-abs(d.x)*2.9);
        float flash=exp(-r*3.2)*flare;
        color+=pinch*(cold+white*foam)*exp(-abs(fold)*95.);
        color+=cold*(front*(.35+foam)+.49*tail+flash*1.51)
            +white*(.97*front*front*foam+.89*flash+line*(charge*build*.35+flare*4.1));
        // The bike has already passed the field. Restore that foreground
        // in projected metres before applying the global exposure dip.
        vec2 bike=(i.uv-foreground.xy)*aspect/max(.0001,foreground.z);
        float keep=1.-smoothstep(1.04,1.65,length(bike*vec2(.85,1.14)));
        color=mix(color,unbent+vec3(.025,.081,.123)*charge,keep);
        color*=1.-.82*smoothstep(-.26,-.092,age)*(1.-smoothstep(-.047,0.,age));
    }
    vec3 image = clamp((color - .18)*1.11 + .128, .0, 1.);
    float luma = dot(image, vec3(.27,.65,.08));
    image = mix(image, vec3(luma), .14);
    // Lower the midtones without flattening the neon, visor highlights or the flare.
    image = pow(image, vec3(1.246,1.166,1.144)) * vec3(1.042,1.024,1.058);
    image += vec3(.006,.014,.024) * (1. - luma);
    vec2 lensUV = vec2(p.x*i.size.x/i.size.y,p.y);
    float slant = -.262+travel.x*1.45;
    float drops = shower(lensUV,4.3,1.03,-1.64,slant,travel.w)
        +.78*shower(lensUV,8.6,1.62,-.97,slant*.92,travel.w);
    image += vec3(.63,.82,1.) * drops * (.23+.21*luma) * (.39+.61*smoothstep(.044,.219,edge)) * (.83+.17*travel.y);
    color = image * (1.045 - .72*edge);
}
