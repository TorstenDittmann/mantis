using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    const int Start = 180, QuickStart = 72;
    public override string Title => "Redline Rally";
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool CanPause => countdown >= 0 && !car.Done && !optionsOpen;
    public override string BindingId => "mantis.redline";
    public override bool IsComplete => car.Done;
    Replay<PlayerCommand>? demo;
    public override Replay<PlayerCommand> CommandReplay => demo ??= Demo();
    Car car = new() { Casual = true }, last = new() { Casual = true };
    static readonly string[] Names = ["TIMBER PASS", "CORSA ALTA", "COPPER RIDGE", "SOUTH TRAVERSE", "EAST DIVIDE", "WEST ASCENT"];
    public GameProfile Profile { get; } = new("mantis-redline", 1);
    // Keep the two original cars' saved times under their existing keys.
    string RecordKey => Names[car.Stage] + car.Spec.RecordSuffix + (car.Casual ? " Casual" : "");
    int Best => Profile.Current?.Data[RecordKey]?.GetValue<int>() ?? 0;
    int countdown = -1, chosen;
    float Road(float s) => car.Road(s);
    float Slope(float s) => car.Slope(s);
    float Bend(float s) => car.Bend(s);

    partial struct Car
    {
        public bool Casual;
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
        // Lateral intersections of successive tangents, 50 m apart. Integrate a
        // smoothstep between neighbouring slopes so the steering load unwinds
        // continuously. The two steepest reversals sit above the first split.
        static float CorsaRoad(float s)
        {
            ReadOnlySpan<float> bends = [
                0, 0, 2, 26, -11, -6, 35, -8, -23, 11, -11, 1, 16,
                0, -30, 16, -30, 2, 4, -9, 11, -24, 12, 16, 6,
                -11, 28, -14, 12, 2, 29, -3, 23, 12, -14, 28, 11, 11
            ];
            float station = Math.Clamp(s, 0, StageLength(1)) / 50;
            int i = Math.Min((int)station, bends.Length - 3);
            float t = station - i, a = bends[i + 1] - bends[i], b = bends[i + 2] - bends[i + 1];
            return bends[i] + .5f * a + t * (a + (b - a) * t * t * (1 - .5f * t));
        }

        public readonly float Road(float s) => Stage switch
        {
            1 => CorsaRoad(s),
            2 => 16 * Sin(s / 38) - 7 * Sin(s / 18) + 2.8f * Sin(s / 12),
            >= 3 => 0,
            _ => 22 * Sin(s / 59) - 10 * Sin(s / 27) + 3 * Sin(s / 14)
        };
        public readonly float Slope(float s) => Stage >= 3 ? 0 : Road(s + .5f) - Road(s - .5f);
        public readonly float Bend(float s) => Stage >= 3
            ? HoodYaw(Stage, s + 10) - HoodYaw(Stage, s - 10)
            : Atan(Slope(s + 10)) - Atan(Slope(s - 10));

        // Replay drivers steer towards a point on the road ahead. Integrate
        // the tangent in the current frame so even a hairpin has a defined aim.
        public readonly float Aim(float ahead)
        {
            if (Stage < 3) return Atan((Road(S + ahead) - X) / ahead);
            float here = HoodYaw(Stage, S);
            float mid = HoodYaw(Stage, S + ahead * .5f) - here;
            float end = HoodYaw(Stage, S + ahead) - here;
            return Atan2((4 * Sin(mid) + Sin(end)) * ahead / 6 - X, (1 + 4 * Cos(mid) + Cos(end)) * ahead / 6);
        }

        // Mount Hood follows a grid path with turns through every compass
        // direction. X and Heading are measured in the local road frame. Keep
        // the car's world yaw unchanged as that frame turns beneath it. An
        // inside line covers more centreline metres per metre travelled.
        float stationRemainder;
        void Advance(float across, float along)
        {
            if (Stage < 3)
            {
                X += across;
                S = Math.Clamp(S + along, -4, Length);
                return;
            }
            float curvature = .5f * (HoodYaw(Stage, S + 1) - HoodYaw(Stage, S - 1));
            float ds = along / Max(.5f, 1 - X * curvature) + stationRemainder;
            float next = Math.Clamp(S + ds, -4, Length);
            // At 26 km, float station resolution exceeds a slow 180 Hz step.
            stationRemainder = next <= -4 || next >= Length ? 0 : ds - (next - S);
            float turn = HoodYaw(Stage, next) - HoodYaw(Stage, S);
            X += across - .5f * turn * along;
            Heading -= turn;
            S = next;
        }
        public float X, S, Speed, Heading, Course, Steer;
        public int Clock, Penalty, Hits, Split, SplitAt;
        public bool Slide, Brake;
        public int Model;
        public readonly VehicleSpec Spec => Garage[Model];
        public readonly bool Coupe => Model is 1 or 2;
        public int Camera, ReverseDelay, Shift, Damage;
        public float Lateral, YawRate, Roll, Pitch, WheelAngle, Rpm, Accel, SideForce;
        public int Gear;
        public readonly bool Done => S >= Length;
        public readonly float Offset => Stage >= 3 ? X : X - Road(S);
        public readonly bool Loose => Abs(Offset) > 4.1f;

        public void Drive(PlayerCommand input)
        {
            if (Done) return;
            Clock++;
            if (!Settled) Settle();
            Impact *= .84f;
            if (ContactDelay > 0) ContactDelay--;
            Slide = input.Held.HasFlag(PlayerButtons.Jump);
            float old = S, v = Abs(Speed);
            ShiftGears(v);
            if (Casual) DriveCasual(input, v);
            else DriveSimulation(input, v);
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
                Penalty += Casual ? 60 : 180;
                X = Road(S);
                stationRemainder = 0;
                Course = Heading = Atan(Slope(S));
                Speed = Casual ? Math.Clamp(Speed * .58f, 0, 14) : Max(0, Speed * .18f);
                Lateral = YawRate = Steer = SideForce = Accel = Pedal = EBrake = BrakePressure = 0;
                treadSpeed = new(Speed);
                TireSlip = default;
                Inverted = Tumbling = false;
                if (Casual)
                {
                    ReverseDelay = 0;
                    Skid = WheelAngle = Impact = 0;
                }
                Settle();
            }
            if (Sector(old) != Sector(S))
            {
                Split = Clock + Penalty;
                SplitAt = Clock;
            }
        }

        readonly int Sector(float s) => s >= Length ? 3 : s >= GateAt(Stage, 2) ? 2 : s >= GateAt(Stage, 1) ? 1 : 0;

        void ShiftGears(float v)
        {
            if (Gear < 1) Gear = 1;
            // Ratios include the final drive. Wheel radius is 0.36 m.
            ReadOnlySpan<float> ratios = [0, 17.2f, 12.8f, 9.7f, 7.6f, 6.1f, 5];
            Rpm = Max(1050, v * 26.53f * ratios[Gear] * Spec.Gearing);
            if (Shift > 0) Shift--;
            else if (Rpm > 7350 && Gear < 6) { Gear++; Shift = 8; }
            else if (Rpm < 4250 && Gear > 1) { Gear--; Shift = 5; }
        }

        void DriveSimulation(PlayerCommand input, float v)
        {
            float gas = (float)input.MoveY;
            float service = Max(0, -(float)input.Lean);
            BrakePressure += Math.Clamp(service - BrakePressure, -.17f, .125f);
            ReverseDelay = (gas < 0 || gas == 0 && service > .2f) && Speed < .25f ? ReverseDelay + 1 : 0;
            bool reversing = ReverseDelay > 18;
            if (reversing && gas == 0) gas = -service;
            bool braking = gas * Speed < 0;
            Brake = Slide || braking || !reversing && BrakePressure > 0;
            float request = (float)input.MoveX;
            float rate = request * Steer < 0 || Abs(request) < Abs(Steer) ? .14f : .096f / (1 + .018f * v);
            // Reversing a held key should unwind the steering without jumping
            // through centre at the fast return rate. Keep slide catches direct.
            if (request * Steer < 0 && Abs(request) == 1 && !Slide && EBrake == 0)
                rate = Min(.10f, Abs(Steer) + .048f / (1 + .018f * v));
            Steer += Math.Clamp(request - Steer, -rate, rate);
            Pedal += Math.Clamp(gas - Pedal, -.23f, .118f);
            EBrake += Math.Clamp((Slide ? 1 : 0) - EBrake, -.09f, .19f);
            gas = Pedal;
            float lockAngle = .55f / (1 + .0046f * v * v);
            float catchSlide = Math.Clamp(Lateral / Max(4, v), -.33f, .33f);
            float assist = Assist switch { 1 => .13f, 2 => 0, _ => .26f };
            WheelAngle = Steer * lockAngle + assist * catchSlide * Math.Clamp(v / 8, 0, 1) * (1 - EBrake);
            float power = Min(Spec.Launch, Spec.WattsPerKg / Max(v, 1)) * (Shift > 0 ? .18f : 1) * (1 - Damage * .005f);
            float drive = gas >= 0 ? gas * (Speed < 0 ? 10 : power) : reversing ? Max(-4, -7 - Speed) : -11 * Min(1, Speed * 6);
            // LT and Q operate the service brake separately from engine torque.
            // Don't add it a second time to a signed stick or keyboard brake.
            float pedalBrake = reversing || gas < 0 ? 0 : 11 * BrakePressure;
            float bias = braking && !Slide ? .64f : Spec.Front / 100f;
            float mu = Stage == 1 ? 1.21f : Stage == 2 ? .92f : 1.02f;
            float grade = (Height(S + .5f) - Height(S - .5f)) * Cos(Heading);
            // Four tire contacts, forces per unit mass. Slip and load transfer are
            // resolved at 180 Hz to keep the tyre response stable near standstill.
            const float dt = 1f / 180;
            // On compact asphalt less tread movement is lost to loose gravel.
            float frontResponse = 1 - Exp(-dt * Max(v, 8) / (Stage == 1 ? .23f : .29f));
            float rearResponse = 1 - Exp(-dt * Max(v, 8) / (Stage == 1 ? .27f : .34f));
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
                Advance((Sin(Heading) * Speed + Cos(Heading) * Lateral) * dt,
                    (Cos(Heading) * Speed - Sin(Heading) * Lateral) * dt);
                Collide();
            }
        }
    }

    // Produce ordinary scheduled controls so verification exercises the live driving path.
    internal static Replay<PlayerCommand> Demo(int stage = 0, bool coupe = false) => Demo(stage, coupe ? 1 : 0);

    public static Replay<PlayerCommand> Demo(int stage, int model)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)stage, (uint)Names.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)model, (uint)Garage.Length);
        Car test = new() { Stage = stage, Model = model };
        // Keep the reference run on the simulation model through the same selector as live play.
        var mode = PlayerButtons.Sprint | PlayerButtons.Reload | (model > 0 ? PlayerButtons.Vault : 0);
        int launch = Math.Max(stage >= 3 ? 2 : 1, model);
        List<ScheduledInput<PlayerCommand>> tape = [];
        // Select Hood before the launch. Left and throttle together on the
        // opening tick must keep selecting Copper Ridge for older input tapes.
        for (int tick = 1; tick < launch; tick++)
            tape.Add(new(tick, new(stage == 5 && tick == 1 ? -1 : 0,
                Lean: stage == 4 && tick == 1 ? -1 : 0,
                Pressed: (tick < model ? PlayerButtons.Vault : 0) | (stage == 3 && tick == 1 ? PlayerButtons.Jump : 0))));
        tape.Add(new(launch, new(stage == 1 ? 1 : stage == 2 && launch == 1 ? -1 : 0, 1,
            Lean: stage == 2 && launch > 1 ? 1 : 0, Pressed: mode)));
        // The mountain replay driver leaves more braking room on descents.
        // Roll into the Strada's rear-wheel drive without spinning the tyres.
        bool mountain = stage >= 3;
        float cornering = stage switch { 1 => 6.4f, 2 => 4.4f, >= 3 => 4.9f, _ => 6 };
        float throttle = mountain && test.Spec.Front == 0 ? .5f : 1;
        int limit = Math.Max(12000, 8 * test.Length);
        while (!test.Done && test.Clock < limit)
        {
            float ahead = mountain ? 5.5f + test.Speed * .43f : 6 + test.Speed * .44f;
            float aim = test.Aim(ahead);
            float target = mountain ? 31 : 34;
            for (int i = 0; i < 95; i += 4)
            {
                float curvature = Abs(test.Bend(test.S + i)) / 20;
                float braking = mountain ? Max(0, i - 10) * 7 : Max(0, i - 9) * 8;
                target = Min(target, Sqrt(cornering / Max(.002f, curvature) + braking));
            }
            float control = mountain
                ? (aim - test.Heading - .06f * test.YawRate) * (.96f + .0044f * test.Speed * test.Speed)
                : (aim - test.Heading - .05f * test.YawRate) * (.86f + .004f * test.Speed * test.Speed);
            PlayerCommand command = new(Math.Clamp(control, -1, 1), Math.Clamp((target - test.Speed) * .72f, -1, throttle));
            tape.Add(new(Start + test.Clock + launch, command));
            test.Drive(command);
        }
        return new([.. tape]);
    }

    protected override void OnReset()
    {
        car = last = new() { Casual = true };
        previousWheelTurn = wheelTurn = 0;
        ResetAudio();
        drift = bestDrift = lastDrift = 0;
        straightTicks = showDrift = 0;
        countdown = -1;
        chosen = 0; cameraChosen = false; cameraChanged = -300;
        selecting = false;
        _detail = Detail.High;
        blur = true;
        preferenceAt = -300;
        optionsOpen = guideOpen = compactHud = inGarage = garageLatch = false;
        previewChanged = -300;
        inspection = 0;
        firstSplit = secondSplit = previousBest = 0;
        menuTargets.Clear();
        SetMarkers();
    }
    bool selecting;
    float drift, bestDrift, lastDrift;
    int straightTicks, showDrift;

    // Count only controlled slides. A short grace period keeps a linked
    // change of direction together. Crashes and resets cancel the attempt.
    void TrackDrift()
    {
        if (showDrift > 0) showDrift--;
        if (car.Crashes != last.Crashes || car.Hits != last.Hits || car.Tumbling)
        {
            drift = 0;
            showDrift = 0;
            return;
        }
        if (!car.Done && car.Grounded >= 2 && car.Speed > 6 && Abs(car.Course - car.Heading) > .105f)
        {
            drift += Sqrt(car.Speed * car.Speed + car.Lateral * car.Lateral) / 60;
            straightTicks = 0;
        }
        else if (drift > 0 && (car.Done || ++straightTicks >= 13))
        {
            if (drift >= 3)
            {
                bestDrift = Max(bestDrift, drift);
                lastDrift = drift;
                showDrift = 69;
            }
            drift = 0;
        }
    }
    int cameraChanged = -300;
    bool cameraChosen;
    bool optionsOpen, guideOpen, compactHud, inGarage, garageLatch;
    int previewChanged = -300, inspection;

    // Tile actions reuse existing replayable command edges only while browsing
    // the garage. Moving the stick changes the highlighted car, never the route.
    static readonly PlayerButtons[] TileButtons = [PlayerButtons.Inventory, PlayerButtons.Aim,
        PlayerButtons.Prone, PlayerButtons.Sprint, PlayerButtons.Reload];

    bool Browse(PlayerCommand input)
    {
        bool toggle = input.MoveY < -.55 && !garageLatch;
        garageLatch = input.MoveY < -.4;
        if (countdown >= 0 || optionsOpen) return false;
        if (toggle)
        {
            inGarage = !inGarage;
            previewChanged = Tick;
            inspection = 0;
            selecting = Math.Abs(input.MoveX) > .4;
            Emit(new("select", "tab"));
            return true;
        }
        if (!inGarage) return false;
        if (input.MoveY > 0 || input.Pressed.HasFlag(PlayerButtons.Jump))
        {
            inGarage = false;
            return false;
        }
        int delta = !selecting && Math.Abs(input.MoveX) > .55 ? Math.Sign(input.MoveX) : 0;
        selecting = Math.Abs(input.MoveX) > .4;
        if (input.Pressed.HasFlag(PlayerButtons.Vault)) delta = 1;
        car.Model = (car.Model + delta + Garage.Length) % Garage.Length;
        for (int i = 0; i < TileButtons.Length; i++)
            if (input.Pressed.HasFlag(TileButtons[i])) car.Model = i;
        if (input.Pressed.HasFlag(PlayerButtons.Interact))
        {
            inspection = (inspection + 1) % 4;
            previewChanged = Tick;
        }
        if (car.Model != last.Model)
        {
            previewChanged = Tick;
            Emit(new("select", "car"));
        }
        return true;
    }
    int firstSplit, secondSplit, previousBest;

    void ReturnToMenu(bool retry)
    {
        var settings = (_detail, blur, car.Assist, car.Casual, compactHud);
        var start = (car.Stage, car.Model, car.Camera);
        OnReset();
        (_detail, blur, car.Assist, car.Casual, compactHud) = settings;
        if (retry)
        {
            (chosen, car.Model, car.Camera) = start;
            car.Stage = chosen;
            cameraChosen = true;
            SetMarkers();
        }
        last = car;
    }

    protected override void OnCommand(PlayerCommand input)
    {
        last = car;
        if (input.Pressed.HasFlag(PlayerButtons.Use))
        {
            ReturnToMenu(false);
            return;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Pause))
        {
            if (guideOpen) guideOpen = false;
            else optionsOpen = !optionsOpen;
            preferenceAt = cameraChanged = -300;
            return;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Fire) && (countdown < 0 || optionsOpen))
        {
            guideOpen = !guideOpen;
            return;
        }
        bool fromGarage = inGarage;
        if (guideOpen || Browse(input)) return;
        if (input.Pressed.HasFlag(PlayerButtons.Inventory))
        {
            _detail = (Detail)(((int)_detail + 1) % 4);
            preferenceAt = Tick;
        }
        if (input.Pressed.HasFlag(PlayerButtons.Aim)) { blur = !blur; preferenceAt = Tick; }
        if (input.Pressed.HasFlag(PlayerButtons.Prone)) { car.Assist = (car.Assist + 1) % 3; preferenceAt = Tick; }
        if (input.Pressed.HasFlag(PlayerButtons.Crouch)) { car.Camera = car.Camera == 5 ? 0 : 5; cameraChanged = Tick; cameraChosen = true; }
        if (input.Pressed.HasFlag(PlayerButtons.Interact)) { car.Camera = (car.Camera + 1) % 7; cameraChanged = Tick; cameraChosen = true; }
        if (optionsOpen)
        {
            if (input.Pressed.HasFlag(PlayerButtons.Vault)) compactHud = !compactHud;
            if (countdown < 0 || !input.Pressed.HasFlag(PlayerButtons.Reload)) return;
            // A retry uses the same selector as a fresh launch. Never feed R into the recovery solver.
            ReturnToMenu(true);
            input = new(MoveY: 1);
        }
        if (countdown < 0)
        {
            // Before the countdown R selects chase. It only recovers the car during driving.
            if (input.Pressed.HasFlag(PlayerButtons.Reload)) { car.Camera = 0; cameraChosen = true; }
            if (input.Pressed.HasFlag(PlayerButtons.Sprint)) car.Casual = !car.Casual;
            if (input.Pressed.HasFlag(PlayerButtons.Vault)) car.Model = (car.Model + 1) % Garage.Length;
            bool jump = input.Pressed.HasFlag(PlayerButtons.Jump);
            if (jump && !fromGarage) chosen = (chosen + 3) % Names.Length;
            else if (!selecting && !fromGarage)
            {
                // Earlier wet replays select left and start on the very same tick.
                if (Math.Abs(input.Lean) > .55) chosen = (chosen + 2 * Math.Sign(input.Lean) + Names.Length) % Names.Length;
                else if (input.MoveX < -.55 && input.MoveY > 0 && chosen == 0) chosen = 2;
                else if (Math.Abs(input.MoveX) > .55)
                    chosen = (chosen + (input.MoveX > 0 ? 1 : Names.Length - 1)) % Names.Length;
            }
            selecting = Math.Abs(input.MoveX) > .4 || Math.Abs(input.Lean) > .4;
            car.Stage = chosen;
            if (car.Stage != last.Stage || car.Model != last.Model) previewChanged = Tick;
            if (markerStage != chosen) SetMarkers();
            if (input.MoveY > 0 || fromGarage && jump)
            {
                if (!cameraChosen) car.Camera = 5;
                countdown = car.Casual ? QuickStart : Start;
                if (car.Casual)
                {
                    car.Course = car.Heading = Atan(car.Slope(car.S));
                    last = car;
                }
            }
        }
        if (countdown > 0)
        {
            if (countdown % (car.Casual ? QuickStart / 3 : 60) == 0) Emit(new("ready", "start"));
            if (--countdown == 0) Emit(new("go", "start"));
        }
        else if (countdown == 0)
        {
            car.Drive(input);
            int first = GateAt(car.Stage, 1), second = GateAt(car.Stage, 2);
            if (last.S < first && car.S >= first && firstSplit == 0) firstSplit = car.Split;
            if (last.S < second && car.S >= second && secondSplit == 0) secondSplit = car.Split;
            TrackWheel();
            if (car.Casual && !last.Done) TrackDrift();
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
                previousBest = Best;
                if (Profile.Enabled && (Best == 0 || car.Split < Best))
                {
                    var data = Profile.Current?.Data.DeepClone().AsObject() ?? new JsonObject();
                    data[RecordKey] = car.Split;
                    Profile.Save(data);
                }
            }
        }
        UpdateAudio(input);
    }

    public override JsonObject State => new() { ["vehicle"] = VehicleState };
    public JsonObject VehicleState => new()
    {
        ["stage"] = car.Stage,
        ["car"] = car.Spec.Name,
        ["handling"] = car.Casual ? "casual" : "simulation",
        ["gear"] = car.Gear,
        ["driftMetres"] = drift,
        ["bestDriftMetres"] = bestDrift,
        ["countdown"] = countdown,
        ["paused"] = optionsOpen && countdown >= 0,
        ["menu"] = guideOpen ? "controls" : optionsOpen ? "setup" : inGarage ? "garage" : countdown < 0 ? "stage" : car.Done ? "finish" : "drive",
        ["compactHud"] = compactHud,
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
}
