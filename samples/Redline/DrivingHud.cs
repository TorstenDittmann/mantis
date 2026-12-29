using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    void DrivingHud()
    {
        float w = hud.Width, h = hud.Height, mid = w * .5f;
        bool cabin = car.Camera == 5;
        var shade = Ink with { W = .83f };
        float progress = Math.Clamp(car.S / Length, 0, 1);
        if (!compactHud)
        {
            Box(13, 12, 115, 39, shade);
            Box(13, 12, 2, 39, Vermilion);
            Small($"SS 0{car.Stage + 1}   /   {Names[car.Stage]}", 21, 15, 7.2f, Paper);
            TitleText(Time(car.Clock + car.Penalty), 21, 23, 18, Paper);
            hud.Meter(new(13, 51, 115, 2), progress, Muted with { W = .58f }, Signal);
            for (int i = 1; i < 3; i++) Box(13 + 115f * GateAt(car.Stage, i) / Length, 50, 1, 4, White);
            if (car.Penalty > 0 || car.Damage > 0)
            {
                Box(13, 57, 115, 15, shade);
                if (car.Penalty > 0) Label($"+{car.Penalty / 60} S", 20, 59, 8, Gold);
                if (car.Damage > 0) Label($"DAMAGE  {car.Damage}%", 122, 59, 8, White, TextAlign.Right);
            }
            if (!cabin)
            {
                float x = w - 130, y = h - 62;
                Box(x, y, 115, 47, Ink);
                Box(x + 80, y, 35, 47, car.Rpm > 7000 ? Vermilion : Gold);
                TitleText($"{Abs(car.Speed) * 3.6f:0}", x + 47, y - 1, 25, Paper, TextAlign.Right);
                Small("KM/H", x + 51, y + 19, 7.5f, Muted);
                TitleText(car.Speed < -.1f ? "R" : car.Gear < 1 ? "N" : $"{car.Gear}", x + 97, y + 6, 26, Ink, TextAlign.Center);
                for (int i = 0; i < 16; i++)
                    Box(x + 6 + i * 4.3f, y + 36, 3.3f, 5, car.Rpm > i * 500 ? i < 13 ? Gold : Vermilion : Rule);
            }
        }
        if (car.ContactDelay > 0)
        {
            float a = car.ContactDelay / 18f;
            Box(0, 0, w, 3, Vermilion with { W = a });
            Box(0, h - 3, w, 3, Vermilion with { W = a });
        }
        bool hot = Target(w - 109, 12, 23, 23, "Pause");
        if (hot || !compactHud)
        {
            Box(w - 109, 12, 23, 23, hot ? Gold : shade);
            Box(w - 102, 18, 3, 11, hot ? Ink : White);
            Box(w - 96, 18, 3, 11, hot ? Ink : White);
        }

        if (countdown > 0)
        {
            int light = Math.Clamp(2 - (countdown - 1) / (car.Casual ? QuickStart / 3 : 60), 0, 2);
            float y = cabin ? h * .285f : h * .23f;
            Box(mid - 82, y, 164, 56, Ink);
            Small(car.Casual ? "CASUAL   /   READY" : "SIMULATION   /   READY", mid, y + 3, 8, Paper, TextAlign.Center);
            for (int n = 0; n < 3; n++)
            {
                var center = new Vector2(mid + 27 * (n - 1), y + 25);
                hud.Ring(center, 4.5f, 9, n <= light ? Vermilion : new(.19f, .24f, .26f, 1));
                hud.Ring(center, 9.7f, .6f, Rule);
            }
            Small(Key("HOLD W TO ACCELERATE", "HOLD RT TO ACCELERATE"), mid, y + 39, 8.5f, Paper, TextAlign.Center);
        }
        else
        {
            if (!compactHud && (drift >= 3 || showDrift > 0))
            {
                Box(w - 112, 48, 99, 20, shade);
                Label(drift >= 3 ? $"SLIDE   {drift:0} M" : $"CLEAN   {lastDrift:0} M", w - 62, 51, 10, Gold, TextAlign.Center);
            }
            string? prompt = car.Inverted ? Key("ROLLOVER    /    R TO RECOVER", "ROLLOVER    /    X TO RECOVER") :
                car.Clock < 48 ? "GO" : car.Loose ? "LOOSE SHOULDER" :
                car.Clock - car.SplitAt < 140 && car.Split > 0 ? $"SPLIT    {Time(car.Split)}" : null;
            if (prompt != null)
            {
                bool go = prompt == "GO";
                float half = go ? 25 : 90;
                Box(mid - half, 52, 2 * half, 20, go ? Mint : Ink);
                Label(prompt, mid, 54, 11, go ? Ink : Gold, TextAlign.Center);
            }
            PaceNote(mid);
            if (!compactHud) RoadBook(h, cabin);
        }
        if (Tick - preferenceAt < 108 || Tick - cameraChanged < 90)
        {
            string hint = cameraChanged > preferenceAt ? Cameras[car.Camera] :
                $"{QualityNames[(int)_detail]}     /     BLUR  {(blur && _detail != Detail.Low ? "ON" : "OFF")}     /     ASSIST  {AssistNames[car.Assist]}";
            float half = cameraChanged > preferenceAt ? 48 : 133;
            Box(mid - half, h - 35, 2 * half, 20, Ink);
            Label(hint, mid, h - 32, 10, White, TextAlign.Center);
        }
    }

    void RoadBook(float h, bool cabin)
    {
        float y = h - 44, scale = cabin ? .29f : .48f;
        bool mountain = car.Stage >= 3;
        // Rotate the world around the current tangent. On the long routes the
        // car's heading and lateral offset are already relative to this frame.
        var here = mountain ? Traverse(car.Stage, car.S) : default;
        var (east, north) = SinCos(here.W);
        Vector2 Map(float s)
        {
            if (!mountain) return new(52 + (Road(s) - car.X) * scale, y - (s - car.S) * scale);
            var delta = Traverse(car.Stage, s) - here;
            return new(52 + (delta.X * north + delta.Y * east - car.X) * scale,
                y + (delta.Y * north - delta.X * east) * scale);
        }
        Span<Vector2> path = stackalloc Vector2[46];
        int n = 0;
        for (int i = -5; i <= 40; i++)
        {
            float station = Min(Length, car.S + i * 4);
            path[n++] = Map(station);
            if (station >= Length) break;
        }
        if (mountain) hud.PushClip(new(5, h - 130, 103, 106));
        hud.Polyline(path[..n], 4.5f, Ink);
        hud.Polyline(path[..n], 2, White);
        if (mountain) hud.PopClip();
        var (sin, cos) = SinCos(car.Heading);
        Vector2 center = new(52, y), direction = new(sin, -cos), right = new(cos, sin);
        hud.Ring(center, 3.8f, 7.6f, Ink);
        hud.Polygon([center + direction * 6, center - direction * 4 + right * 4,
            center - direction * 2, center - direction * 4 - right * 4], Gold);
        Box(18, h - 24, 68, 14, Ink);
        Label(Kilometres(Max(0, DisplayDistance(car.Stage) - car.S)), 52, h - 23, 9, White, TextAlign.Center);
    }

    void PaceNote(float x)
    {
        int d = 0;
        while (d < 130 && Abs(Bend(car.S + d)) < .23f) d += 5;
        bool finish = Length - car.S < d + 12, straight = d >= 130 && !finish;
        float turn = Bend(car.S + d);
        int degree = Math.Clamp(7 - (int)(Abs(Bend(car.S + d + 10)) * 9), 2, 6);
        Vector4 accent = finish ? White : straight || degree >= 5 ? Mint : degree >= 3 ? Gold : Vermilion;
        float distance = finish ? Length - car.S : d;
        Slash(x - 45, 12, 90, 35, 6, Ink);
        Slash(x - 45, 12, 7, 35, 6, accent);
        if (finish) Flag(x - 32, 22, 4);
        else
        {
            float side = turn > 0 ? 1 : -1;
            Vector2 start = new(x - 22 - (straight ? 0 : side * 4), 40);
            float angle = straight ? 0 : side * (7 - degree) * .29f;
            Vector2 axis = new(Sin(angle), -Cos(angle)), across = new(-axis.Y, axis.X);
            Vector2 elbow = start - new Vector2(0, 11), tip = elbow + axis * 11;
            hud.Polyline([start, elbow, tip], 2.7f, accent);
            hud.Polyline([tip - axis * 6 + across * 5, tip, tip - axis * 6 - across * 5], 2.7f, accent);
        }
        string note = finish ? "FINISH" : straight ? "FLAT" : $"{(turn > 0 ? "RIGHT" : "LEFT")} {degree}";
        TitleText(note, x + 12, 13, 13, Paper, TextAlign.Center);
        Small(distance <= 3 ? "NOW" : $"{(int)distance} M", x + 12, 31, 9, accent, TextAlign.Center);
    }

    void Results()
    {
        float x = 30, y = hud.Height * .5f - 136;
        int total = car.Clock + car.Penalty;
        bool record = Profile.Enabled && (previousBest == 0 || total < previousBest);
        Box(0, 0, hud.Width, hud.Height, Night with { W = .52f });
        hud.Image(new(0, 0, 520, hud.Height), Shade);
        Edition(x, y, $"SS 0{car.Stage + 1}", Names[car.Stage]);
        TitleText(record ? "PERSONAL BEST" : "STAGE COMPLETE", x - 1, y + 18, 31, Paper);
        TitleText(Time(total), x - 1, y + 61, 42, record ? Mint : Paper);
        Small(car.Spec.Name.ToUpperInvariant() + (car.Casual ? "    /    CASUAL" : "    /    SIMULATION"),
            x, y + 124, 8.5f, Paper);
        if (previousBest > 0)
            Small($"{(total < previousBest ? "-" : "+")}{Time(Math.Abs(total - previousBest))}    VS BEST",
                x + 266, y + 124, 8, record ? Mint : Muted, TextAlign.Right);
        Box(x, y + 147, 266, .6f, Rule);
        void Stat(int column, int row, string name, string result)
        {
            float left = x + column * 92, top = y + 159 + row * 42;
            Small(name, left, top, 7.5f, Muted);
            TitleText(result, left, top + 9, 15, Paper);
        }
        Stat(0, 0, "SECTOR 1", Time(firstSplit));
        Stat(1, 0, "SECTOR 2", Time(secondSplit - firstSplit));
        Stat(2, 0, "SECTOR 3", Time(total - secondSplit));
        Stat(0, 1, "PENALTIES", $"+{car.Penalty / 60} S");
        Stat(1, 1, "IMPACTS", $"{car.Crashes}");
        Stat(2, 1, "BEST SLIDE", $"{bestDrift:0} M");
        if (!OperatingSystem.IsBrowser()) Link(x, y + 242, 132, "Use", Key("X", "DOWN"), "STAGE MENU");
    }
}
