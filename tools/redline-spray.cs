// dotnet run tools/redline-spray.cs from the repository root. Requires ImageMagick.
#:property PublishAot=false
using System.Diagnostics;
using static System.MathF;

const int W=2048,H=1024;
var img=new byte[4*W*H];
var rng=new Random(279);
var grid=Enumerable.Range(0,256*256).Select(_=>rng.NextSingle()).ToArray();
float Noise(float x,float y)
{
    float F(int i,int j)=>grid[(i&255)*256+(j&255)];
    int a=(int)Floor(x),b=(int)Floor(y);
    float t=x-a,u=y-b;
    t*=t*(3-2*t); u*=u*(3-2*u);
    return (1-u)*((1-t)*F(a,b)+t*F(a+1,b))+u*((1-t)*F(a,b+1)+t*F(a+1,b+1));
}
byte Byte(float a)=>(byte)Math.Clamp(a,0,255);
for(int y=0;y<H;y++)
    for(int x=0;x<W;x++)
    {
        int i=(y*W+x)*4;
        float v=(float)y/H;
        float spray=.36f*Noise(x/128f,y/67f)+.29f*Noise(x/32f,y/23f)+.21f*Noise(x/8f,y/7f)+.14f*rng.NextSingle();
        float runoff=Noise(x/4f,y/113f);
        float g=89+139*spray+25*rng.NextSingle();
        img[i]=Byte(g);img[i+1]=Byte(.94f*g);img[i+2]=Byte(.815f*g);
        img[i+3]=Byte((12+119*v*v+136*Pow(v,7))*Max(0,3.6f*spray-.85f)*(.65f+.64f*runoff));
    }
// A few broad strokes, many pinhead speckles, plus straight gravity streaks.
for(int cluster=0;cluster<5100;cluster++)
{
    float cx=rng.NextSingle()*W,cy=H*(1-Pow(rng.NextSingle(),2.3f));
    float reach=13+82*rng.NextSingle();
    float skew=rng.NextSingle()-.5f;
    for(int j=0;j<26;j++)
    {
        float h=rng.NextSingle()*reach;
        float x0=cx+skew*h+15*(rng.NextSingle()-.5f), y0=cy-h;
        float r=.42f+5*Pow(rng.NextSingle(),9)*(.25f+.87f*cy/H);
        float length=r*(j==0?6:1.16f);
        float strength=(109+144*rng.NextSingle())*(.5f+.57f*cy/H);
        for(int y=Math.Max(0,(int)(y0-length-1));y<=Math.Min(H-1,y0+length+1);y++)
            for(int x=(int)(x0-r-1);x<=x0+r+1;x++)
            {
                float dx=(x-x0)/r,dy=(y-y0)/length;
                float alpha=strength*Math.Clamp((1-dx*dx-dy*dy)*2,0,1);
                int k=(y*W+(x&(W-1)))*4+3;
                img[k]=Byte(Max(img[k],alpha));
            }
    }
}
using var process=Process.Start(new ProcessStartInfo("magick",$"-size {W}x{H} -depth 8 rgba:- -strip +dither -colors 240 PNG32:samples/Redline/Art/Masters/spray.png"){RedirectStandardInput=true})!;
process.StandardInput.BaseStream.Write(img);
process.StandardInput.Close();
process.WaitForExit();
return process.ExitCode;
