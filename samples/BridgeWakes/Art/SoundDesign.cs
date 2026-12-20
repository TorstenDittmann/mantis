// dotnet run samples/BridgeWakes/Art/SoundDesign.cs -c Release -- /path/to/recordings
// Print stereo Ogg stems from the recordings named in CREDITS.md.
// Playback uses Mantis' normal audio buses on both hosts.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static System.Math;
using static System.Console;

if(args.Length is <1 or >2 || (args.Length==2 && args[1]!="--bike"))
    throw new ArgumentException("Pass the recordings directory and optionally --bike, or just --gravity.");
var source=Path.GetFullPath(args[0]);
string Here([CallerFilePath] string f="") => Path.GetDirectoryName(f)!;
string assets=Path.GetFullPath(Path.Combine(Here(),"../Assets"));
var folder=Directory.CreateDirectory(Path.Combine(assets,"Audio"));
const int sr=48000;
var rng=new Random(19371);
double Rand()=>rng.NextDouble()*2-1;
var cache=new Dictionary<string,float[]>();
var raw=Array.Empty<float>();
double duration=0;
Process Ffmpeg(bool encode,params string[] arguments)
{
    var info=new ProcessStartInfo("ffmpeg"){RedirectStandardInput=encode,RedirectStandardOutput=!encode,UseShellExecute=false};
    foreach(string arg in new[]{"-loglevel","error","-nostdin","-y"}.Concat(arguments))info.ArgumentList.Add(arg);
    return Process.Start(info)!;
}
float[] Recording(string name)
{
    if(cache.TryGetValue(name,out var ready))return ready;
    using var process=Ffmpeg(false,"-i",Path.Combine(source,name+".mp3"),"-ar","48000","-ac","2","-t","98","-f","f32le","-");
    using var output=new MemoryStream();
    process.StandardOutput.BaseStream.CopyTo(output);
    process.WaitForExit();
    if(process.ExitCode!=0)throw new InvalidDataException(name);
    return cache[name]=MemoryMarshal.Cast<byte,float>(output.ToArray()).ToArray();
}
void Start(double seconds)
{
    duration=seconds;
    raw=new float[2*(int)Round(seconds*sr)];
}
static double Ease(double t) {t=Clamp(t,0,1);return t*t*(3-2*t);}
static double Window(double t,double len,double a,double r)=>Ease(t/a)*Ease((len-t)/r);
void Add(int j,double l,double r,double pan=0)
{
    if(j<0||j>=raw.Length/2)return;
    raw[j*2]+=(float)(l*(1-Max(0,pan)));
    raw[j*2+1]+=(float)(r*(1+Min(0,pan)));
}

// Resample at a moving rate. Combine different parts of the same recording
// through band-limited paths to separate the attack from the weight of a hit.
void Take(string file,double at,double offset,double len,double rate,double gain,double pan=0,
    double high=32,double low=17000,double attack=.005,double tail=.13,double bend=0)
{
    float[] data=Recording(file);
    double hp=1-Exp(-Tau*high/sr),lp=1-Exp(-Tau*low/sr);
    double l=0,r=0,a=0,b=0,x=offset*sr;
    int sample=(int)Round(at*sr);
    for(int j=0;j<len*sr;j++){
        int i=(int)x;
        if(i<0||i*2+3>=data.Length)break;
        double f=x-i,t=(double)j/sr;
        l+=lp*(data[2*i]*(1-f)+data[2*i+2]*f-l);
        r+=lp*(data[2*i+1]*(1-f)+data[2*i+3]*f-r);
        a+=hp*(l-a);b+=hp*(r-b);
        double g=gain*Window(t,len,attack,tail);
        Add(sample+j,(l-a)*g,(r-b)*g,pan);
        x+=rate+bend*t/len;
    }
}
void LowHit(double at,double hz,double len,double gain,double pan=0)
{
    int first=(int)(at*sr);
    double phase=0;
    for(int i=0;i<len*sr;i++){
        double t=(double)i/sr;
        phase+=Tau*hz*(.92+1.36*Exp(-48*t)+.34*Exp(-5*t))/sr;
        double v=Tanh(1.27*Sin(phase)+.34*Sin(1.49*phase)+.14*Sin(3.05*phase))*
            gain*Window(t,len,.011,.23)*Exp(-4.5*t/len);
        Add(i+first,v,v,pan);
    }
}
// Diffuse the tail into many asynchronous reflections across the canyon.
// Each return gets darker. Leave the initial close sound entirely dry.
void Space(double wet,double decay)
{
    var dry=(float[])raw.Clone();
    foreach(int delay in new[]{1747,2543,4111,5333,7307,8819,9941,12491}){
        double l=0,r=0;
        var ring=new double[2*delay];
        double feedback=Exp(-6.91*delay/(sr*decay));
        for(int j=0;j<raw.Length;j+=2){
            int k=j%(delay*2);
            l+=.29*(ring[k]-l);r+=.29*(ring[k+1]-r);
            ring[k]=dry[j]+.707*feedback*(l-r);
            ring[k+1]=dry[j+1]+.707*feedback*(r+l);
            raw[j]+=(float)(wet*(.9*l-.27*r));
            raw[j+1]+=(float)(wet*(.9*r+.27*l));
        }
    }
}
void Print(string id,double gain,double tail=.16,double cross=0)
{
    int n=(int)Round(cross*sr),last=raw.Length/2;
    if(n>0){
        last-=n;
        for(int i=0;i<n;i++){
            double u=Ease((double)i/n);
            for(int k=0;k<2;k++)
                raw[2*i+k]=(float)(Sqrt(u)*raw[2*i+k]+Sqrt(1-u)*raw[2*(i+last)+k]);
        }
    }
    for(int j=0;j<last;j++){
        double f=n>0?1:Window((double)j/sr,duration,.002,tail);
        for(int k=2*j;k<2*j+2;k++)raw[k]=(float)(.93*f*Tanh(gain*raw[k]));
    }
    string path=Path.Combine(folder.FullName,id+".ogg");
    using var process=Ffmpeg(true,"-f","f32le","-ar","48000","-ac","2","-i","-","-c:a","libvorbis","-q:a","6","-metadata","title=The Bridge Wakes / "+id,path);
    process.StandardInput.BaseStream.Write(MemoryMarshal.AsBytes(raw.AsSpan(0,2*last)));
    process.StandardInput.Close();process.WaitForExit();
    if(process.ExitCode!=0)throw new Exception(id);
    WriteLine($"{id} {last/(double)sr:F2} s");
}

// Dark, detuned brass over a breathing bass pedal. The highest partials
// lag behind the fundamental on the way in, like a bowed steel string.
void Horn(double at,double len,double note,double gain,double attack,double release,double brightness=1)
{
    double frequency=440*Pow(2,(note-69)/12);
    foreach(double pan in new[]{-.76,0,.76}){
        double phase=Rand()*PI,slow=Rand()*PI;
        double hz=frequency*(1+pan*.0065+.00076*Rand());
        int start=(int)(at*sr);
        double dust=0;
        for(int j=0;j<len*sr;j++){
            double t=(double)j/sr;
            double swell=Window(t,len,attack,release);
            phase+=Tau*hz*(1-.036*Exp(-3*t)+.0018*Sin(t*4.3+slow)+.0023*Cos(1.13*t+pan))/sr;
            dust=.978*dust+.022*Rand();
            double tone=Sin(phase+.13*Sin(2*phase)+.25*dust);
            double bow=brightness*swell*(.59+.17*Sin(1.61*t+slow));
            tone=Tanh(.94*tone+bow*(Sin(2*phase)+.58*Sin(3*phase)+.35*Sin(5*phase)+.14*Sin(7*phase)));
            Add(start+j,tone*gain*swell,tone*gain*swell,pan);
        }
    }
}
// Match four clean pulls by combustion phase. A four-stroke inline four at
// 12,000 RPM fires 400 times/sec. Track the phase of that harmonic inside
// each recorded sweep and resample to crank angle before joining the takes.
// This leaves the exhaust texture intact while the bike controls the RPM.
void Superbike()
{
    float[] tape=Recording("ninja");
    const int cycle=sr/400, hop=cycle*2, half=cycle*4, overlap=cycle*64;
    var loop=new List<float>();
    foreach(var (start,stop) in new[]{(8.64,11.52),(12.71,14.06),(15.36,16.57),(20.13,21.63)})
    {
        int from=(int)(sr*start),to=(int)(sr*stop);
        var phase=new List<double>();
        for(int i=from;i<=to;i+=hop)
        {
            double x=0,y=0;
            for(int j=-half;j<=half;j+=3){
                double a=Tau*j/cycle;
                double v=(1+Cos(PI*j/half))*(tape[2*(i+j)]+tape[2*(i+j)+1]);
                x+=v*Cos(a);y-=v*Sin(a);
            }
            double turn=Atan2(y,x)/Tau;
            if(phase.Count>0)turn+=Round(phase[^1]+2-turn);
            phase.Add(turn);
        }
        double zero=Ceiling(phase[0]);
        int count=(int)Floor((phase[^1]-zero)/4)*4*cycle;
        int pos=Max(0,loop.Count-2*overlap),k=0;
        for(int j=0;j<count;j++){
            double target=zero+(double)j/cycle;
            while(phase[k+1]<target)k++;
            double p=from+hop*(k+(target-phase[k])/(phase[k+1]-phase[k]));
            int ix=(int)p;
            for(int ch=0;ch<2;ch++,pos++){
                int n=2*ix+ch;
                float value=float.Lerp(tape[n],tape[n+2],(float)(p-ix));
                if(pos<loop.Count)loop[pos]=float.Lerp(loop[pos],value,(float)Ease((double)j/overlap));
                else loop.Add(value);
            }
        }
    }
    Start(loop.Count/(2.0*sr));
    // Keep the onboard hiss above the engine orders. A low induction pulse
    // and the sharper exhaust reflections share the same crank angle.
    Take("hornet",0,43.2,duration,1.41,2.05,0,1270,10400,.01,.01);
    for(int ch=0;ch<2;ch++)
    {
        double lp=0,caseNoise=0;
        for(int i=0;i<loop.Count/2;i++){
            int j=i*2+ch;
            double phase=Tau*i/cycle;
            double v=loop[j];
            lp+=.096*(v-lp);
            double pull=.097*Cos(phase*.25+.42)+.072*Sin(phase*.5-.3);
            // The short intake path brightens at the top of the sweep.
            // Keep some of the irregular combustion chatter between pulses.
            caseNoise+=.44*(v-caseNoise);
            double air=loop[j]-caseNoise;
            double bark=Tanh(1.88*v+.21*Sin(phase*.5))-.92*v;
            raw[j]+=(float)(.52*v+.65*(v-lp)+1.14*air+.24*bark+pull);
        }
    }
    Space(.048,.63);
    Print("motor",1.17,cross:(double)overlap/sr);
}
// A rising, narrowing field, a short airless gap, then a separate impact.
// This uses its own noise sequence so printing it cannot change any other cue.
void Gravity()
{
    var grain=new Random(873);
    double Noise()=>2*grain.NextDouble()-1;
    Start(1.45);
    for(int channel=0;channel<2;channel++)
    {
        double rotor=0,metal=0,lp=0,hp=0,whine=0;
        for(int i=0;i<raw.Length/2;i++)
        {
            double t=(double)i/sr, u=Min(1,t/1.29), bend=u*u*u;
            double envelope=Window(t,1.337,.21,.072)*(.2+.8*u);
            rotor+=Tau*(79-48*u)/sr;
            metal+=Tau*(115+620*bend)*(1+.007*channel)/sr;
            whine+=Tau*(199+1083*bend)*(1+.011*channel)/sr;
            double beat=.7+.3*Sin(12*t+29*bend+channel*1.53);
            lp+=(Noise()-lp)*(.039+.38*bend);
            hp+=(lp-hp)*(.004+.047*bend);
            double v=.48*Sin(rotor)+.16*Sin(2*rotor)
                +beat*(.15*Sin(metal+.87*Sin(whine))+.061*Sin(whine)+1.17*(lp-hp));
            raw[2*i+channel]=(float)(v*envelope);
        }
    }
    Print("infall",1.23,.056);
    Start(3.45);
    LowHit(0,45,1.79,.94);
    LowHit(.097,34,2.24,.58);
    LowHit(.356,54,1.55,.29,-.36);
    for(int channel=0;channel<2;channel++)
    {
        double low=0,body=0,fast=0,sweep=0;
        for(int i=0;i<raw.Length/2;i++)
        {
            double t=(double)i/sr;
            double white=Noise();
            fast+=.48*(white-fast);
            body+=.046*(white-body);
            low+=.014*(body-low);
            sweep+=Tau*(78+510*Exp(-t*33))*(1+.018*channel)/sr;
            double crack=fast*Exp(-t*26)+body*Exp(-t*6);
            double rubble=4*low*Exp(-t*2.17)+1.41*body*Exp(-t*2.7);
            raw[2*i+channel]+=(float)(crack*.87+rubble+.35*Sin(sweep)*Exp(-t*7.7));
        }
    }
    Space(.146,2.74);
    Print("backwash",1.24,.83);
}
if(args[0]=="--gravity"){Gravity();return;}
Superbike();
if(args.Length==2)return;
Gravity();

Start(75);
foreach(var (at,len,key) in new (double,double,double)[]{
    (0,10.3,26),(8.4,7.86,22),(14.5,7.69,24),(20.1,5.83,26),
    (24.1,6.5,25),(29.6,5.66,26),(35.45,6.04,26),(40.6,4.7,22),
    (44.52,4.65,24),(48.4,4.58,27),(52.4,4.73,25),(56.65,9.67,22),
    (64.8,6.86,26),(69.58,5.41,26)}){
    Horn(at,len,key,.141,1.19,1.51,.41);
    Horn(at+.27,len-.27,key+19,.038,2.2,2.1);
}
foreach(var (at,len,key) in new (double,double,double)[]{
    (1.5,5.5,57),(5.6,5.2,53),(11,5.1,52),(15,6.2,50),
    (21.4,4.9,45),(24.3,6.25,39),(27.4,4.7,38),(30.1,4.1,45),
    (38,4.7,38),(40.63,5.4,41),(44.8,4.7,40),(48.2,5.8,39),(52.8,4.2,37),
    (56.9,7.7,57),(58.8,6.7,65),(61.37,6.99,64),(65.5,7.62,62),(69,5.71,57)}){
    Horn(at,len,key,key<50?.113:.063,key<50?.56:1.47,1.94,1.37);
}
// Percussion cut from bridge materials. A half-time introduction opens up
// into a syncopated chase, then nearly everything drops out at the ramp.
for(int j=0;j<114;j++){
    double t=j*.5;
    if(t<3.5 || t is >=23 and <37.5 || t>=56.2)continue;
    double force=t<15?.46:t<23?.7:1;
    if(j%4==0||t>37&&j%4==3){
        LowHit(t,42,.79,.48*force);
        Take("rock",t-.026,.023,.56,.55,.47*force,Rand()*.25,46,1500,.007,.23);
    }
    if(j%4==2){
        Take("panel",t,0,.59,.45,.14*force,Rand()*.36,150,3300,.009,.42);
        Take("fall",t+.028,.04,.87,.79,.51*force,Rand()*.54,100,5900,.01,.5);
    }
    if(t>13){
        foreach(double h in new[]{0,.248,.369}){
            if(h>.3&&j%3!=0)continue;
            Take("slam",t+h,5.63,.132,1.36+Rand()*.12,(h==0?.077:.043)*force,Rand()*.79,2100,12000,.005,.109);
        }
    }
}
foreach(double t in new[]{.02,10,15,22,24.5,30.25,33,37.5,42.25,48.4,55.51,60.1,65.53,71}){
    LowHit(t,36,2.79,.61);
    Take("blast",t-.068,.022,2.64,.41,.31,0,31,380,.076,.68);
    if(t>5)Take("panel",t-2.33,6.33,2.37,-.572,.13,.22,65,6100,1.24,.14);
}
Take("creak",22.77,6.91,5.7,-.44,.28,-.23,43,770,1.77,1.17);
Space(.106,4.89);
Print("score",1.16,2.28);

Start(23);
Take("rain",0,19,23,1,2.9,0,95,18000,.005,.03);
Take("pass",2,1.1,4.8,.82,.36,.72,232,12400,.84,1);
Take("pass",11,4.53,5,-.79,.33,-.81,165,13500,.71,1.63);
Take("jet",0,6.23,22,.49,.29,0,55,910,.005,.05);
Print("asphalt",2.2,cross:3);
Start(11);
Take("arc",0,4,11,.81,.87,.13,141,13600,.005,.09);
Take("arc",0,38,11,.67,.47,-.64,220,8800,.005,.1);
Take("creak",0,2,11,.47,.23,-.24,43,1900,.16,.11);
Take("jet",0,4,11,1,.39,0,121,1900,.1,.09);
Print("fault",1.59,cross:1.37);

Start(5.95);
Take("thunder",0,.638,5.9,1,.73);
Take("bolt",.143,8.57,5.8,.79,.56,0,32,1600);
LowHit(.127,41,2.91,.51);
Print("storm",1.25,1.4);
Start(1.32);
Take("arc",0,4.77,.75,1.13,.71);
Take("panel",.04,5,1.18,.94,.49);
Take("slam",.28,7.95,.84,.89,.37,-.48);
Space(.11,1.61);
Print("lock",1.55);
Start(2.72);
Take("creak",0,4.06,2.71,.932,.48,0,60,3570);
Take("arc",.76,.55,1.19,.62,.83,-.4);
Take("jet",.15,1.2,2.37,1.19,.34,0,200,1900,.57,.88);
Take("slam",.39,4.53,1.69,.59,.41,.14);
Space(.107,2.2);
Print("strain",1.64);
Start(1.61);
Take("jet",0,1.16,1.61,2.36,1.15,0,43,4700,.52,.29,.53);
Take("creak",.2,3.94,1.23,1.14,.61,-.29,140,5100,.31,.24,.52);
Take("arc",.036,2.33,1.3,.96,.65,.45);
Space(.11,1.6);
Print("intake",1.68);
Start(4.91);
// The rhythm comes from a growl. Gate two full-band metal recordings with
// its amplitude, then spread the upper partials and leave the sub centered.
Take("roar",0,3.58,2.9,.447,1.26,0,35,2800,.038,.69);
Take("roar",.18,.75,2.87,.57,1.07,-.31,42,3910,.073,.54,-.11);
var throat=raw;
Start(4.91);
Take("creak",0,4.48,3.14,.77,1.61,-.25,86,2300,.075,1.3,-.31);
Take("creak",.01,4.58,2.84,1.24,.71,.53,260,3100,.042,1.71,-.39);
Take("jet",0,3.26,4.66,.81,.83,.11,49,3400,.054,2.56);
Take("arc",.27,4.69,2.71,.72,.49,.49,392,6000);
double gate=0;
for(int j=0;j<raw.Length/2;j++){
    double t=(double)j/sr;
    gate+=.012*(Abs(throat[j*2])-gate);
    double form=.61+.16*Sin(Tau*(35*t+2*Sin(5*t)))+.19*Sin(Tau*73*t+.8*Sin(t*13));
    double gain=form*(.33+2.17*gate)*Window(t,3.73,.03,2.13);
    for(int c=j*2;c<=j*2+1;c++)raw[c]=(float)(raw[c]*gain+.81*throat[c]);
}
Horn(.019,2.6,28,.27,.126,1.68,1.9);
Horn(.17,2.23,35,.17,.17,1.35,1.4);
LowHit(0,43,2.14,.93);
Take("roar",.31,3.63,1.96,.69,1.68,.26,95,2940,.047,.67);
Take("roar",.75,3.63,2.39,.41,1.28,-.21,92,3400,.031,.72);
Take("creak",.58,4.03,2.14,1.55,.57,.17,170,3820,.34,.84,-.68);
Space(.16,3.42);
Print("bellow",1.61,.98);

for(int i=0;i<4;i++){
    Start(1.68);
    double pitch=.81+.11*i;
    Take("boom",.004,6.174,1.44,1.48*pitch,.64);
    Take("jet",.012,3.01,1.36,2.74*pitch,.81,i%2==0?-.36:.36,256,15000,.04,.96,-.81);
    Take("arc",.003,4.81,.33,1.73,.66);
    Take("panel",.021,2.989,.36,1.23*pitch,.314);
    LowHit(0,85,.47,.48);
    Space(.093,1.72);Print("launch"+i,1.49);
    Start(3.31);
    Take("blast",0,0,3.27,pitch,.82,0,33,12900);
    Take("boom",.025,i%2==0?8.15:6.179,1.35,1.15*pitch,.72);
    Take("slam",.079,new[]{.0,2.34,4.53,7.97}[i],2.91,.59*pitch,.78,.23);
    Take("panel",.135,i%2==0?4.99:2.97,2.3,.67*pitch,.51,-.41);
    Take("fall",.28,0,1.96,1.21,.72);
    LowHit(.015,43+i,1.71,.69);Space(.109,2.61);Print("blast"+i,1.23);
    Start(1.89);
    Take("slam",.003,new[]{0,2.33,4.52,7.92}[i],1.77,.41*pitch,.59);
    Take("rock",.011,.024,1.78,.57*pitch,.83);
    Take("panel",.082,0,1.53,.63*pitch,.37,.32);
    LowHit(.025,36+i,1.29,.82);Space(.1,2.41);Print("step"+i,1.37,.49);
}
Start(3.79);
Take("rock",0,0,3.78,.53,1.24);
Take("slam",.084,0,3.62,.57,.81,-.23);
Take("fall",.51,0,3.18,.81,.93,.36);
Take("thunder",.02,.66,3.76,.69,.84);
Take("creak",.17,3.57,3.49,.67,.56);
LowHit(.041,32,2.98,.91);Space(.106,3.12);Print("collapse",1.16,.67);
Start(1.93);
Take("panel",0,4.99,1.91,.72,.86,-.16);
Take("slam",.077,2.43,1.79,1.1,.72,.27);
Take("rock",.03,0,1.84,.86,.94);
LowHit(.027,52,1.18,.82);Space(.127,2.37);Print("clang",1.43,.48);
Start(1.78);
Take("pass",0,2.21,1.67,2.29,1.39,0,60,14500,.06,.94);
Take("jet",0,4.33,1.78,2.19,1.17,0,43,6800,.052,1.39,-1.12);
Take("panel",.09,5,1.49,.74,.29,-.49);
Print("pass",1.58);
Start(3.92);
Take("air",0,36.43,3.9,.77,1.43,.23,26,4300,.17,2.48,-.49);
Take("pass",0,2.42,3.85,.49,1.23,-.34,49,3800,.085,3.33,-.33);
LowHit(.18,31,3.22,.54);
Space(.11,3.73);Print("float",1.09);
Start(2.89);
Take("pass",0,2.35,2.89,.82,1.19,0,114,16000,.03,1.75);
Take("fall",.05,.1,1.36,.62,.81);
Take("panel",.073,0,1.21,.54,.28);
LowHit(.007,47,1.93,.79);
Space(.083,1.95);Print("land",1.47);
