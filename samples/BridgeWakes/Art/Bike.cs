using static MantisProject.Foundry.Finish;

namespace MantisProject;

// The imported model stands on +Y and looks down +Z. Bake into the stunt's axle space
// once. Keep the brake stays and lighting on the bike while the rotors turn.
internal sealed partial class Stage
{
    private Rig Bike(IReadOnlyList<ModelPrimitive> parts, string name, Model additions, Func<Finish, Mesh, Mesh>? dress = null)
    {
        var result = new List<Mesh>();
        foreach (var part in parts)
        {
            string group = part.MeshName switch
            {
                "wheel_R_fittings" or "wheel_R_mesh" => "rear",
                "wheel_F_fittings" or "wheel_F_mesh" => "front",
                "fork_mesh" or "fork_fittings" => "fork",
                "body" or "fittings" => "fairing",
                _ => ""
            };
            if (group != name || part.MaterialName == "glass") continue;
            // The imported fork carries a second pair of grips below the rider.
            // Its alloy fittings are their end caps, lever pivots and levers.
            if (part is { MeshName: "fork_fittings", MaterialName: "alloy" }) continue;
            var src = part.Mesh;
            var vertices = new Vertex[src.Vertices.Length];
            for (int j = 0; j < vertices.Length; j++)
            {
                var v = src.Vertices[j];
                Vector3 a = v.Position, n = v.Normal;
                Vector3 pos = group switch
                {
                    "rear" => V((a.Z + .7f) * Radius / .322f, (a.Y - .322f) * Radius / .322f, -a.X),
                    "front" => V((a.Z - .725f) * Radius / .3004f, (a.Y - .3f) * Radius / .3004f, -a.X),
                    _ => V((a.Z + .7f) * Wheelbase / 1.425f, a.Y - .322f + .022f * S(.34f, .68f, a.Z), -a.X)
                };
                vertices[j] = v with { Position = pos, Normal = V(n.Z, n.Y, -n.X) };
            }
            var mat = src.Material!.Value;
            var look = part.MaterialName switch
            {
                "lamp" => mat with { Emissive = V(2.8f, 7.8f, 11) },
                "red" => mat with { Emissive = V(7, .014f, .162f) },
                "amber" => mat with { Emissive = V(2.8f, .47f, .034f) },
                "screen" => mat with { Emissive = V(.028f, 1.78f, 2.3f) },
                "tint" => new(new(.016f,.032f,.051f,1), .54f,.24f),
                _ => mat with { NormalScale = .51f, Roughness = Max(.29f,mat.Roughness) }
            };
            var indices = src.Indices;
            if (part.MeshName == "fork_mesh")
            {
                // Keep the fork tubes and reservoir. Strip the low bars and
                // rubber ribs that the sprung clip-ons below replace.
                bool OldGrip(uint index)
                {
                    var p = src.Vertices[index].Position;
                    return Abs(p.X) > .181f && p.Y > .81f;
                }
                var keep = new List<uint>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    uint a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    if (OldGrip(a) || OldGrip(b) || OldGrip(c)) continue;
                    keep.Add(a); keep.Add(b); keep.Add(c);
                }
                indices = keep.ToArray();
            }
            if (part.MeshName is "wheel_R_mesh" or "wheel_F_mesh")
            {
                // Replace the smooth road tire with treaded wet rubber, retaining the brake and rim.
                var rim = new List<uint>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var v = vertices[indices[i]].Position;
                    if (v.X*v.X + v.Y*v.Y > .2245f*.2245f) continue;
                    rim.Add(indices[i]); rim.Add(indices[i+1]); rim.Add(indices[i+2]);
                }
                indices = rim.ToArray();
            }
            // The decoded front rim has a collapsed triangle. The meshes rotate as
            // rigid parts, so a face of zero area cannot open as it animates.
            var rigid = new Mesh(vertices, indices) { Maps = src.Maps, Uv1 = src.Uv1, Material = look };
            if (src.Source != null) rigid.Describe(src.Source);
            result.Add(Geometry.RemoveDegenerateTriangles(rigid));
        }
        return new(name, [.. result, .. additions.Build(maps, dress)]);
    }

    private static Vector3 Radial(float angle) => new(Cos(angle), Sin(angle), 0);
    private static Model Wheel(bool front)
    {
        var m = new Model();
        m.Ring(Tread, Dark, Vector3.Zero, .264f, .054f, front ? .067f : .102f, 160, 32);
        foreach (int k in Sides)
        {
            Vector3 P(float r, float a, float w) => r * Radial(a) + k * w * Z;
            // Only hardware with angular detail needs rotational motion vectors.
            for (int j = 0; j < 10; j++)
            {
                float a = j * Tau / 10, w = front ? .076f : .127f;
                float r = front ? .108f : .074f;
                m.Tube(Steel, Brass, P(r, a, w - .015f), P(r, a, w), .007f, 10);
                m.Tube(Alloy, Dark, P(r, a, w), P(r, a, w + .0016f), .004f, 6);
            }
        }
        return m;
    }

    private static readonly Vector3 PipeAxis = Unit(V(-1, .275f, 0));
    private static Vector3 Lip(int side) => V(-.177f, .334f, .191f * side);

    private static Model Frame()
    {
        var m = new Model();
        m.Loft(Brushed, Gun, Y, 24, (V(-.26f, .533f, 0), .025f, .102f), (V(-.04f, .483f, 0), .058f, .156f),
            (V(.38f, .381f, 0), .056f, .143f), (V(.534f, .304f, 0), .03f, .08f));
        // Underslung radiator, instrument cluster and split aero shells.
        m.Loft(Alloy, Dark, Y, 18, (V(.41f, -.116f, 0), .028f, .115f), (V(.86f, -.121f, 0), .092f, .21f),
            (V(1.116f, -.073f, 0), .033f, .146f));
        m.Loft(Lacquer, Gun, Y, 32, (V(1.162f, .703f, 0), .014f, .146f), (V(1.323f, .651f, 0), .084f, .19f),
            (V(1.562f, .544f, 0), .04f, .134f), (V(1.689f, .467f, 0), .011f, .036f));
        foreach (int k in Sides)
        {
            Vector3 A(float x, float y, float z) => V(x, y, z * k);
            m.Tube(Alloy, Gun, A(.51f, .128f, .15f), Mirror(Peg, k), .026f);
            m.Tube(Brushed, Edge, A(.412f, .058f, .16f), A(.412f, .058f, .277f), .017f, 10);
            m.Beam(Alloy, Gun, A(-.29f,.605f,.126f),A(.269f,.49f,.169f),.068f,.025f);
            m.Beam(Enamel, Fire, A(-.278f, .622f, .134f), A(.31f, .496f, .174f), .039f, .021f);
            m.Beam(Alloy, Dark, A(-.277f, .584f, .117f), A(.244f, .463f, .177f), .039f, .021f);
            m.Beam(Pink, Fire, A(-.279f, .581f, .142f), A(.186f, .474f, .191f), .008f, .007f);
            m.Beam(Pink, Fire, A(-.302f, .576f, .005f), A(-.28f, .581f, .132f), .018f, .013f);
            for (int j = 0; j < 8; j++)
                m.Beam(Alloy, Gun, A(-.216f + j*.038f, .546f - j*.009f, .138f),
                    A(-.17f + j*.038f, .521f - j*.009f, .164f), .011f, .019f);
            // Layered intakes and a blade of light under the brow.
            m.Loft(Paint, V(.66f,.035f,.021f), Y, 32,
                (A(.748f, .083f, .172f), .046f, .026f), (A(.913f, .212f, .194f), .16f, .049f),
                (A(1.22f, .377f, .171f), .156f, .072f), (A(1.511f, .478f, .127f), .041f, .042f));
            m.Beam(Alloy, Dark, A(.87f, .118f, .229f), A(1.142f, .399f, .235f), .092f, .016f);
            for (int j = 0; j < 7; j++)
            {
                float d = j*.037f;
                m.Beam(Brushed, Gun * 2, A(.828f + d, .148f + d, .247f), A(.926f + d, .118f + d, .249f), .016f, .012f);
            }
            m.Beam(Plasma, Blue, A(.83f,.02f,.232f), A(1.14f,.303f,.253f), .006f, .006f);
            m.Beam(Alloy, Dark, A(1.68f,.45f,.025f), A(1.287f,.529f,.228f), .041f, .037f);
            m.Beam(Ice, Ivory, A(1.697f,.459f,.034f), A(1.342f,.529f,.221f), .014f, .018f);
            m.Beam(Plasma, Blue, A(1.678f,.433f,.047f), A(1.386f,.487f,.219f), .006f, .013f);
            // Faceted canard roots and safety wire.
            for(int j=0;j<4;j++)
            {
                float x = .917f+.045f*j;
                m.Tube(Steel, Edge, A(x,.209f+.041f*j,.215f), A(x,.209f+.041f*j,.249f), .005f, 6);
            }
            m.Beam(Alloy, Dark, A(1.402f,.378f,.147f), A(1.203f,.373f,.336f), .02f, .056f);
            m.Beam(Enamel, Fire, A(1.204f,.367f,.333f), A(1.137f,.294f,.289f), .022f, .042f);
            // Circular exposed clutch cover with alternating dog bolts.
            var center = A(.774f,.046f,.183f);
            m.Tube(Alloy, Gun, center, center + Z * (.034f*k), .111f, 48);
            m.Ring(Brushed, Edge, center + Z * (.036f*k), .099f, .006f, .007f, 52);
            m.Ring(Plasma, Blue, center + Z * (.036f*k), .076f, .002f, .003f, 52);
            for (int j = 0; j < 10; j++)
            {
                var r = center + Radial(j*Tau/10)*.091f;
                m.Tube(Steel, Brass, r, r + Z * (k*.04f), .0052f, 6);
            }
            // Axle adjuster and the longitudinal stays keep the canisters off the wheel.
            m.Tube(Brushed, Edge, A(0,0,.082f), A(0,0,.154f), .028f, 8);
            m.Tube(Alloy, Dark, A(0,0,.151f), A(0,0,.156f), .015f, 6);
            m.Beam(Brushed, Edge, A(0,.018f,.14f), A(.45f,.117f,.156f), .031f, .02f);
            m.Beam(Alloy, Gun, A(.125f,.23f,.18f), A(.255f,.46f,.136f), .024f, .02f);
            m.Tube(Brushed, Brass, A(.537f,.021f,.162f), A(.362f,.183f,.191f), .036f, 28);
            Tailpipe(m, k);
        }
        return m;
    }

    private static void Tailpipe(Model m, int k)
    {
        var end = Lip(k);
        void Band(Finish finish, Vector3 paint, float start, float ra, float stop, float rb) =>
            m.Sleeve(finish, paint, end, PipeAxis, start, ra, stop, rb);
        Band(Brushed, Brass, -.598f,.031f, -.498f,.039f);
        Band(Brushed, Edge, -.498f,.039f, -.43f,.068f);
        Band(Brushed, V(.31f,.353f,.393f), -.43f,.068f, -.089f,.068f);
        Band(Brushed, Edge, -.089f,.068f, -.074f,.066f);
        Band(Alloy, Dark, -.074f,.066f, -.071f,.065f);
        Band(Brushed, V(.21f,.31f,.61f), -.071f,.065f, -.048f,.062f);
        Band(Brushed, V(.49f,.228f,.31f), -.048f,.062f, -.033f,.061f);
        Band(Brushed, V(.86f,.53f,.247f), -.033f,.061f, -.014f,.059f);
        Band(Brushed, Edge, -.014f,.059f, 0,.056f);
        Band(Steel, Edge, 0,.056f, .001f,.052f);
        Band(Brushed, Gun, .001f,.052f, -.007f,.05f);
        foreach (float x in new[] { -.402f, -.139f })
        {
            Band(Steel, Edge, x-.003f,.068f, x,.071f);
            Band(Brushed, Edge, x,.071f, x+.021f,.071f);
            Band(Steel, Edge, x+.021f,.071f, x+.024f,.068f);
            for (int i = 0; i < 8; i++)
            {
                float a = Tau * i / 8;
                var n = V(.265f*Cos(a), .964f*Cos(a), Sin(a));
                var center = end + (x + .01f)*PipeAxis;
                m.Tube(Alloy, Gun, center + n*.07f, center + n*.074f, .006f, 6);
                m.Tube(Steel, Edge, center + n*.074f, center + n*.075f, .003f, 6);
            }
        }
    }

    private (Rig, Rig) Exhaust(Assets assets)
    {
        Model inner = new(), jet = new();
        foreach (int k in Sides)
        {
            var end = Lip(k);
            inner.Sleeve(Furnace, Dark, end, PipeAxis, -.007f,.05f, -.066f,.046f, 0,.75f);
            inner.Sleeve(Furnace, Dark, end, PipeAxis, -.066f,.046f, -.084f,.002f, .75f,1);
            // Small center plug and the ribs of a real perforated baffle interrupt the glow.
            inner.Tube(Alloy, Dark, end - PipeAxis*.09f, end - PipeAxis*.073f, .012f, 22);
            for (int j = 0; j < 9; j++)
            {
                float a = j*Tau/9;
                var d = V(.265f*Cos(a), .964f*Cos(a), Sin(a));
                inner.Tube(Alloy, Dark, end-PipeAxis*.073f+d*.01f, end-PipeAxis*.065f+d*.047f, .0017f, 6);
            }
            jet.Sleeve(Gas, Vector3.One, end, PipeAxis, -.002f,.045f, .58f,.094f, 0,1,32);
        }
        var bore = assets.Surface("combustion").CreateMaterial(new(Vector4.One, .37f,.49f));
        var flame = assets.Surface("plume").CreateMaterial(new(Vector4.One, 0,.09f));
        return (new Rig("burner", inner.Build(maps, (finish, m) => finish == Furnace
            ? new Mesh(m.Vertices, m.Indices) { Shading = bore } : m)),
            new Rig("plume", jet.Build(maps, (_, m) => new Mesh(m.Vertices, m.Indices)
            {
                Shading = flame, Maps = new(Alpha: AlphaMode.Blend) { Transmission = 1, Thickness = .044f, Ior = 1.115f },
                Uv1 = m.Vertices.Select(v => v.UV).ToArray()
            })));
    }

    private void Heat(Ride p)
    {
        float flare = 0;
        foreach (var shift in ProjectGame.Shifts)
        {
            float dt = p.T - shift.At;
            flare += S(-.046f,.017f,dt)*(1-S(.045f,.28f,dt));
        }
        float jet = .381f + .13f*Sin(9.6f*p.Seconds) + .071f*Cos(21*p.Seconds) + flare;
        float burn = .69f + .75f*jet;
        for (int i = 0; i < 2; i++)
            lights[10+i] = LocalLight.Point(p.World(Lip(Sides[i]) + PipeAxis*.038f),
                V(.132f,.016f,.0021f) * burn, .45f);
        var color = new Vector4(burn, jet, 0, 1);
        heat.Put(p.Chassis, color);
        plume.Put(p.Chassis, color);
        heat.Draw(scene);
        plume.Draw(scene, RenderPass.Transparent);
    }

    private static Vector3 TopClamp(int side) => V(1.173f, .614f, side * .143f);

    // The clip-ons are above the fork springs. A compressed fork raises the
    // wheel relative to the rider, never the rubber grips inside the palms.
    private static Model Handlebars()
    {
        var m = new Model();
        foreach (int k in Sides)
        {
            var grip = Mirror(Grip, k);
            Vector3 Along(float z) => grip + Z * (k * z);
            var boss = TopClamp(k);
            m.Tube(Brushed, Edge, boss - .042f * Y, boss + .012f * Y, .03f, 20);
            m.Tube(Alloy, Gun, boss, Along(-.085f), .019f, 18);
            m.Tube(Alloy, Gun, Along(-.093f), Along(.08f), .015f, 18);
            m.Tube(Rubber, Dark, Along(-.07f), Along(.074f), .019f, 24);
            m.Tube(Brushed, Edge, Along(.071f), Along(.082f), .02f, 18);
            m.Tube(Rubber, Gun, Along(-.092f), Along(-.069f), .032f, 18);
            m.Tube(Brushed, Edge, Along(-.073f), Along(-.07f), .034f, 18);
            m.Tube(Rubber, Dark, Along(-.069f), Along(-.063f), .029f, 20);
            m.Oval(Enamel, Fire, Along(-.082f) + .029f * Y, V(.009f, .005f, .007f), 10);
            // The lever leaves room for a clenched hand to close behind it.
            var pivot = Along(-.091f) + .062f * X;
            var tip = Along(.068f) + .068f * X - .014f * Y;
            m.Tube(Alloy, Gun, Along(-.082f), pivot, .011f, 12);
            m.Tube(Brushed, Edge, pivot, tip, .007f, 12);
            m.Oval(Alloy, Gun, tip, new(.011f), 10);
        }
        return m;
    }

    private static Model Controls()
    {
        var m = new Model();
        foreach (int k in Sides)
        {
            // The circular bands are invariant under rotation. Anchor their
            // velocity to the hubs so a long shutter never drags cyan spokes
            // through the brake discs.
            foreach (bool isFront in new[]{false,true})
            {
                var hubOffset = isFront ? X*Wheelbase : Vector3.Zero;
                float z = isFront ? .065f : .092f;
                m.Ring(Alloy, Gun, hubOffset+k*Z*z, .213f, .011f, .006f, 128);
                m.Ring(Plasma, Blue, hubOffset+k*Z*(z+.0068f), .214f, .0033f, .0021f, 128);
                m.Ring(Brushed, Edge, hubOffset+k*Z*(z-.002f), .203f, .003f, .004f, 96);
            }
            var hub = V(Wheelbase, 0, k*.096f);
            var joint = TopClamp(k);
            m.Tube(Steel, Brass, hub + V(-.081f,.181f,0), joint, .023f, 22);
            m.Tube(Brushed, Edge, hub, hub + V(-.086f,.193f,0), .022f, 18);
            m.Tube(Rubber, Dark, joint+Z*(.081f*k), hub+V(-.129f,.094f,0), .006f);
            m.Oval(Enamel, Fire, hub + V(-.129f,.075f,0), V(.046f,.061f,.028f));
        }
        return m;
    }
}
