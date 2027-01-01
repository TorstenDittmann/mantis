// MAT-05. Reference for the reflection from a dielectric coat over diffuse paint.
// dotnet run -c Release benchmarks/clear-coat.cs
// Integrate a white environment over the hemisphere. This is a CPU reference for shader comparisons.
#:property PublishAot=false
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.WriteLine("viewCosine,roughness,coverage,whitePaint,blackPaint");
foreach (double view in new[] { 1, .75, .5, .25 })
foreach (double roughness in new[] { .3, .5, .8 })
foreach (double coat in new[] { 0, .5, 1 })
{
    var (baseLight, reflection) = Integrate(view, roughness, coat);
    double white = baseLight + reflection;
    if (!(reflection >= 0 && reflection <= white && white <= 1.001) ||
        coat == 0 && (Math.Abs(white - 1) > 1e-10 || reflection != 0))
        throw new InvalidOperationException($"Energy check failed at {view}, {roughness}, {coat}: {white}, {reflection}");
    Console.WriteLine($"{view},{roughness},{coat},{white:F8},{reflection:F8}");
}

static (double Base, double Reflection) Integrate(double view, double roughness, double coat)
{
    // Stratify in cos(theta) and azimuth for equal solid angles. The azimuthal integrand is symmetric.
    const int rows = 1024, columns = 512;
    double alpha2 = Math.Pow(roughness, 4);
    double Mask(double cosine) => 2 * cosine / (cosine + Math.Sqrt(alpha2 + (1 - alpha2) * cosine * cosine));
    static double Fresnel(double cosine) => .04 + .96 * Math.Pow(1 - cosine, 5);
    double paint = 0, specular = 0;
    var azimuth = Enumerable.Range(0, columns).Select(i => Math.Cos(Math.PI * (i + .5) / columns)).ToArray();
    for (int row = 0; row < rows; row++)
    {
        double light = (row + .5) / rows;
        // Covered paint transmits at both interfaces. The uncovered fraction stays Lambertian.
        paint += 2 * light * (1 - coat + coat * (1 - Fresnel(view)) * (1 - Fresnel(light)));
        if (coat == 0) continue;
        double tangent = Math.Sqrt((1 - view * view) * (1 - light * light));
        double masking = Mask(view) * Mask(light);
        foreach (double cosine in azimuth)
        {
            double vh = Math.Sqrt(.5 * (1 + view * light + tangent * cosine));
            double nh = (view + light) / (2 * vh);
            double d = 1 + (alpha2 - 1) * nh * nh;
            // GGX divided by 4(N.V)(N.L), weighted by (N.L) and integrated over 2 pi.
            specular += coat * masking * Fresnel(vh) * alpha2 / (2 * view * d * d);
        }
    }
    return (paint / rows, specular / (rows * columns));
}
