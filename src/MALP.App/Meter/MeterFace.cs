// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using Sgc.Core;

namespace MALP.App.Meter;

/// <summary>What the meter shows now.</summary>
/// <param name="Reading">The newest reading, or null before the first.</param>
/// <param name="Down">Download in the unit shown.</param>
/// <param name="Up">Upload in the unit shown.</param>
/// <param name="Unit">The Units setting.</param>
/// <param name="Separate">Whether each direction has its own graph and scale.</param>
internal sealed record MeterFace(MeterReading? Reading, RateShow Down, RateShow Up, string Unit, bool Separate);
