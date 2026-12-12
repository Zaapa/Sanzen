using System;
using Godot;

namespace Sanzen.Tests;

/// <summary>Quanto alloca .NET nel filo principale, in media, fra un fotogramma e il seguente (SNZ-105).</summary>
public partial class AllocationProbe : Node
{
    private long _start;
    private long _frames;

    public double BytesPerFrame => (GC.GetAllocatedBytesForCurrentThread() - _start) / (double)Math.Max(1, _frames);

    public override void _Process(double delta)
    {
        if (_start == 0)
        {
            // Dal secondo fotogramma: il primo ha ancora ciò che costa aggiungere il nodo.
            _start = GC.GetAllocatedBytesForCurrentThread();
            return;
        }

        _frames++;
    }
}
