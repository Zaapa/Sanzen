using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sanzen.Tests.Net;

/// <summary>
/// Parametri di un processo della prova, dagli argomenti dopo <c>--</c> nella forma
/// <c>--chiave=valore</c>. Li scrive strumenti/test-net: porte e cartelle vengono da li'.
/// </summary>
public sealed class ProbeOptions
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public ProbeOptions(IEnumerable<string> args)
    {
        foreach (var arg in args)
        {
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var equals = arg.IndexOf('=', StringComparison.Ordinal);
            if (equals < 0)
            {
                _values[arg[2..]] = "true";
            }
            else
            {
                _values[arg[2..equals]] = arg[(equals + 1)..];
            }
        }
    }

    public string Get(string key, string fallback) => _values.TryGetValue(key, out var value) ? value : fallback;

    public string Require(string key) => _values.TryGetValue(key, out var value)
        ? value
        : throw new ArgumentException($"Manca il parametro --{key}=...");

    public int GetInt(string key, int fallback) =>
        _values.TryGetValue(key, out var value) ? int.Parse(value, CultureInfo.InvariantCulture) : fallback;

    public int RequireInt(string key) => int.Parse(Require(key), CultureInfo.InvariantCulture);
}
