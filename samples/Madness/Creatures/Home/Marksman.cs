using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A small warm animal with a stick that burns. He aims for a second, and what he aims at is where one was half a second ago.</summary>
internal sealed class Marksman(Person man)
{
    private int _wait = 150, _aim; private Vector3 _mark;
    public Person Man { get; } = man;
    /// <summary>Seconds between two shots.</summary>
    public float Rests { get; set; } = 2.4f;
    /// <summary>He aims now: from 0 to 1 until the shot.</summary>
    public float Aims => _aim is > 0 and <= Shot ? _aim / (float)Shot : 0;
    private const int Shot = 66;

    public void Tick(World world)
    {
        var hero = world.Hero; var gun = Man.Feet + new Vector3(0, 1.45f, 0); var body = hero.Feet + new Vector3(0, 1.35f, 0); float far = Length(body - gun);
        if (_aim == 0) { if (--_wait <= 0 && far < 38 && world.Level.Sees(gun, body)) { _aim = 1; _mark = body; Man.Stop(); Man.Act("aim"); world.Say("bolt", gun, default, 1, Man.Id, "rifle"); } return; }
        _aim++; if (_aim < Shot - 9) _mark = Exact.Lerp(_mark, body, .22f); Man.Look(_mark - gun, .2);
        if (_aim == Shot)
        {
            var way = Scale(_mark - gun, 1 / MathF.Max(.1f, Length(_mark - gun))); Man.Act("shoot"); world.Say("shot", gun + Scale(way, .6f), way, 1, Man.Id, "rifle"); var to = body - gun; float along = Dot(to, way), miss = Length(to - Scale(way, along));
            if (along > 0 && miss < .55f && world.Level.Sees(gun, body)) world.Wound(.24f, gun, 3); else world.Say("whizz", hero.Eye, way, 1, Man.Id, "rifle");
        }
        if (_aim > Shot + 24) { _aim = 0; _wait = (int)(Rests * 60); Man.Act("load"); }
    }
}
