// dotnet run tools/redline-road.cs from repository root. Needs ImageMagick.
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using static System.MathF;

const int N=4096;
const string project="samples/Redline/Art/Masters/";
const string scans="samples/Touchdown/Assets/scans/";
byte[] Read(string file)
{
    using var child=Process.Start(new ProcessStartInfo("magick",file+".jpg -resize 1024x1024! -depth 8 rgb:-"){RedirectStandardOutput=true})!;
    var bytes=new byte[1024*1024*3];
    child.StandardOutput.BaseStream.ReadExactly(bytes);
    child.WaitForExit();
    if(child.ExitCode!=0)throw new InvalidDataException(file);
    return bytes;
}
void Store(string file,byte[] rgb,int size)
{
    using var child=Process.Start(new ProcessStartInfo("magick",$"-size {size}x{size} -depth 8 rgb:- -quality 94 samples/Redline/Art/Masters/{file}.jpg"){RedirectStandardInput=true})!;
    child.StandardInput.BaseStream.Write(rgb);
    child.StandardInput.Close();
    child.WaitForExit();
    if(child.ExitCode!=0)throw new InvalidDataException(file);
}
var stone=Read(project+"gravel");
var relief=Read(project+"gravel-height");
var fines=Read(scans+"mud");
var chips=Read(scans+"debris");
var grit=Read(scans+"gravel");
var moss=Read(project+"moss");
var pixels=new byte[N*N*3];
var height=new float[N*N];
static Vector3 Sample(byte[] src,int x,int y)
{
    int i=3*((x&1023)+1024*(y&1023));
    return new(src[i],src[i+1],src[i+2]);
}
static float Sat(float f)=> Math.Clamp(f,0,1);
static byte B(float f)=>(byte)Math.Clamp(f,0,255);
static float Band(float x,float radius,float feather)=>Sat((radius+feather-Abs(x))/feather);
Parallel.For(0,N,y=>
{
    float t=Tau*y/N;
    float curve=53*Sin(t)+17*Sin(3*t)+5*Cos(8*t);
    float pass=97*Cos(t)-45*Sin(2*t);
    int shift=(int)(37*Sin(t)+19*Sin(4*t));
    for(int x=0;x<N;x++)
    {
        int i=x+y*N;
        int u=x+shift, v=y+(int)(29*Sin(.009f*x));
        var stones=Sample(stone,u,v);
        var gravel=Sample(grit,2*x,y+u);
        var dirt=Sample(fines,x-y,x+y);
        var rock=Sample(chips,-v,u);
        float patches=Sample(fines,x/3,y/4).Y/94f;
        float p=x-N*.5f, a=Abs(p-curve)-398, b=Abs(p-pass)-411;
        float packed=Sat(Band(a,125,193)*.86f+Band(b,99,170)*.6f+.33f*Band(p,910,343)+.42f*(patches-.84f));
        float shoulder=Sat((Abs(p)-1320)/674f+(patches-.87f)*.51f);
        float grains=gravel.X-60;
        Vector3 soil=dirt*new Vector3(1.61f,1.55f,1.42f)+new Vector3(grains*.48f+15);
        Vector3 color=Vector3.Lerp(stones*1.18f,soil,packed*.78f);
        color=Vector3.Lerp(color,rock,Sat((1-packed)*.31f+.39f*shoulder));
        float compaction=Band(a,72,85)+.72f*Band(b,54,74);
        // Uneven bars of a directional gravel tread with a centre groove.
        float Lug(float offset,float position)
        {
            float lateral=Abs(offset);
            float tooth=Abs((position+.51f*lateral)%32-16);
            return Band(lateral,46,7)*Sat((lateral-3)/3)*Band(tooth,4,2)*(1-.66f*Band(lateral-29,1,1));
        }
        float tracks=Lug(a,y+6*Sin(3*t))*Sat(1.35f*patches+.72f*Sin(t*2)-.59f)
                    +.67f*Lug(b,y+14*Sin(t))*Sat(.9f*Cos(t*3)+patches-.89f);
        color*= (.94f+.14f*patches-.082f*compaction-.22f*tracks)*(1-.16f*shoulder);
        float verge=Sat((Abs(p)-1925)/118f+.82f*(patches-.82f)+grains*.009f);
        color=Vector3.Lerp(color,Sample(moss,x/2,y/2)*new Vector3(.85f,.91f,.72f),verge*.88f);
        pixels[i*3]=B(color.X);pixels[i*3+1]=B(color.Y);pixels[i*3+2]=B(color.Z);
        height[i]=Sample(relief,u,v).X*(1-packed*.7f)+(rock.Y-110)*shoulder*.42f+grains*.36f-37*tracks;
    }
});
Store("forest-track",pixels,N);
const int M=N/2;
var normals=new byte[M*M*3];
float H(int x,int y)=>height[(x&(N-1))+N*(y&(N-1))];
for(int y=0;y<N;y+=2)
    for(int x=0;x<N;x+=2)
    {
        int i=3*(x/2+y/2*M);
        var n=Vector3.Normalize(new Vector3(H(x-2,y)-H(x+2,y),H(x,y-2)-H(x,y+2),112));
        normals[i]=B(128+127*n.X); normals[i+1]=B(128+127*n.Y); normals[i+2]=B(128+127*n.Z);
    }
Store("forest-normal",normals,M);
