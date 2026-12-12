using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;

namespace Sanzen.World;

/// <summary>
/// Il registro dei fotogrammi lenti (SNZ-105): un comando di prova, per capire da che cosa viene un blocco su un PC vero.
/// Una riga di testo per ogni fotogramma oltre <see cref="ThresholdMilliseconds"/>, in <see cref="FileName"/> nella
/// cartella data con <c>--saves-dir</c>, più una all'apertura della scena e una alla chiusura. Un fotogramma va dalla
/// fine dei <c>_Process</c> a quella dei seguenti: il disegno di ciò che si è appena deciso, poi la fisica e i nodi.
/// </summary>
public partial class SlowFrameLog : Node
{
    /// <summary>Il nome del nodo sotto la scena del luogo.</summary>
    public const string NodeName = "SlowFrameLog";

    public const string FileName = "fotogrammi-lenti.txt";

    // Di quante sfumature, al più, la riga di chiusura dice il fotogramma più lungo.
    private const int FadesKept = 20;

    private static readonly Performance.Monitor[] Pipelines =
    [
        Performance.Monitor.PipelineCompilationsCanvas,
        Performance.Monitor.PipelineCompilationsMesh,
        Performance.Monitor.PipelineCompilationsSurface,
        Performance.Monitor.PipelineCompilationsDraw,
        Performance.Monitor.PipelineCompilationsSpecialization,
    ];

    private readonly double[] _pipelines = new double[Pipelines.Length];
    private readonly double[] _compiled = new double[Pipelines.Length];
    private readonly int[] _collections = new int[3];
    private readonly List<double> _fades = [];
    private ThirdPersonCamera _camera = null!;
    private StreamWriter _file = null!;
    private long _opened;
    private long _last;
    private long _drawBegan;
    private double _drawMilliseconds;
    private double _longest;
    private double _pause;
    private long _frames;
    private long _slow;
    private int _fadeCount;
    private bool _hasDrawnFade;
    private Shown _shown;

    // Che cosa mostra il fotogramma che si sta per disegnare. FirstFade: il corpo si vede trasparente per la prima volta
    // da quando la scena è aperta. Entrando da una porta prima sparisce del tutto, e allora non si disegna.
    private readonly record struct Shown(float Distance, float Transparency, bool Preparing, bool FirstFade, Vector3 Place);

    /// <summary>Oltre quanti millisecondi un fotogramma è lento.</summary>
    public double ThresholdMilliseconds { get; set; } = 25;

    /// <summary>Un registro che scrive in coda al file di <paramref name="directory"/>; va aggiunto alla scena.</summary>
    public static SlowFrameLog Create(string directory, ThirdPersonCamera camera)
    {
        Directory.CreateDirectory(directory);
        return new SlowFrameLog
        {
            Name = NodeName,
            ProcessMode = ProcessModeEnum.Always,
            ProcessPriority = int.MaxValue, // dopo la camera
            _camera = camera,
            _file = new StreamWriter(Path.Combine(directory, FileName), append: true) { AutoFlush = true },
        };
    }

    public override void _Ready()
    {
        Write($"APERTURA {DateTime.Now:yyyy-MM-dd HH:mm:ss} rimedio={(_camera.PreparesFade ? "acceso" : "spento")} driver={RenderingServer.GetCurrentRenderingDriverName()} scheda=\"{RenderingServer.GetVideoAdapterName()}\" sincronia={DisplayServer.WindowGetVsyncMode()} cartella-motore=\"{OS.GetUserDataDir()}\" soglia-ms={ThresholdMilliseconds:0}");
        RenderingServer.FramePreDraw += OnDrawBegins;
        RenderingServer.FramePostDraw += OnDrawEnds;
        ReadCounters();
        Array.Clear(_compiled);
        _shown = Look();
        _opened = _last = Stopwatch.GetTimestamp();
    }

    public override void _Process(double delta)
    {
        var now = Stopwatch.GetTimestamp();
        var milliseconds = Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds;
        var (gen0, gen1, gen2) = (_collections[0], _collections[1], _collections[2]);
        var pauseBefore = _pause;
        ReadCounters();
        _frames++;
        _longest = Math.Max(_longest, milliseconds);
        WatchFade(milliseconds);

        if (milliseconds > ThresholdMilliseconds)
        {
            _slow++;
            Write($"LENTO t={Stopwatch.GetElapsedTime(_opened, now).TotalSeconds:0.00}s ms={milliseconds:0.0} disegno-ms={_drawMilliseconds:0.0} pipeline[{Describe(_compiled)}] gc={_collections[0] - gen0}/{_collections[1] - gen1}/{_collections[2] - gen2} gc-ms={_pause - pauseBefore:0.0} camera-m={_shown.Distance:0.00} trasparenza={_shown.Transparency:0.00} sfumatura={_fadeCount} prima-volta-trasparente={(_shown.FirstFade ? "si" : "no")} preparazione={(_shown.Preparing ? "si" : "no")} posto=({_shown.Place.X:0.0}; {_shown.Place.Z:0.0})");
        }

        _drawMilliseconds = 0;
        _shown = Look();

        // La scrittura di questa riga non conta nel fotogramma dopo.
        _last = milliseconds > ThresholdMilliseconds ? Stopwatch.GetTimestamp() : now;
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= OnDrawBegins;
        RenderingServer.FramePostDraw -= OnDrawEnds;
        var fades = string.Join(" ", _fades.Select((longest, index) => string.Create(CultureInfo.InvariantCulture, $"{index + 1}:{longest:0.0}")));
        Write($"CHIUSURA secondi={Stopwatch.GetElapsedTime(_opened).TotalSeconds:0} fotogrammi={_frames} lenti={_slow} piu-lungo-ms={_longest:0.0} sfumature={_fadeCount} piu-lungo-ms-di-ogni-sfumatura[{fades}] pipeline-in-tutto[{Describe(_pipelines)}]");
        _file.Dispose();
    }

    private static string Describe(double[] counts) => string.Create(CultureInfo.InvariantCulture,
        $"canvas={counts[0]:0} mesh={counts[1]:0} surface={counts[2]:0} draw={counts[3]:0} specialization={counts[4]:0}");

    private void OnDrawBegins() => _drawBegan = Stopwatch.GetTimestamp();

    private void OnDrawEnds() => _drawMilliseconds += Stopwatch.GetElapsedTime(_drawBegan).TotalMilliseconds;

    private Shown Look()
    {
        var (transparency, preparing) = (_camera.BodyTransparency, _camera.IsPreparingFade);
        var fades = transparency > 0f && !preparing;
        if (fades && (_shown.Transparency <= 0f || _shown.Preparing))
        {
            _fadeCount++;
            if (_fades.Count < FadesKept)
            {
                _fades.Add(0);
            }
        }

        var first = fades && transparency < 1f && !_hasDrawnFade;
        _hasDrawnFade |= first;
        return new Shown(_camera.DistanceFromHead, transparency, preparing, first, _camera.GlobalPosition);
    }

    private void WatchFade(double milliseconds)
    {
        if (_shown.Transparency > 0f && !_shown.Preparing && _fadeCount <= FadesKept)
        {
            _fades[^1] = Math.Max(_fades[^1], milliseconds);
        }
    }

    // I monitor contano dall'avvio del gioco: qui diventano quelli del fotogramma.
    private void ReadCounters()
    {
        for (var i = 0; i < Pipelines.Length; i++)
        {
            var count = Performance.GetMonitor(Pipelines[i]);
            _compiled[i] = count - _pipelines[i];
            _pipelines[i] = count;
        }

        for (var generation = 0; generation < _collections.Length; generation++)
        {
            _collections[generation] = GC.CollectionCount(generation);
        }

        _pause = GC.GetTotalPauseDuration().TotalMilliseconds;
    }

    private void Write(FormattableString line) => _file.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
