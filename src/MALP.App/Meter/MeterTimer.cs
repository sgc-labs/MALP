// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
namespace MALP.App.Meter;

/// <summary>
/// Samples every <see cref="MeterSampler.Interval"/> on a background thread, so listing the adapters never holds up a window. A sample still running when the next is due makes that one wait.
/// </summary>
internal sealed class MeterTimer : IAsyncDisposable
{
    private readonly MeterSampler _sampler;
    private readonly Func<string> _chosen;
    private readonly Action<string, Exception> _logError;
    private readonly PeriodicTimer _timer;
    private Task _running = Task.CompletedTask;

    /// <param name="sampler">Used by this timer alone from now on.</param>
    /// <param name="chosen">The chosen adapter's id. Called on the background thread.</param>
    /// <param name="logError">Told where and why when a sample, or what listens to it, fails. The next one is still taken.</param>
    /// <param name="interval">For tests; <see cref="MeterSampler.Interval"/> if omitted.</param>
    public MeterTimer(MeterSampler sampler, Func<string> chosen, Action<string, Exception> logError, TimeSpan? interval = null)
    {
        _sampler = sampler;
        _chosen = chosen;
        _logError = logError;
        _timer = new PeriodicTimer(interval ?? MeterSampler.Interval);
    }

    /// <summary>A reading, on the background thread.</summary>
    public event Action<MeterReading>? Sampled;

    /// <summary>Starts sampling. Called once.</summary>
    public void Start() => _running = Task.Run(RunAsync);

    /// <summary>Stops, and waits for a sample that is running.</summary>
    public async ValueTask DisposeAsync()
    {
        _timer.Dispose();
        await _running.ConfigureAwait(false);
    }

    private async Task RunAsync()
    {
        do
        {
            MeterReading? reading = null;
#pragma warning disable CA1031 // one failed sample must not end the meter
            try { reading = _sampler.Sample(_chosen()); }
            catch (Exception e) { _logError("reading the network adapters", e); }
            try { if (reading is not null) { Sampled?.Invoke(reading); } }
            catch (Exception e) { _logError("passing on a reading", e); }
#pragma warning restore CA1031
        }
        while (await _timer.WaitForNextTickAsync().ConfigureAwait(false));
    }
}
