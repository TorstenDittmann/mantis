// dotnet run tools/redline-wrap.cs from the repo root. Requires librsvg, Cairo and ImageMagick.
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using static System.Math;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (bool coupe in new[] {false,true})
{
    string paint = coupe?"#bb1e12":"#1348a4", trim = coupe?"#fff2cb":"#ffc424";
    var svg = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='4096' height='2048'>");
    var rng = new Random(825);
    for (int side=0;side<2;side++)
    {
        svg.Append($"<g transform='translate(0 {1024*side})'><rect width='4096' height='1024' fill='{paint}'/>");
        void Mark(int x,int y,int size,string ink,string label) =>
          svg.Append($"<text transform='translate({x} {y}) scale({1-side*2} 1) skewX(-10)' text-anchor='middle' font-family='DejaVu Sans' font-weight='bold' font-size='{size}' fill='{ink}'>{label}</text>");
        svg.Append($"""
        <path fill='#101822' d='M0 825 L1460 658 2180 639 3240 75 3470 75 2740 587 4096 766V1024H0Z'/>
        <path fill='{trim}' d='M0 772L1410 609 2150 591 3030 95H3212L2184 665 1330 692 0 801Z'/>
        <path fill='white' d='M0 726L1460 570 2130 552 2920 109H2990L2150 581 1410 598 0 749Z'/>
        <path fill='#fcfcfa' d='M2200 679L3190 161 3020 377 2580 651Z'/>
        <path fill='{trim}' d='M2250 705L2580 669 3100 418 2530 728Z'/>
        <rect x='1540' y='211' width='537' height='476' rx='12' fill='#faf9f1'/>
        <rect x='1543' y='214' width='531' height='76' fill='#161c26'/>
        <rect x='1543' y='214' width='67' height='76' fill='#e63913'/>
        """);
        Mark(1838,270,52,"white","FOREST CUP");
        Mark(1782,615,376,"#111620","07");
        Mark(1795,669,37,"#111620","INTERNATIONAL");
        Mark(2165,838,94,"#fbfaf7","NORTHLINE");
        Mark(2680,240,128,"#ffffff",coupe?"GTR":"RS");
        Mark(2640,295,38,trim,"MOTORSPORT");
        Mark(1320,277,65,"white","VECTOR");
        Mark(1320,330,45,trim,"RACING");
        Mark(760,199,69,"white","POLAR");
        Mark(2065,909,35,trim,"F A C T O R Y    T E A M");
        for(int j=0;j<18;j++)
            svg.Append($"<path fill='{trim}' d='M{1475+j*66} 742l28 -32h35l-28 32Z'/>");
        // Clusters of gravel splash trails thrown aft by both tyres.
        foreach(int wheel in new[]{926,3170})
        for(int i=0;i<490;i++)
        {
            double h=rng.NextDouble(), x=wheel+330+rng.NextDouble()*730, y=955-760*h*h;
            if(x>4080)continue;
            string dirt=i%3==0?"#574330":"#b9976d";
            svg.Append($"<g fill='{dirt}' opacity='{.12+.52*rng.NextDouble():F2}' transform='translate({x:F1} {y:F1}) rotate(-22)'>");
            for(int k=0;k<15;k++)
            {
                double r=.6+Pow(rng.NextDouble(),5)*8*(1-.7*h);
                svg.Append($"<ellipse cx='{rng.Next(-56,56)}' cy='{rng.Next(-18,18)}' rx='{r*1.7:F1}' ry='{r:F1}'/>");
            }
            svg.Append("</g>");
        }
        svg.Append("</g>");
    }
    var data=Encoding.UTF8.GetBytes(svg.Append("</svg>").ToString());
    var handle=rsvg_handle_new_from_data(data,(nuint)data.Length,0);
    var surface=cairo_image_surface_create(0,4096,2048);
    if(handle==0 || !rsvg_handle_render_cairo(handle,cairo_create(surface)))throw new Exception();
    string png=Path.GetTempFileName();
    if(cairo_surface_write_to_png(surface,png)!=0)throw new Exception();
    string file=coupe?"scarlet":"ocean";
    using var convert=Process.Start("convert",$"{png} -sampling-factor 4:4:4 -quality 96 samples/Redline/Art/Masters/{file}.jpg")!;
    convert.WaitForExit();
    File.Delete(png);
    if(convert.ExitCode!=0)throw new Exception();
}
[DllImport("librsvg-2.so.2")]static extern nint rsvg_handle_new_from_data(byte[] data,nuint length,nint error);
[DllImport("librsvg-2.so.2")]static extern bool rsvg_handle_render_cairo(nint handle,nint cr);
[DllImport("libcairo.so.2")]static extern nint cairo_image_surface_create(int format,int width,int height);
[DllImport("libcairo.so.2")]static extern nint cairo_create(nint surface);
[DllImport("libcairo.so.2")]static extern int cairo_surface_write_to_png(nint surface,string path);
