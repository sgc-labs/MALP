# Third-party notices

MALP is free software under the GNU General Public License, version 3
or later: see [LICENSE](LICENSE). It also contains other people's work, under that work's own
licence. This file gives each part's name, version, copyright and licence, and the full licence
text wherever the licence asks for it to be passed on.

## Which app ships what

| Part | Licence | MALP |
|---|---|---|
| [.NET runtime and WPF](#net-runtime-and-wpf) | MIT | yes |
| [System.Management, System.CodeDom](#systemmanagement-and-systemcodedom) (speed limits) | MIT | yes |
| [H.NotifyIcon.Wpf](#hnotifyiconwpf) (tray icon) | MIT | yes |
| [Velopack](#velopack) (installer and updates) | MIT | yes |
| [TraceEvent](#traceevent) (traffic per app) | MIT | only if traffic per app is built |

## In all three apps

### .NET runtime and WPF

- **Version:** .NET 10, the version the release is built with. It is inside each .exe, so nothing
  has to be installed first.
- **Copyright:** Copyright (c) .NET Foundation and Contributors
- **Licence:** MIT. The runtime (dotnet/runtime) and WPF (dotnet/wpf) use the same text:

<pre>
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
</pre>

The runtime contains other people's work too. Its own notices file (THIRD-PARTY-NOTICES.TXT in
the dotnet/runtime repository) is to be passed on with each .exe release.

### System.Management and System.CodeDom

- **Version:** 10.0.15 (both), from NuGet; they are packed into each .exe. Used to read and change this PC's own
  speed limits (Windows QoS policies) through Windows' management interface.
- **Copyright:** Copyright (c) .NET Foundation and Contributors (the packages say © Microsoft Corporation)
- **Licence:** MIT, the same text as the .NET runtime above (both are built from dotnet/runtime).

### H.NotifyIcon.Wpf

- **Version:** 2.4.1
- **Copyright:** Copyright (c) 2020 havendv
- **Licence:** MIT

<pre>
MIT License

Copyright (c) 2020 havendv

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
</pre>

H.NotifyIcon continues Philipp Sumi's WPF NotifyIcon (hardcodet/wpf-notifyicon), which is also
under MIT:

<pre>
The MIT License (MIT)

Copyright (c) Philipp Sumi

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
</pre>

### Velopack

- **Version:** 1.2.161
- **Copyright:** Copyright © 2021 Caelan Sayler; Copyright © 2024 Velopack Ltd.
- **Licence:** MIT
- **In Puddle Jumper:** the library is inside `PuddleJumper.App.exe`, used only for its startup code (it makes no update
  check and no download), and the installer carries Velopack's own programs from the same release: `Update.exe`, the
  Start menu stub (`Puddle Jumper.exe`) and the library the MSI uses, which are written in Rust: the licences of the
  crates inside them are in [Rust crates inside Velopack's programs](#rust-crates-inside-velopacks-programs). The installer is made with the `vpk` tool
  (1.2.161, MIT, never shipped). Chappa'ai and MALP list it in the table above for when they have an installer; neither
  has one yet.

<pre>
Copyright © 2021 Caelan Sayler
Copyright © 2024 Velopack Ltd.

Permission is hereby granted,  free of charge,  to any person obtaining a
copy of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to  use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the
Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
DEALINGS IN THE SOFTWARE.
</pre>

## In MALP only

### TraceEvent

- **Version:** 4.0.2 (Microsoft.Diagnostics.Tracing.TraceEvent, from the PerfView repository)
- **Copyright:** Copyright (c) .NET Foundation and Contributors
- **Licence:** MIT
- Shipped only if MALP's traffic per app is built. It needs a feasibility test first.

<pre>
The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
</pre>

## Not included

- **tor and the other programs in the Tor Project's expert bundle.** Chappa'ai downloads them from the
  Tor Project when it sets up a relay, and checks the signature before using them; they are not
  bundled, and they come with their own licences. Tor is under the BSD 3-Clause licence.
- **Windows, Windows PowerShell and the .NET Framework** that the PowerShell version runs on come
  with Windows.
- **Tools used only to build or test** (the .NET SDK, Go, xUnit, coverlet) are not shipped.

## Still to check before the first .exe release

- Each part against the files every published build actually contains, including the libraries'
  own NuGet dependencies (H.NotifyIcon.Wpf, for example, brings other H.NotifyIcon packages).
- The runtime's licence as shipped. A self-contained build takes the runtime from Microsoft's
  runtime packs: confirm they are under MIT (the .NET SDK's own folder carries Microsoft's ".NET
  Library" terms, not MIT), and pass on the runtime's THIRD-PARTY-NOTICES.TXT.
- TraceEvent's package may bring native support files from Microsoft under other terms: take only
  what traffic per app needs, and check their terms.
