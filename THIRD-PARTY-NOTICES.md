# Third-party notices

MALP is free software under the GNU General Public License, version 3
or later: see [LICENSE](LICENSE). This file gives the name, version, copyright and licence of other people's work
that the app contains, with the full licence text wherever the licence asks for it to be passed on.

The app holds two other parts: the .NET runtime and WPF, and H.NotifyIcon for its icon by the clock. Its setup program also
holds parts of the WiX Toolset. A part added later is listed here in the change that adds it.

## .NET runtime and WPF

- **Version:** .NET 11, from the SDK named in `global.json`.
- **Copyright:** Copyright (c) .NET Foundation and Contributors
- **Licence:** MIT, below, for all but these, which
  [Microsoft lists](https://github.com/dotnet/core/blob/main/license-information-windows.md):
  - under the [.NET Library License](https://dotnet.microsoft.com/dotnet_library_license.htm): the .NET runtime inside `MALP.App.exe`,
    `PresentationNative_cor3.dll`, `vcruntime140_cor3.dll` and `wpfgfx_cor3.dll`;
  - under the [Windows SDK License](https://learn.microsoft.com/legal/windows-sdk/license): `D3DCompiler_47_cor3.dll`.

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
the dotnet/runtime repository) is installed beside the program as `THIRD-PARTY-NOTICES-dotnet.txt`.

## H.NotifyIcon.Wpf

- **Version:** 2.4.1, with H.NotifyIcon and H.GeneratedIcons.System.Drawing 2.4.1, the two libraries of the same project it uses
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

## In MALP's setup program only

### WiX Toolset

- **Version:** 7.0.1, built from the WiX Toolset's source at the tag `v7.0.1` (commit `642f1a0f7c857ffa4fc9fa3f9d1433aab895dd29`),
  https://github.com/wixtoolset/wix/tree/v7.0.1
- **Copyright:** Copyright (c) .NET Foundation and contributors
- **Licence:** Microsoft Reciprocal License (MS-RL), below, the text of the WiX Toolset's own `LICENSE.TXT` at that tag. Its source is
  at the address above, as section 3(A) of the licence asks.
- **In MALP:** the setup program, `MALPSetup-<version>.exe`, is WiX's engine (Burn) with MALP's MSI and setup window inside it. The
  setup window, `MALP.Setup.exe`, is ours, and runs beside two files of WiX's that it uses, each a file of its own:
  `WixToolset.BootstrapperApplicationApi.dll` and `mbanative.dll`. Our setup window's source carries an additional permission
  under section 7 of the GNU GPL version 3 for that combination (`src\MALP.Setup\Program.cs`). The setup window runs on
  .NET Framework 4.8, which Windows 11 and Windows 10 from version 1903 have built in, so it carries no copy of the
  [.NET runtime and WPF](#net-runtime-and-wpf).
  The MSI carries one file of WiX's, the custom-action DLL of WiX's util extension (`WixToolset.Util.wixext`, under the same licence),
  which it runs during an install, update, repair or removal to close an open copy of the app and does not install. The installed app
  contains nothing of WiX's.

<pre>
Copyright (c) .NET Foundation and contributors.
This software is released under the Microsoft Reciprocal License (MS-RL) (the "License"); you may not use the software except in compliance with the License.

The text of the Microsoft Reciprocal License (MS-RL) can be found online at:
 http://opensource.org/licenses/ms-rl


Microsoft Reciprocal License (MS-RL)

This license governs use of the accompanying software. If you use the software, you accept this license. If you do not accept the license, do not use the software.

1. Definitions
 The terms "reproduce," "reproduction," "derivative works," and "distribution" have the same meaning here as under U.S. copyright law.
 A "contribution" is the original software, or any additions or changes to the software.
 A "contributor" is any person that distributes its contribution under this license.
 "Licensed patents" are a contributor's patent claims that read directly on its contribution.

2. Grant of Rights
 (A) Copyright Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, each contributor grants you a non-exclusive, worldwide, royalty-free copyright license to reproduce its contribution, prepare derivative works of its contribution, and distribute its contribution or any derivative works that you create.
 (B) Patent Grant- Subject to the terms of this license, including the license conditions and limitations in section 3, each contributor grants you a non-exclusive, worldwide, royalty-free license under its licensed patents to make, have made, use, sell, offer for sale, import, and/or otherwise dispose of its contribution in the software or derivative works of the contribution in the software.

3. Conditions and Limitations
 (A) Reciprocal Grants- For any file you distribute that contains code from the software (in source code or binary format), you must provide recipients the source code to that file along with a copy of this license, which license will govern that file. You may license other files that are entirely your own work and do not contain code from the software under any terms you choose.
 (B) No Trademark License- This license does not grant you rights to use any contributors' name, logo, or trademarks.
 (C) If you bring a patent claim against any contributor over patents that you claim are infringed by the software, your patent license from such contributor to the software ends automatically.
 (D) If you distribute any portion of the software, you must retain all copyright, patent, trademark, and attribution notices that are present in the software.
 (E) If you distribute any portion of the software in source code form, you may do so only under this license by including a complete copy of this license with your distribution. If you distribute any portion of the software in compiled or object code form, you may only do so under a license that complies with this license.
 (F) The software is licensed "as-is." You bear the risk of using it. The contributors give no express warranties, guarantees or conditions. You may have additional consumer rights under your local laws which this license cannot change. To the extent permitted under your local laws, the contributors exclude the implied warranties of merchantability, fitness for a particular purpose and non-infringement.
</pre>

## Not included

Tools used only to build or test (the .NET SDK, WiX's compiler and its other tools, xUnit, coverlet and other test tools) are
not shipped. Of the WiX Toolset only the parts named under "WiX Toolset" above are.
