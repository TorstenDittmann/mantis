using Mantis.Core;
using Mantis.LockedGate;

namespace Mantis.Desktop;

// The development CLI and the native executable exchange data, never native handles.
internal sealed record HostRequest(
    string Mode = "play", string Scene = "locked-gate", string View = "3d",
    int Width = 1280, int Height = 720, int Tick = 0, int Delay = GateGame.DefaultDelay,
    int Scale = 1, bool Breached = false, float Yaw = 0, int Frames = 120, int Actors = 100,
    string? Png = null, ScheduledInput<GateInput>[]? Inputs = null, GateState? Expected = null,
    string? TraceFile = null);
