using Mantis.Game;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    float engineRpm = 1050, load, scrub;
    int ventCooldown;

    void ResetAudio()
    {
        engineRpm = 1050;
        load = scrub = 0;
        ventCooldown = 0;
    }

    // Keep the envelopes on the fixed-step clock. The audio host can ask for
    // the same mix more than once, or skip draws, without winding up the engine.
    void UpdateAudio(PlayerCommand input)
    {
        float pedal = countdown < 0 ? 0 : countdown > 0 ? (float)input.MoveY : car.Pedal;
        float demand = car.Done || pedal < 0 && car.Speed >= 0 ? 0 : Clamp01(Abs(pedal));
        float speed = Abs(car.Speed);
        bool shifting = car.Shift > 0;
        bool changed = last.Gear > 0 && last.Gear != car.Gear && !last.Done;
        if (changed) Emit(new("shift", car.Gear > last.Gear ? "up" : "down"));
        if (ventCooldown > 0) ventCooldown--;
        if (car.Spec.Sound.Vent > 0 && ventCooldown == 0 && load > .57f && engineRpm > 4100 &&
            (demand < .26f || changed && car.Gear > last.Gear))
        {
            Emit(new("vent", "engine"));
            ventCooldown = 43;
        }
        load += ((shifting ? .13f : demand) - load) * (shifting ? .59f : .28f);
        float wheelRpm = Abs(car.Rpm);
        // Free revs at the lights and a little clutch slip during launch.
        float clutch = countdown > 0 ? 1 : Clamp01(1 - speed / 9);
        float target = Max(wheelRpm, 1050 + 2450 * load * clutch);
        if (car.Done || countdown < 0) target = 1050;
        if (countdown == 0 && car.Grounded < 2 && !car.Done) target += 1050 * load;
        engineRpm += (Math.Clamp(target, 980, 7900) - engineRpm) * (shifting ? .37f : .18f);
        float slip = Clamp01(Max((car.Skid - .093f) * 3.3f, car.EBrake * .87f));
        float sliding = car.Grounded >= 2 ? slip * Clamp01((speed - 3) / 7) : 0;
        scrub += (sliding - scrub) * (sliding > scrub ? .28f : .095f);
    }

    static float Clamp01(float n) => Math.Clamp(n, 0, 1);
    SoundClip Sample(string id) => (library ??= Assets.Load(typeof(ProjectGame).Assembly)).Sound(id);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        bool inside = car.Camera == 5;
        return item.Kind switch
        {
            "shift" => new(Sample("shift"), Volume: inside ? .38f : .27f, Pitch: item.ObjectId == "up" ? 1.18f : .94f),
            "vent" => new(Sample("turbo"), Volume: car.Spec.Sound.Vent, Pitch: car.Spec.Sound.VentPitch),
            "impact" => new(Sample("hit"), Volume: .27f + .53f * Clamp01(car.Impact), Pitch: 1.12f - .35f * Clamp01(car.Impact)),
            "cone" => new(Sample("hit"), Volume: .24f, Pitch: 1.84f),
            "select" => new(Sample("shift"), Volume: .084f, Pitch: item.ObjectId == "tab" ? 2.22f : 1.64f),
            "ready" => new(Sample("shift"), Volume: .135f, Pitch: 2.35f),
            "go" => new(Sample("shift"), Volume: .33f, Pitch: .89f),
            "recovery" => new(Sample("shift"), Volume: .53f, Pitch: .74f),
            "finished" => new(Sample("turbo"), Volume: .5f, Pitch: .76f),
            _ => null
        };
    }

    public override void Loops(AudioLoops loops)
    {
        if (car.Done || optionsOpen && countdown >= 0) return;
        float v = Abs(car.Speed);
        float rpm = engineRpm;
        bool inside = car.Camera == 5;
        var engine = car.Spec.Sound;
        // The exhaust has a strong first order at 58 Hz. The high-load
        // sample has its firing order at 192 Hz. Match them through the
        // overlap, letting off the throttle take the bite out of the intake.
        float moving = Clamp01((rpm - 1250) / 1150);
        float upper = Clamp01((rpm - 2520) / 2090);
        float loud = countdown < 0 ? .49f : .86f + .14f * load;
        float idle = Sqrt(1 - moving) * (.49f + .17f * load) * loud;
        float exhaust = Sqrt(moving) * (1 - upper * engine.ExhaustFade) * (.36f + .43f * load) * loud;
        float intake = Sqrt(upper) * (.38f + .57f * load) * loud;
        // Stable keys keep each sample cursor running across load changes.
        if (idle > 0) loops.Add("idle", new(Sample("idle"), Volume: idle, Pitch: (.84f + (rpm - 1050) / 2110) * engine.Pitch));
        if (exhaust > 0) loops.Add("exhaust", new(Sample("low"), Volume: exhaust, Pitch: Max(.53f, rpm / 3490) * engine.Pitch));
        if (intake > 0) loops.Add("intake", new(Sample("high"), Volume: intake * (inside ? .73f : 1), Pitch: rpm / 5760 * engine.Pitch)
            { LowPass = inside ? 3100 : 0 });
        float speed = Clamp01(v / 36), rolling = Clamp01(v * .31f);
        float ground = car.Grounded >= 2 ? rolling : 0;
        if (ground > 0)
        {
            float texture = car.Stage switch { 1 => .43f, 2 => .64f, _ => 1 };
            float crunch = (.27f + speed * .34f + .24f * scrub + (car.Loose ? .14f : 0)) * texture;
            loops.Add("tyres", new(Sample("road"), Volume: crunch * ground * (inside ? .76f : 1),
                Pitch: (.69f + speed * .76f) * (car.Stage == 1 ? 1.12f : 1)) { LowPass = car.Stage == 1 ? 2550 : 0 });
        }
        if (scrub > .005f)
            loops.Add("scrub", new(Sample("slip"), Volume: scrub * (car.Stage == 1 ? .42f : .34f),
                Pitch: .62f + speed * .28f + scrub * .14f) { LowPass = inside ? 2400 : 3900 });
        if (car.Stage == 2 && !inGarage)
            loops.Add("rain", new(Sample("rain"), Volume: (inside ? .56f : .36f) + speed * .21f,
                Pitch: .96f + speed * .22f, Group: AudioGroup.Ambience));
    }
}
