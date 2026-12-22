// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>How byte counts become rates, and which adapter is shown.</summary>
public sealed class MeterSamplerTests
{
    private const string Auto = MeterSettings.BusiestAdapter;

    private readonly FakeCounters _pc = new();
    private readonly MeterSampler _sampler;
    private double _now = 100;

    public MeterSamplerTests() => _sampler = new MeterSampler(_pc, () => TimeSpan.FromSeconds(_now));

    [Fact]
    public void ATickGivesTheBytesASecond()
    {
        _pc.Add("eth");
        Assert.Null(Tick());
        _pc.Carry("eth", down: 1000, up: 50);
        MeterReading reading = Tick()!;
        Assert.Equal((2000.0, 100.0), (reading.Down, reading.Up));
        Assert.Equal(("eth", "Name of eth", true), (reading.AdapterId, reading.AdapterName, reading.Connected));
    }

    [Theory]
    [InlineData(2, 500)]
    [InlineData(5, 200)]
    public void TheRateUsesTheTimeThatPassed(double seconds, double expected)
    {
        _pc.Add("eth");
        Tick();
        _pc.Carry("eth", 1000, 0);
        Assert.Equal(expected, Tick(seconds: seconds)!.Down);
    }

    [Theory]
    [InlineData(5.001)]
    [InlineData(0)]
    [InlineData(-1)]
    public void AGapOnlyStartsTheCountingAgain(double seconds)
    {
        _pc.Add("eth");
        Tick();
        _pc.Carry("eth", 1000, 0);
        Tick();
        _pc.Carry("eth", 9_000_000, 9_000_000);
        Assert.Null(Tick(seconds: seconds));
        _pc.Carry("eth", 10, 0);
        MeterReading after = Tick()!;
        Assert.Equal(20.0, after.Down);
        Assert.Equal(1010.0, after.TotalDown);
        Assert.Equal([2000.0, 20.0], after.DownHistory.TakeLast(2));
    }

    [Fact]
    public void ACountThatFellGivesNothing()
    {
        _pc.Add("eth", received: 5000, sent: 5000);
        Tick();
        _pc.Set("eth", 10, 6000);
        MeterReading reading = Tick()!;
        Assert.Equal((0.0, 2000.0), (reading.Down, reading.Up));
        Assert.Equal((0.0, 1000.0), (reading.TotalDown, reading.TotalUp));
    }

    [Fact]
    public void CountsPast32BitsAreReadWhole()
    {
        _pc.Add("eth", received: uint.MaxValue - 10L);
        Tick();
        _pc.Carry("eth", 1000, 0);
        Assert.Equal(2000.0, Tick()!.Down);
    }

    [Fact]
    public void OnlyAdaptersWithAGatewayAreRead()
    {
        _pc.Add("eth");
        _pc.Add("virtual", gateway: false);
        Tick();
        _pc.Carry("virtual", 9000, 0);
        _pc.Carry("eth", 10, 0);
        Assert.Equal("eth", Tick()!.AdapterId);
        Assert.DoesNotContain("virtual", _pc.WasRead);
    }

    [Fact]
    public void WithNoGatewayAnywhereAllAreRead()
    {
        _pc.Add("a", gateway: false);
        _pc.Add("b", gateway: false);
        Tick();
        _pc.Carry("b", 10, 0);
        Assert.Equal("b", Tick()!.AdapterId);
    }

    [Fact]
    public void TheChosenAdapterIsShownWithoutAGatewayAndWhenQuieter()
    {
        _pc.Add("eth");
        _pc.Add("virtual", gateway: false);
        Tick(chosen: "virtual");
        _pc.Carry("eth", 9000, 0);
        _pc.Carry("virtual", 10, 0);
        MeterReading reading = Tick(chosen: "virtual")!;
        Assert.Equal(("virtual", 20.0), (reading.AdapterId, reading.Down));
    }

    [Fact]
    public void AChosenAdapterThatIsNotThereGivesTheBusiest()
    {
        _pc.Add("eth");
        Tick(chosen: "gone");
        Assert.Equal("eth", Tick(chosen: "gone")!.AdapterId);
    }

    [Fact]
    public void TheBusiestIsTheOneWithTheHighestScore()
    {
        _pc.Add("eth");
        _pc.Add("wifi");
        Tick();
        _pc.Carry("eth", 1000, 0);
        Assert.Equal("eth", Tick()!.AdapterId);
        _pc.Carry("wifi", 400, 449);             // 849, against 1000 x 0.85 = 850
        Assert.Equal("eth", Tick()!.AdapterId);
        _pc.Carry("wifi", 1, 0);                 // 849 x 0.85 + 1 = 722.65, against 722.5
        Assert.Equal("wifi", Tick()!.AdapterId);
    }

    [Fact]
    public void WhileNothingMovesTheChoiceStays()
    {
        _pc.Add("eth");
        _pc.Add("wifi");
        Tick();
        Tick(chosen: "wifi");
        Assert.Equal("wifi", Tick()!.AdapterId);
    }

    [Fact]
    public void AVpnAndTheAdapterUnderItAreCountedOnce()
    {
        _pc.Add("vpn");
        _pc.Add("eth");
        Tick();
        _pc.Carry("vpn", 1000, 100);
        _pc.Carry("eth", 1060, 130);
        MeterReading reading = Tick()!;
        Assert.Equal((1060.0, 130.0), (reading.TotalDown, reading.TotalUp));
    }

    [Fact]
    public void TotalsAddUpTheAdapterShownAtEachTick()
    {
        _pc.Add("eth");
        _pc.Add("wifi");
        Tick();
        _pc.Carry("eth", 1000, 10);
        _pc.Carry("wifi", 5, 5);
        Tick();
        _pc.Carry("wifi", 5000, 50);
        MeterReading reading = Tick()!;
        Assert.Equal((6000.0, 60.0), (reading.TotalDown, reading.TotalUp));
    }

    [Fact]
    public void AnAdapterThatComesBackStartsFromItsNewCount()
    {
        _pc.Add("eth");
        Tick();
        _pc.Remove("eth");
        MeterReading none = Tick()!;
        Assert.Equal((false, 0.0), (none.Connected, none.Down));
        _pc.Add("eth", received: 7_000_000);
        Assert.Equal(0.0, Tick()!.Down);
        _pc.Carry("eth", 100, 0);
        Assert.Equal(200.0, Tick()!.Down);
    }

    [Fact]
    public void TheListIsMadeAgainAfterTenSecondsAndAfterAGap()
    {
        _pc.Add("eth");
        Tick();
        for (int i = 0; i < 19; i++) { Tick(); }
        Assert.Equal(1, _pc.Listings);
        Tick();
        Assert.Equal(2, _pc.Listings);
        Tick(seconds: 60);
        Assert.Equal(3, _pc.Listings);
    }

    [Fact]
    public void EightySamplesAreKeptOldestFirst()
    {
        _pc.Add("eth");
        Tick();
        MeterReading reading = null!;
        for (int i = 1; i <= 100; i++) { _pc.Carry("eth", i, 0); reading = Tick()!; }
        Assert.Equal(80, reading.DownHistory.Count);
        Assert.Equal((42.0, 200.0), (reading.DownHistory[0], reading.DownHistory[^1]));
    }

    [Fact]
    public void ASampleThatFailsDoesNotRaiseTheNextRate()
    {
        _pc.Add("eth");
        Tick();
        _pc.Carry("eth", 1000, 0);
        Tick();
        _pc.Carry("eth", 1000, 0);
        _pc.Fails = true;
        Assert.Throws<InvalidOperationException>(() => Tick());
        _pc.Fails = false;
        _pc.Carry("eth", 1000, 0);
        MeterReading reading = Tick()!;
        Assert.Equal((2000.0, 3000.0), (reading.Down, reading.TotalDown));
    }

    [Fact]
    public void ASampleTooSoonAfterTheLastIsLeftToTheNext()
    {
        _pc.Add("eth");
        Tick();
        _pc.Carry("eth", 1500, 0);
        Assert.Null(Tick(seconds: 0.001));
        _pc.Carry("eth", 1500, 0);
        Assert.Equal(6000.0, Tick(seconds: 0.499)!.Down, precision: 6);
    }

    [Fact]
    public void TheTimeTakenToListTheAdaptersIsCounted()
    {
        _pc.Add("eth");
        Tick();
        for (int i = 0; i < 19; i++) { Tick(); }
        _pc.WhileListing = () => { _now += 0.5; _pc.Carry("eth", 1000, 0); };
        _pc.Carry("eth", 1000, 0);
        Assert.Equal(2000.0, Tick()!.Down);
        Assert.Equal(2, _pc.Listings);
    }

    private MeterReading? Tick(string chosen = Auto, double seconds = 0.5)
    {
        _now += seconds;
        return _sampler.Sample(chosen);
    }

    /// <summary>A PC with made-up adapters.</summary>
    private sealed class FakeCounters : IAdapterCounters
    {
        private readonly List<Adapter> _adapters = [];
        private readonly Dictionary<string, ByteCounts> _counts = [];

        public int Listings { get; private set; }

        public bool Fails { get; set; }

        public Action? WhileListing { get; set; }

        public HashSet<string> WasRead { get; } = [];

        public void Add(string id, bool gateway = true, long received = 0, long sent = 0)
        {
            _adapters.Add(new Adapter(id, "Name of " + id, gateway));
            Set(id, received, sent);
        }

        public void Remove(string id)
        {
            _adapters.RemoveAll(a => a.Id == id);
            _counts.Remove(id);
        }

        public void Set(string id, long received, long sent) => _counts[id] = new ByteCounts(received, sent);

        public void Carry(string id, long down, long up) => Set(id, _counts[id].Received + down, _counts[id].Sent + up);

        public IReadOnlyList<Adapter> List() { Listings++; WhileListing?.Invoke(); return [.. _adapters]; }

        public ByteCounts? Read(string id)
        {
            if (Fails) { throw new InvalidOperationException("made up"); }
            WasRead.Add(id);
            return _counts.TryGetValue(id, out ByteCounts c) ? c : null;
        }
    }
}
