using System.Numerics;
using Mantis.Core;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// The histories in the walls. As long as one runs, the hall is gone and what is heard is the carving: a bed for each part of it, stone that grinds as fast as
/// the player moves through it, and what happens far away in it. It reads <see cref="Remember.Which"/> and <see cref="History.Stage"/>, so nobody has to say
/// where a history is. <see cref="Sounds"/> has the cues, with a ~ before their names.
/// </summary>
internal sealed class Carved
{
    private readonly Dictionary<string, float> _level = [], _goal = []; private float _open, _want, _pace, _low, _pitch = 1; private int _tick, _next, _since, _stage, _sinks, _still; private Vector3 _was, _gate; private uint _dice = 9; private bool _on;
    /// <summary>Single sounds that the carving makes in this tick.</summary>
    public List<(Sound Sound, Vector3 At)> Now { get; } = [];
    /// <summary>How far the player is in the wall, from 0 to 1. The sounds of the hall give way to it.</summary>
    public float Open => _open;

    public void Reset() { Now.Clear(); _level.Clear(); _goal.Clear(); (_open, _want, _pace, _tick, _next, _since, _stage, _sinks, _still, _dice, _on) = (0, 0, 0, 0, 0, 0, -1, 0, 0, 9, false); }
    private float Chance() { _dice ^= _dice << 13; _dice ^= _dice >> 17; _dice ^= _dice << 5; return (_dice & 0xffff) / 65535f; }

    public void Tick(World world, Vector3 ear)
    {
        Now.Clear(); foreach (string key in _level.Keys) _goal[key] = 0; float step = Vector3.Distance(ear, _was) * 60; _was = ear; _tick++;
        if (world.Role is Remember { Game: { } game } role)
        {
            // A wall stirs after a second. Whoever begins in the middle of a history, without a wall, is in it.
            if (!_on) { (_on, _stage, _next, _want, _since) = (true, -1, _tick + 90, 0, 0); } if (++_since == 100 && _want == 0) _want = 1; foreach (var cue in world.Cues) if (cue.Name == "stir") _want = .3f; else if (cue.Name == "wall-opens") _want = 1; else if (cue.Name == "wall-closes") _want = 0; else if (cue.Name is "gate" && role.Which == "wars") (_sinks, _gate, _still) = (12, cue.At, 1); else if (cue.Name is "afraid" or "shut") _still = 1;
            if (world.Role != null && game.Stage != _stage) { (_stage, _still, _low) = (game.Stage, role.Which == "wars" && game.Stage == 4 ? 1 : 0, ear.Y); } _open += (_want - _open) * (_want > _open ? .02f : .035f); _pace += (Math.Clamp(step > 120 ? 0 : step / 9, 0, 1) - _pace) * .08f; float high = Math.Clamp(1 - (ear.Y - _low) / 120, 0, 1); _low = MathF.Min(_low, ear.Y);
            float stone = role.Which switch { "cold" => .12f, "rebellion" => .22f, "coming" when game.Stage == 0 => .1f, _ => .3f }; Go("wall_stone", stone + (role.Which == "cold" ? .2f : .45f) * _pace); _pitch = .82f + .3f * _pace;
            switch (role.Which)
            {
                case "wars" when _still == 1: Go("wall_still", 1); break;
                case "wars": if (game.Stage == 0) Go("wall_sea", 1); else if (game.Stage == 1) Go("wall_sinks", 1); else Go("wall_sky", game.Stage == 2 ? 1 : .08f + .92f * high); break;
                case "coming": if (game.Stage == 0) Go("wall_fall", 1); else Go("wall_sea", game.Stage == 3 ? .35f : .75f); break;
                case "rebellion": Go("wall_tunnel", 1); break;
                case "cold": Go("wall_snow", 1); break;
            }
            if (_tick >= _next) Far(role.Which, game.Stage, ear, world.Hero.Forward);
        }
        else { _on = false; _open += -_open * .03f; if (_open < .004f) { _open = 0; _level.Clear(); return; } }
        if (_sinks > 0) _sinks--; foreach (string key in _goal.Keys) { float to = _goal[key], now = _level.GetValueOrDefault(key); _level[key] = now + (to - now) * (key == "wall_stone" ? .1f : .022f); } float grind = _level.GetValueOrDefault("gate"); _level["gate"] = grind + ((_sinks > 0 ? 1 : 0) - grind) * (_sinks > 0 ? .06f : .25f);
    }
    private void Go(string key, float level) => _goal[key] = level;

    // What happens somewhere else in the picture. Never at the same distance of time, and never while a gate goes down.
    private void Far(string which, int stage, Vector3 ear, Vector3 ahead)
    {
        float turn = Chance() * MathF.Tau; Vector3 Around(float far, float up) => ear + new Vector3(MathF.Sin(turn) * far, up, MathF.Cos(turn) * far); _next = _tick + 200 + (int)(330 * Chance()); if (_open < .7f || _still == 1) return;
        if (which == "wars" && stage < 3) Now.Add((new("wall_far", .55f + .4f * Chance(), 40, 400) { Vary = .12f, Through = true, Dry = true }, Around(60 + 60 * Chance(), 4)));
        // The lines that go past in the fall: each comes from ahead, on one side, and one hears more of them the longer it lasts.
        else if (which == "coming" && stage == 0) { _next = _tick + 22 + (int)(75 * Chance()); var side = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitY) + new Vector3(.001f, 0, 0)); Now.Add((new("wall_stroke", .3f + .35f * Chance(), 7, 80) { Vary = .01f, Through = true }, ear + ahead * (4 + 8 * Chance()) + side * (Chance() < .5f ? -1 : 1) * (4 + 9 * Chance()))); }
        else if (which == "coming" && stage < 3) Now.Add((new("wall_far", .3f + .25f * Chance(), 40, 400) { Vary = .12f, Through = true, Dry = true }, Around(70, 3)));
        else if (which == "rebellion") Now.Add((new("stone_far", .4f + .4f * Chance(), 10, 90) { Vary = .2f, Pitch = .8f, Through = true }, Around(22 + 20 * Chance(), 1)));
        else if (which == "cold") _next += 300;
    }

    public void Loops(AudioLoops loops)
    {
        foreach (var (key, level) in _level)
        {
            float volume = level * _open; if (volume < .004f || loops.Count >= AudioLoops.Limit) continue;
            if (key == "gate") { if (Takes.Get("wall_gate") is { } slab) loops.Add("wall-gate", new(slab, _gate, level, 14, 160, AudioGroup.Effects) { Priority = 14 }); }
            else if (Takes.Get(key) is { } clip) loops.Add(key, new(clip, Volume: Math.Clamp(volume, 0, 1), Group: AudioGroup.Ambience, Pitch: key == "wall_stone" ? _pitch : 1) { Priority = 11 });
        }
    }
}
