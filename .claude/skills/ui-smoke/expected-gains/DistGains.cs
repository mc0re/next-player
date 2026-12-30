using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using AudioChannelLibrary;
using Common;
using PlayerTests;

[assembly: AssemblyProduct("DistGains")]

// Static 3D gains of the distance-based model per output, read from PositionCoefficientGenerator.Generate: per source
// channel the sum over the modifiers, and the delay of each modifier. No sound, no player.
public static class DistGains
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    class Layout
    {
        public string Name;
        public string Links;
        public double[][] Pos;
        public string[] Names;
        public double[] Volumes;
        public double[] Delays;
        public Room3D Room;
    }

    static TestAudioEnvironmentStorage Create(Layout l)
    {
        var env = new TestAudioEnvironmentStorage(l.Links);
        for (var i = 0; i < l.Pos.Length; i++)
        {
            env.Physical[i].X = l.Pos[i][0];
            env.Physical[i].Y = l.Pos[i][1];
            env.Physical[i].Z = l.Pos[i][2];
            if (l.Volumes != null) env.Physical[i].Volume = (float)l.Volumes[i];
            if (l.Delays != null) env.Physical[i].Delay = (float)l.Delays[i];
        }
        env.SetRoom(l.Room);
        return env;
    }

    static double Falloff = 12;

    static Room3D Room(double aud = 0) => new Room3D
    {
        XLeft = 1, XRight = 1, YFront = 1, YBack = 1, ZAbove = 1, ZBelow = 0,
        AudienceLeft = aud, AudienceRight = aud, AudienceFront = aud, AudienceBack = aud,
        DistanceFalloff = Falloff
    };

    // Per output: coefficient per source channel (summed over modifiers) and the delays of the modifiers
    static List<Tuple<double[], double[]>> Read(TestAudioEnvironmentStorage env, int outputs, int channels, double x, double y, double z)
    {
        var info = new AudioPlaybackInfo { Volume = 1, X = (float)x, Y = (float)y, Z = (float)z, PanningModel = PanningModels.Coordinates };
        var gen = new PositionCoefficientGeneratorFactory(env.LastLogicalChannel, env, channels).Create(info);
        var res = new List<Tuple<double[], double[]>>();

        for (var i = 0; i < outputs; i++)
        {
            var mods = gen.Generate(env.Physical[i].Channel);
            var coefs = Enumerable.Range(0, channels).Select(c => mods.Sum(m => (double)m.get_Volume(c))).ToArray();
            var delays = mods.Select(m => (double)m.Delay).ToArray();
            res.Add(Tuple.Create(coefs, delays));
        }

        return res;
    }

    static void Row(Layout l, TestAudioEnvironmentStorage env, int channels, double x, double y, double z, string note = "")
    {
        var r = Read(env, l.Pos.Length, channels, x, y, z);
        var cells = new List<string>();
        var power = new double[channels];

        foreach (var o in r)
        {
            for (var c = 0; c < channels; c++) power[c] += o.Item1[c] * o.Item1[c];
            var txt = string.Join("/", o.Item1.Select(g => g.ToString("0.000", Inv)));
            var maxDelay = o.Item2.Length == 0 ? 0 : o.Item2.Max();
            if (maxDelay > 0.05) txt += "@" + string.Join("/", o.Item2.Select(d => d.ToString("0.0", Inv)));
            cells.Add(txt.PadLeft(channels == 1 ? 11 : 13));
        }

        Console.WriteLine(string.Format(Inv, "  ({0,6:0.###},{1,6:0.###},{2,4:0.##}) | {3} | pow {4} {5}",
            x, y, z, string.Join(" ", cells), string.Join("/", power.Select(p => Math.Sqrt(p).ToString("0.000", Inv))), note));
    }

    static void Header(Layout l, int channels)
    {
        Console.WriteLine();
        Console.WriteLine($"== {l.Name} ({(channels == 1 ? "mono" : "stereo: L/R coefficient per output")})");
        Console.WriteLine("  position              | " + string.Join(" ", l.Names.Select(n => n.PadLeft(channels == 1 ? 11 : 13))) + " | root of power sum per channel");
    }

    // Smoke: mono tone 0.7071 peak; stereo file L 441 Hz at 0.7071, R 882 Hz at 0.3536
    static void Smoke(string item, TestAudioEnvironmentStorage env, int outputs, int channels, double x, double y, double z)
    {
        var r = Read(env, outputs, channels, x, y, z);
        var cells = r.Select(o =>
        {
            double peak, rms;
            if (channels == 1) { peak = 0.7071 * Math.Abs(o.Item1[0]); rms = 0.5 * Math.Abs(o.Item1[0]); }
            else
            {
                peak = 0.7071 * Math.Abs(o.Item1[0]) + 0.3536 * Math.Abs(o.Item1[1]);
                rms = Math.Sqrt(Math.Pow(0.5 * o.Item1[0], 2) + Math.Pow(0.25 * o.Item1[1], 2));
            }
            var d = o.Item2.Length == 0 ? "" : " d" + string.Join("/", o.Item2.Select(v => v.ToString("0.0", Inv)));
            return peak < 0.01 ? "0" + d : peak.ToString("0.0000", Inv) + "/" + rms.ToString("0.0000", Inv) + d;
        });
        Console.WriteLine($"  | {item} | {string.Join(" | ", cells)} |");
    }

    public static void Main(string[] args)
    {
        Falloff = args.Length > 0 ? double.Parse(args[0], Inv) : 12;
        Console.WriteLine($"######## Distance fall-off {Falloff} dB");
        AudioPhysicalChannel.AudioInterfaceTypeList.Clear();
        AudioPhysicalChannel.AudioInterfaceTypeList.Add(new TypeImplementationInfo { Name = "Test mono", ImplementingType = typeof(TestMonoOutputInterface) });
        InterfaceMapper.SetType<IAudioOutputInterface, TestMonoOutputInterface>();
        InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig());

        var corners = new[] { new[] { -1.0, 1, 0 }, new[] { 1.0, 1, 0 }, new[] { -1.0, -1, 0 }, new[] { 1.0, -1, 0 } };
        var cornerNames = new[] { "FL", "FR", "BL", "BR" };
        var lr4 = "1:0:++|-1,+|-1;1:0:++|1,+|1;1:0:++|-1,+|-1;1:0:++|1,+|1";

        var quad = new Layout { Name = "Four corners, room 1 m each way, audience a point", Links = lr4, Pos = corners, Names = cornerNames, Room = Room() };
        var env = Create(quad);
        Header(quad, 1);
        Row(quad, env, 1, 0, 0, 0, "centre");
        foreach (var e in new[] { 0.001, 0.01, 0.1, 0.3 }) Row(quad, env, 1, e, e, 0, "towards FR");
        Row(quad, env, 1, 0, 1, 0, "front wall");
        Row(quad, env, 1, -1, 0, 0, "left wall");
        Console.WriteLine("  -- sweep FL to FR along the front wall, dB steps between neighbours");
        foreach (var x in new[] { -1.0, -0.9, -0.75, -0.5, -0.25, 0.0 }) Row(quad, env, 1, x, 1, 0);
        Row(quad, env, 1, -1, 1, 0, "at FL");
        Row(quad, env, 1, -0.95, 0.95, 0, "near FL");
        Console.WriteLine("  -- sweep along y = 0.4 across the former diagonal FL-BR (crossing at x = -0.4)");
        foreach (var x in new[] { -0.6, -0.41, -0.4, -0.39, -0.2, 0.0 }) Row(quad, env, 1, x, 0.4, 0);
        Console.WriteLine("  -- height");
        Row(quad, env, 1, 0, 0, 0.5, "above centre");
        Row(quad, env, 1, 0, 0, 1, "ceiling centre");
        Row(quad, env, 1, 0.01, 0.01, 1, "ceiling, beside centre");
        foreach (var x in new[] { -0.41, -0.39 }) Row(quad, env, 1, x, 0.4, 1, "z 1, across the former diagonal");
        Console.WriteLine("  -- outside");
        Row(quad, env, 1, 0, 2, 0, "outside front");
        Row(quad, env, 1, -2, 0, 0, "outside left");
        Row(quad, env, 1, 3, 3, 0, "far outside");

        var quadAud = new Layout { Name = "Four corners, audience +-0.5", Links = lr4, Pos = corners, Names = cornerNames, Room = Room(0.5) };
        env = Create(quadAud);
        Header(quadAud, 1);
        foreach (var p in new[] { new[] { 0.0, 0 }, new[] { 0.3, 0.3 }, new[] { 0.3, 0 }, new[] { 0.0, 2 } }) Row(quadAud, env, 1, p[0], p[1], 0);

        var five = new Layout
        {
            Name = "Five outputs: FL, FC, FR, BL, BR",
            Links = "1;1;1;1;1",
            Pos = new[] { new[] { -1.0, 1, 0 }, new[] { 0.0, 1, 0 }, new[] { 1.0, 1, 0 }, new[] { -1.0, -1, 0 }, new[] { 1.0, -1, 0 } },
            Names = new[] { "FL", "FC", "FR", "BL", "BR" }, Room = Room()
        };
        env = Create(five);
        Header(five, 1);
        foreach (var p in new[] { new[] { 0.0, 0 }, new[] { 0.0, 1 }, new[] { 0.01, 0.01 }, new[] { 0.0, -0.5 } }) Row(five, env, 1, p[0], p[1], 0);

        var cube = new Layout
        {
            Name = "Eight outputs: four corners on the floor and four at 1 m",
            Links = "1;1;1;1;1;1;1;1",
            Pos = new[] {
                new[] { -1.0, 1, 0 }, new[] { 1.0, 1, 0 }, new[] { -1.0, -1, 0 }, new[] { 1.0, -1, 0 },
                new[] { -1.0, 1, 1 }, new[] { 1.0, 1, 1 }, new[] { -1.0, -1, 1 }, new[] { 1.0, -1, 1 } },
            Names = new[] { "FL", "FR", "BL", "BR", "FLhi", "FRhi", "BLhi", "BRhi" }, Room = Room()
        };
        env = Create(cube);
        Header(cube, 1);
        foreach (var p in new[] { new[] { 0.0, 0, 0 }, new[] { 0.0, 0, 0.5 }, new[] { 0.0, 0, 1 }, new[] { -1.0, 1, 0.5 }, new[] { -1.0, 1, 1 } }) Row(cube, env, 1, p[0], p[1], p[2]);

        var pair = new Layout
        {
            Name = "Two outputs L/R at (-1, 1) and (1, 1), links L/R",
            Links = "1:0:++|-1,+|-1;1:0:++|1,+|1",
            Pos = new[] { new[] { -1.0, 1, 0 }, new[] { 1.0, 1, 0 } },
            Names = new[] { "L", "R" }, Room = Room()
        };
        env = Create(pair);
        Header(pair, 2);
        foreach (var x in new[] { -1.0, -0.5, 0.0, 0.5, 1.0 }) Row(pair, env, 2, x, 1, 0);
        Row(pair, env, 2, 0, 0, 0, "centre of the room");
        foreach (var w in new[] { 0.0, 0.215, 2.0 })
        {
            var rw = Room(); rw.StereoWidth = w;
            var pw = new Layout { Name = $"Same, stereo width {w} m", Links = pair.Links, Pos = pair.Pos, Names = pair.Names, Room = rw };
            var ew = Create(pw);
            Header(pw, 2);
            foreach (var x in new[] { -0.5, 0.0 }) Row(pw, ew, 2, x, 1, 0);
        }

        // Smoke expectations
        Console.WriteLine();
        Console.WriteLine("== Smoke expectations (peak/RMS, 'dA/B' = the delays of the modifiers in ms)");
        var e2 = Create(new Layout { Links = "1:0:++|-1,+|-1;1:0:++|1,+|1", Pos = new[] { new[] { -1.0, 0, 0 }, new[] { 1.0, 0, 0 } }, Room = Room() });
        Console.WriteLine("  Output levels 2 (Left | Right)");
        Smoke("H at left output (-1, 0, 0)", e2, 2, 1, -1, 0, 0);
        Smoke("H front right (0.5, 1, 0)", e2, 2, 1, 0.5, 1, 0);
        Smoke("H centre (0, 0, 0)", e2, 2, 1, 0, 0, 0);
        Smoke("K stereo 3D left front (-0.5, 0.5, 0)", e2, 2, 2, -0.5, 0.5, 0);
        Smoke("K stereo 3D front (0, 1, 0)", e2, 2, 2, 0, 1, 0);

        var e3 = Create(new Layout
        {
            Links = "1:0:++|-1,+|-1;1:0:++|1,+|1;1:0:++|-1,+|-1;1:0:++|0,+|1",
            Pos = corners, Volumes = new[] { 1.0, 1, 0.5, 1 }, Delays = new[] { 0.0, 0, 0, 500 }, Room = Room()
        });
        Console.WriteLine("  Output levels 3 (Front left | Front right | Back left | Back right)");
        Smoke("P stereo 3D back (0, -1, 0)", e3, 4, 2, 0, -1, 0);
        Smoke("P 3D centre (0, 0, 0)", e3, 4, 1, 0, 0, 0);
        Smoke("P 3D front (0, 1, 0)", e3, 4, 1, 0, 1, 0);
        Smoke("P 3D left wall (-1, 0, 0)", e3, 4, 1, -1, 0, 0);
        Smoke("P 3D above front left (-1, 1, 1)", e3, 4, 1, -1, 1, 1);
        Smoke("P 3D outside front (0, 2, 0)", e3, 4, 1, 0, 2, 0);
        Smoke("P 3D outside left (-2, 0, 0)", e3, 4, 1, -2, 0, 0);

        var e4 = Create(new Layout { Links = "1:0:++|0,+|0", Pos = new[] { new[] { 0.0, 1, 0 } }, Room = Room() });
        Console.WriteLine("  Output levels 4 (Mono)");
        Smoke("Q stereo 3D outside front (0, 2, 0)", e4, 1, 2, 0, 2, 0);
    }
}
