using Mantis.Game;

namespace Picket;

/// <summary>The game's 35 actions and their default controls, and the step from an action frame to a command.</summary>
public static class Controls
{
    public const string MoveX = "moveX", MoveY = "moveY", LookX = "lookX", LookY = "lookY";
    private const float Mouse = .0025f, Stick = .05f;

    // Names stay the same across remaps. Build them once, outside the tick loop.
    private static readonly (Act Action, string Name)[] Buttons = [.. Enum.GetValues<Act>().Select(a => (a, Name(a)))];
    public static ActionMap Default { get; } = Build();

    private static ActionMap Build()
    {
        ActionDefinition[] actions =
        [
            new(MoveX, ActionKind.Axis), new(MoveY, ActionKind.Axis), new(LookX, ActionKind.Axis), new(LookY, ActionKind.Axis),
            .. Buttons.Select(b => new ActionDefinition(b.Name))
        ];
        var b = new List<ActionBinding>
        {
            new("KeyD", MoveX), new("KeyA", MoveX, Scale: -1), new("PadLeftX", MoveX),
            new("KeyW", MoveY), new("KeyS", MoveY, Scale: -1), new("PadLeftY", MoveY, Scale: -1),
            new("MouseX", LookX, Scale: Mouse), new("PadRightX", LookX, Scale: Stick),
            new("MouseY", LookY, Scale: -Mouse), new("PadRightY", LookY, Scale: -Stick),
        };
        void Bind(Act action, params string[] controls)
        {
            foreach (var control in controls) b.Add(new(control, Name(action)));
        }
        Bind(Act.Jump, "Space", "PadSouth");
        Bind(Act.Crouch, "KeyC", "PadEast");
        Bind(Act.Prone, "KeyZ", "PadRightStick");
        Bind(Act.Sprint, "ShiftLeft", "PadLeftStick");
        Bind(Act.Walk, "AltLeft");
        Bind(Act.LeanLeft, "KeyQ", "PadLeftShoulder");
        Bind(Act.LeanRight, "KeyE", "PadRightShoulder");
        Bind(Act.Fire, "Mouse0", "PadRightTrigger");
        Bind(Act.Aim, "Mouse2", "PadLeftTrigger");
        Bind(Act.Reload, "KeyR", "PadWest");
        Bind(Act.Melee, "KeyV");
        Bind(Act.Grenade, "KeyG");
        Bind(Act.Interact, "KeyF", "PadNorth");
        Bind(Act.Use, "KeyX");
        Bind(Act.Inventory, "Tab", "PadBack");
        Bind(Act.Map, "KeyM");
        Bind(Act.Scoreboard, "Backquote");
        Bind(Act.Chat, "KeyT");
        Bind(Act.Pause, "Escape", "PadStart");
        Bind(Act.FireMode, "KeyB");
        Bind(Act.Flashlight, "KeyL");
        Bind(Act.HoldBreath, "ShiftRight");
        Bind(Act.Ping, "Mouse1");
        Bind(Act.Bandage, "KeyK");
        Bind(Act.DropItem, "KeyU");
        Bind(Act.VoiceChat, "KeyN");
        Bind(Act.NextWeapon, "PadDPadRight");
        Bind(Act.PreviousWeapon, "PadDPadLeft");
        // The wheel taps a button per step: down for the next weapon, up for the previous one.
        b.Add(new("WheelY", Name(Act.NextWeapon), Scale: -1));
        b.Add(new("WheelY", Name(Act.PreviousWeapon)));
        // Payload actions: one action, many controls, each with its own value.
        for (int slot = 1; slot <= 5; slot++) b.Add(new($"Digit{slot}", Name(Act.SelectWeapon), slot));
        b.Add(new("PageUp", Name(Act.Zeroing), 100));
        b.Add(new("PageDown", Name(Act.Zeroing), -100));
        b.Add(new("PadDPadUp", Name(Act.Zeroing), 100));
        b.Add(new("PadDPadDown", Name(Act.Zeroing), -100));
        for (int emote = 1; emote <= 3; emote++) b.Add(new($"F{emote}", Name(Act.Emote), emote));
        return new ActionMap(actions, b);
    }

    public static string Name(Act action) => char.ToLowerInvariant(action.ToString()[0]) + action.ToString()[1..];

    /// <summary>Quantise an action frame into the simulation's own command.</summary>
    public static TickCommand Command(ActionFrame frame, ActionMap map)
    {
        uint held = 0, pressed = 0;
        foreach (var (action, name) in Buttons)
        {
            int index = map.IndexOf(name);
            if (frame.Held(index)) held |= 1u << (int)action;
            if (frame.Pressed(index)) pressed |= 1u << (int)action;
        }
        Trigger[] triggers = frame.Triggers.Count == 0 ? [] : new Trigger[frame.Triggers.Count];
        if (triggers.Length > 0)
        {
            int first = map.IndexOf(Buttons[0].Name);
            for (int i = 0; i < triggers.Length; i++)
            {
                var t = frame.Triggers[i];
                triggers[i] = new((Act)(t.Action - first), t.Payload);
            }
        }
        sbyte Axis(string name) => (sbyte)Math.Round(Math.Clamp(frame.Axis(map.IndexOf(name)), -1, 1) * 100);
        short Look(string name) => (short)Math.Clamp(Math.Round(frame.Axis(map.IndexOf(name)) * 1000), short.MinValue, short.MaxValue);
        return new()
        {
            MoveX = Axis(MoveX), MoveY = Axis(MoveY), LookX = Look(LookX), LookY = Look(LookY),
            Held = held, Pressed = pressed, Triggers = triggers
        };
    }
}
