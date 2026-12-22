// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Net.NetworkInformation;
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>The timer that drives the sampler, and the reader of the real adapters.</summary>
public sealed class MeterTimerTests
{
    [Fact]
    public async Task AFailedSampleIsReportedAndTheNextOneIsTaken()
    {
        FailsOnce counters = new();
        TaskCompletionSource<MeterReading> read = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> errors = [];
        MeterTimer timer = new(new MeterSampler(counters), () => MeterSettings.BusiestAdapter, (where, _) => errors.Add(where), TimeSpan.FromMilliseconds(10));
        timer.Sampled += r => read.TrySetResult(r);
        timer.Start();
        MeterReading reading = await read.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await timer.DisposeAsync();
        Assert.True(reading.Connected);
        Assert.Equal(["reading the network adapters"], errors);
    }

    [Fact]
    public async Task AListenerThatFailsIsNotCalledAnAdapterFault()
    {
        FailsOnce counters = new();
        TaskCompletionSource<string> told = new(TaskCreationOptions.RunContinuationsAsynchronously);
        MeterTimer timer = new(new MeterSampler(counters), () => MeterSettings.BusiestAdapter, (where, _) => { if (where != "reading the network adapters") { told.TrySetResult(where); } }, TimeSpan.FromMilliseconds(10));
        timer.Sampled += _ => throw new InvalidOperationException("made up");
        timer.Start();
        Assert.Equal("passing on a reading", await told.Task.WaitAsync(TimeSpan.FromSeconds(30)));
        await timer.DisposeAsync();
    }

    [Fact]
    public async Task NothingIsSampledAfterItStops()
    {
        FailsOnce counters = new();
        MeterTimer timer = new(new MeterSampler(counters), () => MeterSettings.BusiestAdapter, (_, _) => { }, TimeSpan.FromMilliseconds(1));
        timer.Start();
        await timer.DisposeAsync();
        int reads = counters.Reads;
        await Task.Delay(50);
        Assert.Equal(reads, counters.Reads);
    }

    [Fact]
    public void TheRealAdaptersAreListedAndRead()
    {
        WindowsAdapterCounters counters = new();
        bool anyRead = false;
        foreach (Adapter adapter in counters.List())
        {
            Assert.NotEqual("", adapter.Name);
            if (counters.Read(adapter.Id) is { } counts)   // null when it went that moment
            {
                Assert.True(counts.Received >= 0 && counts.Sent >= 0);
                anyRead = true;
            }
        }
        Assert.True(anyRead || !NetworkInterface.GetIsNetworkAvailable());
        Assert.Null(counters.Read("no such adapter"));
    }

    private sealed class FailsOnce : IAdapterCounters
    {
        private bool _failed;

        public int Reads { get; private set; }

        public IReadOnlyList<Adapter> List() => [new Adapter("eth", "Ethernet", true)];

        public ByteCounts? Read(string id)
        {
            Reads++;
            if (_failed) { return new ByteCounts(Reads, Reads); }
            _failed = true;
            throw new InvalidOperationException("made up");
        }
    }
}
