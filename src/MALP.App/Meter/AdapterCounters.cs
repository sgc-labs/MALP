// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Net.NetworkInformation;

namespace MALP.App.Meter;

/// <summary>A network adapter the meter could read.</summary>
/// <param name="Id">Windows' id for it, the same after a restart.</param>
/// <param name="Name">Its name in Windows, such as "Ethernet".</param>
/// <param name="Gateway">Whether it has a default gateway, IPv4 or IPv6.</param>
internal sealed record Adapter(string Id, string Name, bool Gateway);

/// <summary>The bytes an adapter has carried since it started.</summary>
internal readonly record struct ByteCounts(long Received, long Sent);

/// <summary>Where the meter gets its adapters and their counts. Tests give their own.</summary>
internal interface IAdapterCounters
{
    /// <summary>The adapters that are up, without loopback and tunnels.</summary>
    IReadOnlyList<Adapter> List();

    /// <summary>An adapter's counts now, or null when it has gone.</summary>
    ByteCounts? Read(string id);
}

/// <summary>
/// The real adapters. The counts are the adapter's own 64-bit ones (<c>InOctets</c> and <c>OutOctets</c> of <c>GetIfEntry2</c>, which <see cref="NetworkInterface.GetIPStatistics"/> returns): every byte it carried, IPv4 and IPv6 together.
/// </summary>
internal sealed class WindowsAdapterCounters : IAdapterCounters
{
    private Dictionary<string, NetworkInterface> _adapters = [];

    /// <inheritdoc/>
    public IReadOnlyList<Adapter> List()
    {
        Dictionary<string, NetworkInterface> found = [];
        List<Adapter> list = [];
        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) { continue; }
            if (found.TryAdd(nic.Id, nic)) { list.Add(new Adapter(nic.Id, nic.Name, HasGateway(nic))); }
        }
        _adapters = found;
        return list;
    }

    /// <inheritdoc/>
    public ByteCounts? Read(string id)
    {
        if (!_adapters.TryGetValue(id, out NetworkInterface? nic)) { return null; }
        try
        {
            IPInterfaceStatistics counts = nic.GetIPStatistics();
            return new ByteCounts(counts.BytesReceived, counts.BytesSent);
        }
        catch (NetworkInformationException) { return null; }   // unplugged since the list was made
    }

    private static bool HasGateway(NetworkInterface nic)
    {
        try { return nic.GetIPProperties().GatewayAddresses.Count > 0; }
        catch (NetworkInformationException) { return false; }
    }
}
