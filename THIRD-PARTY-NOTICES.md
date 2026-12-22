# Third-party notices

MALP is free software under the GNU General Public License, version 3
or later: see [LICENSE](LICENSE). This file gives the name, version, copyright and licence of other people's work
that the app contains, with the full licence text wherever the licence asks for it to be passed on.

There is no download yet. The app as it builds today uses two other parts: the .NET runtime and WPF, and H.NotifyIcon.Wpf for its icon by the clock. A part added later
is listed here in the change that adds it.

## .NET runtime and WPF

- **Version:** .NET 11, from the SDK named in `global.json`.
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
the dotnet/runtime repository) is to be passed on with each release that carries the runtime.

## H.NotifyIcon.Wpf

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

## Not included

Tools used only to build or test (the .NET SDK, xUnit, coverlet and other test tools) are not shipped.

## Still to check before the first release

- Each part against the files the published build actually contains, including the libraries' own NuGet dependencies.
- The runtime's licence as shipped. A self-contained build takes the runtime from Microsoft's runtime packs: confirm
  they are under MIT (the .NET SDK's own folder carries Microsoft's ".NET Library" terms, not MIT), and pass on the
  runtime's THIRD-PARTY-NOTICES.TXT.
