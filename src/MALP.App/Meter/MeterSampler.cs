// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using Sgc.Core;

namespace MALP.App.Meter;

/// <summary>What the meter knows after a sample. Rates are bytes a second, totals bytes since MALP started.</summary>
/// <param name="AdapterId">The adapter measured, or '' before the first one.</param>
/// <param name="AdapterName">Its name in Windows.</param>
/// <param name="Connected">Whether that adapter was read this time.</param>
/// <param name="Down">Download now.</param>
/// <param name="Up">Upload now.</param>
/// <param name="TotalDown">Downloaded on the adapters measured.</param>
/// <param name="TotalUp">Uploaded on the adapters measured.</param>
/// <param name="DownHistory">The last <see cref="MeterSampler.HistoryLength"/> download rates, oldest first.</param>
/// <param name="UpHistory">The same for upload.</param>
internal sealed record MeterReading(string AdapterId, string AdapterName, bool Connected, double Down, double Up, double TotalDown, double TotalUp, IReadOnlyList<double> DownHistory, IReadOnlyList<double> UpHistory);

/// <summary>
/// Turns the adapters' byte counts into rates. Only one adapter is shown at a time, so traffic that passes through a VPN or virtual adapter and then the real one is counted once. One caller at a time.
/// </summary>
/// <param name="counters">The adapters and their counts.</param>
/// <param name="clock">For tests: the time, on a clock that only goes forward and counts while the PC sleeps. <see cref="Stopwatch"/> if omitted, which is such a clock.</param>
internal sealed class MeterSampler(IAdapterCounters counters, Func<TimeSpan>? clock = null)
{
    /// <summary>The time between samples.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    /// <summary>The samples kept: 40 seconds of them.</summary>
    public const int HistoryLength = 80;

    /// <summary>A longer time since the last sample (the PC slept) starts the counting again, with no rate for the gap.</summary>
    internal static readonly TimeSpan LongestGap = TimeSpan.FromSeconds(5);

    /// <summary>How long a list of adapters is used before it is made again.</summary>
    internal static readonly TimeSpan ListAge = TimeSpan.FromSeconds(10);

    /// <summary>Less time than this since the last sample is too little to tell a rate from: one packet would look like a rush. It comes up when a slow listing makes a sample late.</summary>
    internal static readonly TimeSpan ShortestTime = TimeSpan.FromMilliseconds(100);

    private const double ScoreKept = 0.85;

    private readonly Func<TimeSpan> _clock = clock ?? (() => Stopwatch.GetElapsedTime(0));
    private readonly double[] _down = new double[HistoryLength];
    private readonly double[] _up = new double[HistoryLength];
    private Dictionary<string, Tracked> _tracked = [];
    private IReadOnlyList<Adapter> _adapters = [];
    private TimeSpan? _listedAt;
    private TimeSpan? _last;
    private string _picked = "";
    private string _pickedName = "";
    private double _totalDown;
    private double _totalUp;

    /// <summary>The adapters that are up, as last listed: what a person can choose from.</summary>
    public IReadOnlyList<Adapter> Adapters => _adapters;

    /// <summary>Reads the counts and works out the rates since the last call.</summary>
    /// <param name="chosen">The chosen adapter's id, or <see cref="MeterSettings.BusiestAdapter"/>.</param>
    /// <returns>The reading. Null when this call only set the starting counts (the first one, and one after a gap), and when it came too soon after the last.</returns>
    public MeterReading? Sample(string chosen)
    {
        TimeSpan now = _clock();
        if (_last is { } previous && now > previous && now - previous < ShortestTime) { return null; }   // the next call covers this time too
        if (IsGap(now) || _listedAt is not { } listed || now - listed >= ListAge)
        {
            _adapters = counters.List();
            _listedAt = now;
            now = _clock();   // listing takes time, and the counts are read after it
        }
        bool starting = IsGap(now);
        double seconds = _last is { } last ? (now - last).TotalSeconds : 0;

        Dictionary<string, Tracked> fresh = [];
        foreach (string id in Readable(chosen))
        {
            if (counters.Read(id) is not { } counts) { _listedAt = null; continue; }   // it has gone: list them again next time
            Tracked? before = _tracked.GetValueOrDefault(id);
            if (starting || before is null) { fresh[id] = new Tracked(counts, 0, 0, before?.Score ?? 0); continue; }
            long down = Math.Max(0, counts.Received - before.Counts.Received);
            long up = Math.Max(0, counts.Sent - before.Counts.Sent);
            fresh[id] = new Tracked(counts, down, up, (before.Score * ScoreKept) + down + up);
        }
        _tracked = fresh;
        _last = now;   // with the counts, so a sample that fails leaves both as they were
        if (starting) { return null; }

        Pick(chosen);
        double downNow = 0, upNow = 0;
        bool connected = _tracked.TryGetValue(_picked, out Tracked? picked);
        if (connected)
        {
            downNow = picked!.Down / seconds;
            upNow = picked.Up / seconds;
            _totalDown += picked.Down;
            _totalUp += picked.Up;
        }
        Push(_down, downNow);
        Push(_up, upNow);
        return new MeterReading(_picked, _pickedName, connected, downNow, upNow, _totalDown, _totalUp, [.. _down], [.. _up]);
    }

    private bool IsGap(TimeSpan now) => _last is not { } last || now <= last || now - last > LongestGap;

    private IEnumerable<string> Readable(string chosen) =>
        MeterAdapters.Select([.. _adapters.Select(a => new MeterAdapter(a.Id, a.Gateway))], chosen).Select(a => a.Id);

    // the chosen adapter while it is there; else the busiest, and the one before while nothing moves
    private void Pick(string chosen)
    {
        string best = "";
        double bestScore = -1;
        if (_tracked.ContainsKey(chosen)) { best = chosen; }
        else
        {
            foreach (Adapter a in _adapters)   // in Windows' order, so equal scores always give the same one
            {
                if (_tracked.TryGetValue(a.Id, out Tracked? t) && t.Score > bestScore) { best = a.Id; bestScore = t.Score; }
            }
            if (bestScore <= 0 && _tracked.ContainsKey(_picked)) { best = _picked; }
        }
        if (best.Length == 0) { return; }
        _picked = best;
        _pickedName = _adapters.FirstOrDefault(a => a.Id == best)?.Name ?? _pickedName;
    }

    private static void Push(double[] history, double value)
    {
        Array.Copy(history, 1, history, 0, history.Length - 1);
        history[^1] = value;
    }

    private sealed record Tracked(ByteCounts Counts, long Down, long Up, double Score);
}
