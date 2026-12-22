using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class WindTests
{
    [Fact]
    public void AGustReachesPlacesInTurnAtTheSpeedOfTheWind()
    {
        // The same gust passes a field, a hedge 12 units downwind and a tree 30 units downwind.
        var wind = new Vector2(6, 0);
        for (int tick = 0; tick < 600; tick += 7)
        {
            var field = WindField.Steady(wind, 1, tick / 60.0, seed: 3).At(new(4, 0, 9));
            var hedge = WindField.Steady(wind, 1, tick / 60.0 + 2, seed: 3).At(new(16, 0, 9));
            var tree = WindField.Steady(wind, 1, tick / 60.0 + 5, seed: 3).At(new(34, 5, 9));
            Assert.Equal(field.X, hedge.X, 3);
            Assert.Equal(field.X, tree.X, 3);
            Assert.Equal(0, field.Y);
        }
    }

    [Fact]
    public void GustsUseTheirRangeAndStayContinuousWhereTheyRepeat()
    {
        var wind = new WindField { Velocity = new(8, -6), Gusts = 1, Seed = 9 };
        float low = float.MaxValue, high = 0;
        for (int z = 0; z < 60; z++)
            for (int x = 0; x < 60; x++)
            {
                float speed = wind.At(new(x * 5, 0, z * 5)).Length();
                (low, high) = (MathF.Min(low, speed), MathF.Max(high, speed));
            }
        Assert.InRange(low, 4.999f, 6);
        Assert.InRange(high, 14, 15.001f);

        // One repeat of the pattern later, and a step across the wrap.
        double period = WindField.Period * 16.0;
        Assert.Equal(Vector2.Zero, WindField.Wrap(period, -period, 16));
        var before = wind with { Travel = WindField.Wrap(period - .01, 3, 16) };
        var after = wind with { Travel = WindField.Wrap(period + .01, 3, 16) };
        Assert.True(before.Travel.X > 1000 && after.Travel.X < 1);
        foreach (var p in (ReadOnlySpan<Vector3>)[new(1, 0, 2), new(-300, 0, 77), new(2000, 0, -5)])
            Assert.Equal(before.Gust(p), after.Gust(p), .01f);
        Assert.NotEqual(wind.Gust(new(1, 0, 2)), (wind with { Seed = 10 }).Gust(new(1, 0, 2)));
    }

    [Fact]
    public void TheTimelineCarriesGustsWithItsChangingWind()
    {
        var weather = new WeatherTimeline(4, new WeatherKey(60) { Wind = new(2, 0), Gusts = .5f },
            new WeatherKey(300) { Wind = new(8, -4), Gusts = 1 }, new WeatherKey(500) { Wind = new(0, 3), Gusts = 1 });
        double x = 0, z = 0;
        for (int tick = 0; tick < 900; tick++)
        {
            var wind = weather.Wind(tick);
            Assert.Equal((float)(x - Math.Floor(x / 1024) * 1024), wind.Travel.X, .01f);
            Assert.Equal((float)(z - Math.Floor(z / 1024) * 1024), wind.Travel.Y, .01f);
            var middle = weather.Wind(tick + .5).Velocity;
            (x, z) = (x + middle.X / 60, z + middle.Y / 60);
        }
        // A draw between ticks lies between them, and a fresh timeline agrees after a seek.
        Assert.Equal(new Vector2(5, -2), weather.Wind(180).Velocity);
        Assert.Equal(weather.Wind(777), new WeatherTimeline(4, weather.Keys.ToArray()).Wind(777));
        var conditions = weather.Conditions(400, new(30, 0, 8)).Wind;
        var here = weather.Wind(400).At(new(30, 0, 8));
        Assert.Equal(new Vector2(here.X, here.Z), conditions);
        Assert.NotEqual(conditions, weather.Conditions(400).Wind);
        Assert.Throws<ArgumentOutOfRangeException>(() => weather.Wind(-1));
    }

    [Fact]
    public void PlantsYieldToABodyAndRecover()
    {
        var contacts = new PlantContacts(1);
        var here = new Vector3(3, 0, 4);
        void Tick(bool touch)
        {
            if (touch) contacts.Touch(here, 1);
            contacts.Step();
        }
        Assert.Empty(contacts.At(here));
        for (int i = 0; i < 30; i++) Tick(true);
        var pressed = Assert.Single(contacts.At(here));
        Assert.Equal(new PlantContact(here, 1, 1), pressed);
        float last = 1, lowest = 0;
        for (int i = 0; i < 130; i++)
        {
            Tick(false);
            float between = contacts.At(here, .5f).FirstOrDefault().Strength, now = contacts.At(here).FirstOrDefault().Strength;
            Assert.InRange(MathF.Abs(now - last), 0, .08f);
            Assert.InRange(between, MathF.Min(now, last) - .01f, MathF.Max(now, last) + .01f);
            (last, lowest) = (now, MathF.Min(lowest, now));
        }
        // It springs a little past upright and then rests.
        Assert.InRange(lowest, -.2f, -.02f);
        Assert.Equal(0, contacts.Count);
    }

    [Fact]
    public void ContactsFollowAWalkStayWithinTheLimitAndRestore()
    {
        var contacts = new PlantContacts();
        for (int i = 0; i < 200; i++)
        {
            for (int body = 0; body < 12; body++) contacts.Touch(new(i * .1f, 0, body * 5), .8f);
            if (i == 190) contacts.Blast(new(17, 0, 3), 6);
            contacts.Step();
        }
        var eye = new Vector3(19, 2, 0);
        var drawn = contacts.At(eye, .25f);
        Assert.Equal(PlantContacts.Limit, drawn.Length);
        Assert.Contains(drawn, c => c.Radius > 1);
        Assert.True(Vector3.Distance(drawn[0].Position, eye) < 5);

        var copy = new PlantContacts();
        copy.Load(contacts.Save());
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(contacts.At(eye, .5f), copy.At(eye, .5f));
            contacts.Touch(new(20 + i * .1f, 0, 0), .8f);
            copy.Touch(new(20 + i * .1f, 0, 0), .8f);
            contacts.Step();
            copy.Step();
        }
        Assert.Throws<ArgumentException>(() => copy.Load([1, 2]));
        Assert.Throws<ArgumentException>(() => copy.Touch(new(float.NaN), 1));
    }

    [Fact]
    public void ScenesRejectWindTheShadersCannotRead()
    {
        static Scene With(WindField? wind, params PlantContact[] contacts) => new() { Wind = wind, PlantContacts = contacts };
        RenderGraph.ForScene(With(new() { Velocity = new(5, 0), Gusts = 1 }, new PlantContact(Vector3.Zero, 1, -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(With(new() { Velocity = new(float.NaN, 0) })));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(With(new() { Gusts = 2 })));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(With(new() { GustSize = 0 })));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(null, new PlantContact(Vector3.Zero, 0, 1))));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(With(null, new PlantContact[PlantContacts.Limit + 1])));
    }

    [Fact]
    public void TheUniformBlockKeepsThePreviousFrame()
    {
        var buffer = new WindBuffer();
        Scene At(float seconds) => new()
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 0, seconds), new(0, 1, 0, 1), default, default),
            Wind = WindField.Steady(new(5, 0), 1, seconds, seed: 12), PlantContacts = [new(new(1, 2, 3), 4, 5)],
        };
        buffer.Update(At(1));
        buffer.Submitted();
        buffer.Update(At(2));
        var data = buffer.Data;
        Assert.Equal(new Vector4(5, 0, 1, 16), data[0]);
        Assert.Equal(new Vector4(10, 0, 2, 12), data[1]);
        Assert.Equal((1f, new Vector4(1, 2, 3, 4), 5f), (data[2].X, data[3], data[35].X));
        Assert.Equal(new Vector4(5, 0, 1, 12), data[WindBuffer.Frame + 1]);
        // wind.glsl declares this many vectors.
        Assert.Equal(86, data.Length);
        buffer.Update(new Scene());
        Assert.Equal(new Vector4(0, 0, 0, 1), buffer.Data[0]);
    }
}
