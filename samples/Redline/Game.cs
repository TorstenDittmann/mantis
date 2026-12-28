using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    const int Start = 180, Length = 1800;
    public override string Title => "Redline Rally";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.redline";
    public override bool IsComplete => car.Done;
    Replay<PlayerCommand>? demo;
    public override Replay<PlayerCommand> CommandReplay => demo ??= Demo();
    Car car = new(), last = new();
    static readonly string[] Names = ["TIMBER PASS", "FROST LAKE", "COPPER RIDGE"];
    public GameProfile Profile { get; } = new("mantis-redline", 1);
    string RecordKey => Names[car.Stage] + (car.Coupe ? " GT" : "");
    int Best => Profile.Current?.Data[RecordKey]?.GetValue<int>() ?? 0;
    int countdown = -1, chosen;
    float Road(float s) => car.Road(s);
    float Slope(float s) => car.Slope(s);
    static float Height(float s) => 4 * Sin(s / 76) + 1.3f * Sin(s / 29);
    float Bend(float s) => car.Bend(s);

    partial struct Car
    {
        public int Assist;
        public float BrakePressure;
        public Vector4 Toe, WheelSpin;
        Vector4 treadSpeed;
        public int Stage;
        public Structure? Cage;
        public bool Tumbling, Inverted;
        public int Rolls, Landings;
        // FL, FR, RL, RR. Vertical coordinates are absolute world metres.
        public Vector4 Hubs, Compression, Loads;
        public float BodyY, HeaveRate, RollRate, PitchRate, Impact;
        public int Crashes, ContactDelay, Grounded;
        public bool Settled;
        public Vector4 Dents, TireSlip;
        public Vector3 ContactPoint;
        public float Pedal, EBrake, Skid, Soiling;
        public readonly float Road(float s) => Stage switch
        {
            1 => -28 * Sin(s / 73) + 9 * Sin(s / 26) - 1.8f * Sin(s / 16),
            2 => 16 * Sin(s / 38) - 7 * Sin(s / 18) + 2.8f * Sin(s / 12),
            _ => 22 * Sin(s / 59) - 10 * Sin(s / 27) + 3 * Sin(s / 14)
        };
        public readonly float Slope(float s) => Road(s + .5f) - Road(s - .5f);
        public readonly float Bend(float s) => Atan(Slope(s + 10)) - Atan(Slope(s - 10));
        public float X, S, Speed, Heading, Course, Steer;
        public int Clock, Penalty, Hits, Split, SplitAt;
        public bool Slide, Brake, Coupe;
        public int Camera, ReverseDelay, Shift, Damage;
        public float Lateral, YawRate, Roll, Pitch, WheelAngle, Rpm, Accel, SideForce;
        public int Gear;
        public readonly bool Done => S >= Length;
        public readonly float Offset => X - Road(S);
        public readonly bool Loose => Abs(Offset) > 4.1f;

        public void Drive(PlayerCommand input)
        {
            if (Done) return;
            Clock++;
            if (!Settled) Settle();
            Impact *= .84f;
            if (ContactDelay > 0) ContactDelay--;
            Slide = input.Held.HasFlag(PlayerButtons.Jump);
            float gas = (float)input.MoveY, v = Abs(Speed);
            float service = Max(0, -(float)input.Lean);
            BrakePressure += Math.Clamp(service - BrakePressure, -.17f, .125f);
            ReverseDelay = (gas < 0 || gas == 0 && service > .2f) && Speed < .25f ? ReverseDelay + 1 : 0;
            bool reversing = ReverseDelay > 18;
            if (reversing && gas == 0) gas = -service;
            bool braking = gas * Speed < 0;
            Brake = Slide || braking || !reversing && BrakePressure > 0;
            float request = (float)input.MoveX;
            float rate = request * Steer < 0 || Abs(request) < Abs(Steer) ? .14f : .096f / (1 + .018f * v);
            Steer += Math.Clamp(request - Steer, -rate, rate);
            Pedal += Math.Clamp(gas - Pedal, -.23f, .118f);
            EBrake += Math.Clamp((Slide ? 1 : 0) - EBrake, -.09f, .19f);
            gas = Pedal;
            float lockAngle = .55f / (1 + .0046f * v * v);
            float catchSlide = Math.Clamp(Lateral / Max(4, v), -.33f, .33f);
            float assist = Assist switch { 1 => .13f, 2 => 0, _ => .26f };
            WheelAngle = Steer * lockAngle + assist * catchSlide * Math.Clamp(v / 8, 0, 1) * (1 - EBrake);
            if (Gear < 1) Gear = 1;
            // Ratios include the final drive. Wheel radius is 0.36 m.
            ReadOnlySpan<float> ratios = [0, 17.2f, 12.8f, 9.7f, 7.6f, 6.1f, 5];
            Rpm = Max(1050, v * 26.53f * ratios[Gear]);
            if (Shift > 0) Shift--;
            else if (Rpm > 7350 && Gear < 6) { Gear++; Shift = 8; }
            else if (Rpm < 4250 && Gear > 1) { Gear--; Shift = 5; }
            float power = (Coupe ? Min(7.1f, 195 / Max(v, 1)) : Min(7.9f, 174 / Max(v, 1))) * (Shift > 0 ? .18f : 1) * (1 - Damage * .005f);
            float drive = gas >= 0 ? gas * (Speed < 0 ? 10 : power) : reversing ? Max(-4, -7 - Speed) : -11 * Min(1, Speed * 6);
            // LT and Q operate the service brake separately from engine torque.
            // Don't add it a second time to a signed stick or keyboard brake.
            float pedalBrake = reversing || gas < 0 ? 0 : 11 * BrakePressure;
            float bias = braking && !Slide ? .64f : Coupe ? .41f : .51f;
            float mu = (Stage == 1 ? .67f : Stage == 2 ? .92f : 1.02f);
            float grade = (Height(S + .5f) - Height(S - .5f)) * Cos(Heading);
            float old = S;
            // Four tire contacts, forces per unit mass. Slip and load transfer are
            // resolved at 180 Hz to keep the tyre response stable near standstill.
            const float dt = 1f / 180;
            float frontResponse = 1 - Exp(-dt * Max(v, 8) / .29f);
            float rearResponse = 1 - Exp(-dt * Max(v, 8) / .34f);
            float steerSin = Sin(WheelAngle), steerCos = Cos(WheelAngle);
            for (int sub = 0; sub < 3; sub++)
            {
                Cage?.Advance(dt);
                if (Tumbling)
                {
                    treadSpeed *= 1 - dt * (.65f + BrakePressure * 10);
                    WheelSpin += treadSpeed * (dt / .36f);
                    Tumble(dt);
                    continue;
                }
                float sn = Sin(Heading), cs = Cos(Heading), offset = Offset, slope = Slope(S);
                Springs(dt, SideForce, sn, cs);
                float front = 0, rear = 0, longitudinal = 0, yaw = 0;
                float peak = 0;
                float steering = WheelAngle * Math.Clamp(Speed / 3, -1, 1);
                for (int i = 0; i < 4; i++)
                {
                    bool nose = i < 2;
                    float side = (i % 2 == 0 ? -1 : 1) * TrackHalf;
                    float arm = nose ? 1.16f : -1.36f;
                    float load = Math.Clamp(Loads[i], 0, .48f);
                    float edge = Abs(offset + side * cs + arm * sn - slope * (arm * cs - side * sn));
                    float shoulder = Math.Clamp((edge - 3.85f) * 1.8f, 0, 1);
                    float grip = 9.81f * mu * (1 - .44f * shoulder) * load * (1.09f - .36f * load);
                    float angle = Atan2(Lateral + arm * YawRate, Max(Abs(Speed - side * YawRate), 3)) - (nose ? steering : 0)
                        - Toe[i] * Math.Clamp(Speed / 3, -1, 1);
                    // Relaxation length determines how quickly a tire builds side force.
                    float response = nose ? frontResponse : rearResponse;
                    TireSlip = TireSlip.WithElement(i, float.Lerp(TireSlip[i], angle, response));
                    angle = TireSlip[i];
                    float want = drive * (nose ? bias : 1 - bias) * .5f;
                    if (!nose) want = want * (1 - EBrake) - EBrake * 4.5f * Math.Clamp(Speed, -1, 1);
                    want -= pedalBrake * (nose ? .32f : .18f) * Math.Clamp(Speed * 6, -1, 1);
                    float fx = Math.Clamp(want, -grip * .96f, grip * .9f);
                    float locked = RotateTyre(i, dt, want, fx, grip, response);
                    // Preserve some cornering grip under full throttle on loose surfaces.
                    if (!Brake && fx > 0) fx *= 1 - .23f * Math.Clamp(Abs(angle) * 4, 0, 1);
                    float fraction = fx / Max(.001f, grip);
                    float reserve = Sqrt(1 - fraction * fraction);
                    float slip = Abs(angle);
                    float falloff = 1 - .18f * Math.Clamp((slip - .17f) * 2.6f, 0, 1);
                    float fy = -grip * reserve * Tanh(angle * (nose ? 12 : 14)) * falloff;
                    if (nose)
                    {
                        (fx, fy) = (fx * steerCos - fy * steerSin, fy * steerCos + fx * steerSin);
                        front += fy;
                    }
                    else rear += fy * (1 - .46f * locked);
                    longitudinal += fx;
                    yaw -= side * fx;
                    peak = Max(peak, slip);
                }
                Skid = peak;
                float resistance = (.28f + .0026f * v * v + (Abs(offset) > 4.1f ? .24f * v : 0) + (Abs(gas) < .05f ? .64f : 0)) * Math.Clamp(Speed * 4, -1, 1);
                SideForce = front + rear;
                Accel = longitudinal - resistance - 9.81f * grade;
                Speed += (Accel + YawRate * Lateral) * dt;
                if (gas <= 0 && ReverseDelay <= 18 && Speed < 0 && v < .3f) Speed = 0;
                Lateral += (front + rear - Speed * YawRate) * dt;
                YawRate += ((1.16f * front - 1.36f * rear + yaw) / 1.42f - YawRate * (v < 3 ? 5 : 1.32f)) * dt;
                Heading += YawRate * dt;
                X += (Sin(Heading) * Speed + Cos(Heading) * Lateral) * dt;
                S = Math.Clamp(S + (Cos(Heading) * Speed - Sin(Heading) * Lateral) * dt, -4, Length);
                Collide();
            }
            if (Cage != null)
            {
                Dents = Vector4.Max(Dents, Cage.Crush());
                Toe = Cage.Alignment();
            }
            Course = Heading + Atan2(Lateral, Max(v, 2));
            if (S <= -4 && Speed < 0) Speed = 0;
            if (input.Pressed.HasFlag(PlayerButtons.Reload))
            {
                Hits++;
                Penalty += 180;
                X = Road(S);
                Course = Heading = Atan(Slope(S));
                Speed = Max(0, Speed * .18f);
                Lateral = YawRate = Steer = SideForce = Accel = Pedal = EBrake = BrakePressure = 0;
                treadSpeed = new(Speed);
                TireSlip = default;
                Inverted = Tumbling = false;
                Settle();
            }
            if ((int)(old / 600) != (int)(S / 600))
            {
                Split = Clock + Penalty;
                SplitAt = Clock;
            }
        }
    }

    // Produce ordinary scheduled controls so verification exercises the live driving path.
    internal static Replay<PlayerCommand> Demo(int stage = 0, bool coupe = false)
    {
        Car test = new() { Stage = stage, Coupe = coupe };
        List<ScheduledInput<PlayerCommand>> tape = [new(1, new(stage == 1 ? 1 : stage == 2 ? -1 : 0, 1, Pressed: coupe ? PlayerButtons.Vault : 0))];
        while (!test.Done && test.Clock < 12000)
        {
            float ahead = 6 + test.Speed * .44f;
            float aim = Atan((test.Road(test.S + ahead) - test.X) / ahead);
            float target = 34;
            for (int i = 0; i < 95; i += 4)
            {
                float curvature = Abs(test.Bend(test.S + i)) / 20;
                target = Min(target, Sqrt((stage == 1 ? 2.85f : stage == 2 ? 4.4f : 6f) / Max(.002f, curvature) + Max(0, i - 9) * 8));
            }
            float control = (aim - test.Heading - .05f * test.YawRate) * (.86f + .004f * test.Speed * test.Speed);
            PlayerCommand command = new(Math.Clamp(control, -1, 1), Math.Clamp((target - test.Speed) * .72f, -1, 1));
            tape.Add(new(Start + test.Clock + 1, command));
            test.Drive(command);
        }
        return new([.. tape]);
    }

    protected override void OnReset()
    {
        car = last = default;
        countdown = -1;
        chosen = 0; cameraChosen = false; cameraChanged = -300;
        selecting = false;
        _detail = Detail.High;
        blur = true;
        preferenceAt = -300;
        SetMarkers();
    }
    bool selecting;
    int cameraChanged = -300;
    bool cameraChosen;
    protected override void OnCommand(PlayerCommand input)
    {
        last = car;
        if (input.Pressed.HasFlag(PlayerButtons.Use))
        {
            var options = (_detail, blur, car.Assist);
            OnReset();
            (_detail, blur, car.Assist) = options;
            return;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Inventory))
        {
            _detail = (Detail)(((int)_detail + 1) % 4);
            preferenceAt = Tick;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Aim)) { blur = !blur; preferenceAt = Tick; }
        if (input.Pressed.HasFlag(PlayerButtons.Prone)) { car.Assist = (car.Assist + 1) % 3; preferenceAt = Tick; }
        if (input.Pressed.HasFlag(PlayerButtons.Crouch)) { car.Camera = car.Camera == 5 ? 0 : 5; cameraChanged = Tick; cameraChosen = true; }
        if (input.Pressed.HasFlag(PlayerButtons.Interact)) { car.Camera = (car.Camera + 1) % 7; cameraChanged = Tick; cameraChosen = true; }
        if (countdown < 0)
        {
            if (input.Pressed.HasFlag(PlayerButtons.Vault)) car.Coupe = !car.Coupe;
            if (!selecting && Abs((float)input.MoveX) > .55f)
                chosen = (chosen + (input.MoveX > 0 ? 1 : 2)) % 3;
            selecting = Abs((float)input.MoveX) > .4f;
            car.Stage = chosen;
            if (markerStage != chosen) SetMarkers();
            if (input.MoveY > 0) countdown = Start;
        }
        if (countdown > 0)
        {
            if (countdown % 60 == 0) Emit(new("ready", "start"));
            if (--countdown == 0) Emit(new("go", "start"));
        }
        else if (countdown == 0)
        {
            car.Drive(input);
            if (!last.Done && car.Grounded > 0)
            {
                float distance = Abs(car.Speed) / 60;
                float spray = 1 + Min(1.5f, car.Skid * 3) + (car.Loose ? 2 : 0);
                car.Soiling = Min(1, car.Soiling + distance * spray * (car.Stage == 2 ? .00093f : .00052f));
            }
            TracksideTick();
            if (car.Crashes != last.Crashes) { initialHit = car.Impact; Emit(new("impact", "car")); }
            if (car.Hits != last.Hits) Emit(new("recovery", "car"));
            if (car.Done && !last.Done)
            {
                Emit(new("finished", "car"));
                if (Profile.Enabled && (Best == 0 || car.Split < Best))
                {
                    var data = Profile.Current?.Data.DeepClone().AsObject() ?? new JsonObject();
                    data[RecordKey] = car.Split;
                    Profile.Save(data);
                }
            }
        }
    }

    public override JsonObject State => new() { ["vehicle"] = VehicleState };
    public JsonObject VehicleState => new()
    {
        ["stage"] = car.Stage,
        ["car"] = car.Coupe ? "Kestrel GT" : "Lynx RS",
        ["countdown"] = countdown,
        ["station"] = car.S,
        ["speed"] = car.Speed,
        ["offset"] = car.Offset,
        ["heading"] = car.Heading,
        ["camera"] = car.Camera,
        ["cones"] = knocked,
        ["impacts"] = car.Crashes,
        ["rollovers"] = car.Rolls,
        ["tumbling"] = car.Tumbling,
        ["landings"] = car.Landings,
        ["yieldedBeams"] = car.Cage?.Yielded ?? 0,
        ["peakFlex"] = car.Cage?.Peak ?? 0,
        ["crush"] = new JsonArray(car.Dents.X, car.Dents.Y, car.Dents.Z, car.Dents.W),
        ["assist"] = car.Assist,
        ["brakePressure"] = car.BrakePressure,
        ["toe"] = new JsonArray(car.Toe.X, car.Toe.Y, car.Toe.Z, car.Toe.W),
        ["wheelSpin"] = new JsonArray(car.WheelSpin.X, car.WheelSpin.Y, car.WheelSpin.Z, car.WheelSpin.W),
        ["slip"] = car.Skid,
        ["grounded"] = car.Grounded,
        ["bodyY"] = car.BodyY,
        ["roll"] = car.Roll,
        ["pitch"] = car.Pitch,
        ["compression"] = new JsonArray(car.Compression.X, car.Compression.Y, car.Compression.Z, car.Compression.W),
        ["damage"] = car.Damage,
        ["soiling"] = car.Soiling,
        ["rpm"] = car.Rpm,
        ["timeTicks"] = car.Clock + car.Penalty,
        ["recoveries"] = car.Hits,
        ["finished"] = car.Done
    };

    public override Rumble? RumbleFor(GameEvent item) => item.Kind == "impact" ? new Rumble(.85f, .5f, 180) : null;

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "ready" => SoundClip.Hum(110, 440),
        "go" => SoundClip.Hum(320, 880),
        "cone" => SoundClip.Sweep(155, 286, 81, .45f, .29f),
        "impact" => SoundClip.Sweep(430, 174, 32, .91f, .88f),
        "recovery" => SoundClip.Sweep(370, 115, 38, .72f, .58f),
        _ => null
    };
    static readonly SoundClip Motor = Engine(),
        Stones = SoundClip.Hum(750, 155, noise: .95f, volume: .26f);
    static SoundClip Engine()
    {
        float[] samples = new float[SoundClip.SampleRate];
        for (int i = 0; i < samples.Length; i++)
        {
            float phase = Tau * i / samples.Length;
            float pulse = Sin(phase * 49) * .45f + Sin(phase * 98) * .74f + Sin(phase * 196) * .34f;
            samples[i] = .28f * Tanh(1.8f * pulse + .16f * Sin(phase * 294) + .14f * Sin(phase * 441));
        }
        return new(samples);
    }
    public override void Loops(AudioLoops loops)
    {
        loops.Add("motor", new(Motor, Pitch: car.Done ? .65f : Math.Clamp(car.Rpm / (car.Coupe ? 3600 : 2940), .45f, 3.3f)));
        if (!car.Done) loops.Add("gravel", new(Stones, Volume: Min(1, Abs(car.Speed) / 50 + (car.Slide || car.Loose || car.Skid > .22f ? .35f : 0))));
    }
}
