namespace MantisProject;

/// <summary>Picks a way through traffic for the rivals, and for the recorded run that hosts replay.</summary>
internal static class Pilot
{
    public static float Steer(in Rider a, float aim)
    {
        // Look a little ahead, because the bike answers late.
        float want = (aim - a.Z - .2f * a.Drift) * 3.4f;
        return Math.Clamp(want / Max(3, Min(Rider.Across, .3f * a.Speed)), -1, 1);
    }

    /// <summary>Score nine lines across the road by how soon something blocks them.</summary>
    public static float Lane(Race race, int self, float last)
    {
        ref var me = ref race.Riders[self];
        Span<float> cost = stackalloc float[9];
        static float Line(int i) => (i - 4) * 1.02f;
        for (int i = 0; i < 9; i++)
            cost[i] = .55f * Abs(Line(i) - me.Z) + .5f * Abs(Line(i) - last) + .12f * Abs(Line(i));
        float now = me.Z;
        void Block(Span<float> cost, float ahead, float z, float width, float speed, float own, float weight)
        {
            if (ahead < -5) return;
            float closing = Max(3, own - speed);
            float time = Max(0, ahead - 3.5f) / closing;
            if (time > 2.6f) return;
            for (int i = 0; i < 9; i++)
            {
                float line = Line(i);
                // Too close to cut in front of or to swing behind before getting there.
                bool across = (ahead < 3.6f || closing > 8 && time < .16f * Abs(z - now) + .22f) && (z - now) * (z - line) < 0;
                float room = Abs(line - z) - width;
                if (across) cost[i] += weight * 3;
                if (room < .45f) cost[i] += weight * (.45f - Max(room, -.3f)) / (.35f + time);
            }
        }
        double here = me.S;
        foreach (var car in race.Cars)
        {
            if (car.Start > here + 190 || Math.Min(car.Stop, car.Start + Car.Cruise * race.Time + 1) < here - 8) continue;
            var (s, z, halt) = car.At(race.Time);
            Block(cost, (float)(s - here) - .7f, z, car.Width + .5f, car.Speed * (1 - halt), me.Speed, 40);
        }
        for (int i = 0; i < Race.Field; i++)
            if (i != self && race.Finished[i] == 0)
                Block(cost, (float)(race.Riders[i].S - here), race.Riders[i].Z, .75f, race.Riders[i].Speed, me.Speed, 6);
        if (Course.Lap(here) >= 1)
        {
            float x = me.X;
            Block(cost, Drum.Hit.X - 1 - x, Drum.Hit.Z + .3f, Drum.Radius + .5f, 0, me.Speed, 40);
            Block(cost, Shield.Hit.X - 1 - x, Shield.Hit.Z - .3f, Shield.Radius + .4f, 0, me.Speed, 40);
            Block(cost, Impact.X - 8 - x, Impact.Z - .6f, 2.3f, 0, me.Speed, 40);
            // Square up for the ramp.
            if (x is > -60 and < 40) for (int i = 0; i < 9; i++) cost[i] += 2 * Abs(Line(i));
        }
        int best = 0;
        for (int i = 1; i < 9; i++) if (cost[i] < cost[best]) best = i;
        return Line(best);
    }

    private static float Room(Race race, int self)
    {
        ref var me = ref race.Riders[self];
        float room = 1000;
        foreach (var car in race.Cars)
        {
            if (car.Start > me.S + 200 || Math.Min(car.Stop, car.Start + Car.Cruise * race.Time + 1) < me.S - 8) continue;
            var (s, z, _) = car.At(race.Time);
            float ahead = (float)(s - me.S) - car.HalfLength - 1.8f;
            if (ahead > -2 && Abs(z - me.Z - .12f * me.Drift) < car.Width + .42f) room = Min(room, ahead);
        }
        return room;
    }

    public static bool Clear(Race race, int self, float distance) => Room(race, self) > distance;

    public static float Brake(Race race, int self)
    {
        ref var me = ref race.Riders[self];
        float closing = me.Speed - Car.Cruise;
        // Stuck behind a row at its own speed: drop back far enough to swing around it.
        if (closing is > -5 and < 3) return Room(race, self) < 7 ? 1 : 0;
        return closing > 0 && Room(race, self) < closing * closing / 60 + 1 ? 1 : 0;
    }

    /// <summary>The bundled run. It rides the same rules as a player, through the same commands.</summary>
    public static Mantis.Core.Replay<PlayerCommand> Record()
    {
        var race = new Race();
        var inputs = new List<Mantis.Core.ScheduledInput<PlayerCommand>>();
        float aim = 0;
        PlayerButtons before = 0;
        while (!race.Done && inputs.Count < 60 * 400)
        {
            PlayerButtons held = 0;
            float steer = 0, drive = 0;
            switch (race.Phase)
            {
                case Phase.Title when race.Ticks is >= 240 and < 244: held = PlayerButtons.Jump; break;
                case Phase.Race:
                    ref var me = ref race.You;
                    if (race.Clock % 4 == 0) aim = Lane(race, Race.Player, aim);
                    // The stick has a hundred steps, so that a recording stays short to read.
                    steer = Round(100 * Steer(me, aim)) / 100;
                    drive = Brake(race, Race.Player) > 0 ? -1 : 1;
                    bool open = Clear(race, Race.Player, me.Burning ? 34 : 75) && me.X is not (> -95 and < 30);
                    if (open && me.Charge > (me.Burning ? .02f : .45f)) held = PlayerButtons.Jump;
                    break;
                case Phase.Escape when race.Ticks > Race.EscapeTicks: held = PlayerButtons.Inventory; break;
            }
            var command = new PlayerCommand(Math.Round((double)steer, 2), drive, Held: held, Pressed: held & ~before, Released: before & ~held);
            before = held;
            race.Step(command);
            inputs.Add(new(inputs.Count + 1, command));
        }
        return new([.. inputs]);
    }
}
