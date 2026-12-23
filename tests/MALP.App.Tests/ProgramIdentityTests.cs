// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace MALP.App.Tests;

/// <summary>
/// What Windows shows for the built program: its icon in Explorer, Alt+Tab and the taskbar is MALP.ico, every picture of it, and its name in
/// Explorer's Properties and Task Manager is MALP.
/// </summary>
public sealed class ProgramIdentityTests
{
    // LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE: the program's resources only, none of its code runs
    private const uint ResourcesOnly = 0x02 | 0x20;
    private static readonly IntPtr Icon = 3, GroupIcon = 14;

    [Fact]
    public void ProgramCarriesEveryPictureOfMalpIco()
    {
        byte[] ico = File.ReadAllBytes(Repo.File("assets/logo-malp/MALP.ico"));
        int count = BitConverter.ToUInt16(ico, 4);
        IntPtr module = LoadLibraryExW(BuiltOutput.Exe("MALP.App"), IntPtr.Zero, ResourcesOnly);
        Assert.NotEqual(IntPtr.Zero, module);
        try
        {
            byte[]? group = null;
            EnumResourceNamesW(module, GroupIcon, (m, _, name, _) => { group = Read(m, GroupIcon, name); return false; }, IntPtr.Zero);
            Assert.NotNull(group);
            Assert.Equal(count, BitConverter.ToUInt16(group, 4));
            for (int i = 0; i < count; i++)
            {
                // the file's entry is 16 bytes and ends in the picture's offset; the program's is 14 and ends in the id of its icon resource
                int entry = 6 + (16 * i), inGroup = 6 + (14 * i);
                Assert.Equal(ico[entry], group[inGroup]);   // width
                Assert.Equal(ico[entry + 1], group[inGroup + 1]);   // height
                int size = BitConverter.ToInt32(ico, entry + 8), offset = BitConverter.ToInt32(ico, entry + 12);
                byte[] picture = Read(module, Icon, BitConverter.ToUInt16(group, inGroup + 12));
                Assert.Equal(ico.AsSpan(offset, size).ToArray(), picture);
            }
        }
        finally { FreeLibrary(module); }
    }

    [Fact]
    public void ProgramIsNamedMalpInExplorer()
    {
        FileVersionInfo info = FileVersionInfo.GetVersionInfo(BuiltOutput.Exe("MALP.App"));
        Assert.Equal("MALP", info.FileDescription);
        Assert.Equal("MALP", info.ProductName);
    }

    private static byte[] Read(IntPtr module, IntPtr type, IntPtr name)
    {
        IntPtr found = FindResourceW(module, name, type);
        Assert.NotEqual(IntPtr.Zero, found);
        byte[] bytes = new byte[SizeofResource(module, found)];
        Marshal.Copy(LockResource(LoadResource(module, found)), bytes, 0, bytes.Length);
        return bytes;
    }

    private delegate bool EnumNames(IntPtr module, IntPtr type, IntPtr name, IntPtr param);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FreeLibrary(IntPtr module);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumResourceNamesW(IntPtr module, IntPtr type, EnumNames callback, IntPtr param);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr FindResourceW(IntPtr module, IntPtr name, IntPtr type);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint SizeofResource(IntPtr module, IntPtr resource);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr LoadResource(IntPtr module, IntPtr resource);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr LockResource(IntPtr loaded);
}
