using System;
using System.Threading.Tasks;
using Godot;

namespace Sanzen.Tests;

/// <summary>Quanto alloca .NET nel filo principale in un numero fisso di fotogrammi (SNZ-105).</summary>
public partial class AllocationProbe : Node
{
    private const int FramesToCount = 120;

    private readonly TaskCompletionSource _finished = new();
    private long _start = -1;

    /// <summary>Finisce quando i fotogrammi sono passati. Intanto la prova non aspetta altro: anche aspettare alloca.</summary>
    public Task Finished => _finished.Task;

    public int Frames { get; private set; }

    /// <summary>I passi di fisica negli stessi fotogrammi: su un PC lento sono più di uno a fotogramma.</summary>
    public int Steps { get; private set; }

    public long Bytes { get; private set; }

    public override void _PhysicsProcess(double delta)
    {
        if (_start >= 0)
        {
            Steps++;
        }
    }

    public override void _Process(double delta)
    {
        if (_start < 0)
        {
            // Dal secondo fotogramma: il primo ha ancora ciò che costa aggiungere il nodo.
            _start = GC.GetAllocatedBytesForCurrentThread();
            return;
        }

        if (++Frames == FramesToCount)
        {
            Bytes = GC.GetAllocatedBytesForCurrentThread() - _start;
            SetProcess(false);
            SetPhysicsProcess(false);
            Callable.From(_finished.SetResult).CallDeferred();
        }
    }
}
