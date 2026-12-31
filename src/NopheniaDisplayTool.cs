﻿// nophenia display patch / display tool  (fan patch for nophenia v1.03)
//
// UI: WPF (code only, no XAML), restyled as Windows XP "Luna":
//     - built-in WPF Luna theme (PresentationFramework.Luna.dll, ships with .NET Framework 4)
//       for XP-style controls
//     - window chrome (blue gradient title bar, caption buttons, task pane) drawn by hand
//
// Build (csc from .NET Framework 4.x; references WPF assemblies under .\WPF):
//   set FW=C:\Windows\Microsoft.NET\Framework64\v4.0.30319
//   %FW%\csc.exe /nologo /target:winexe /platform:x64 /optimize+ ^
//     /out:NopheniaDisplayPatch.exe ^
//     /reference:"%FW%\WPF\PresentationFramework.dll" ^
//     /reference:"%FW%\WPF\PresentationCore.dll" ^
//     /reference:"%FW%\WPF\WindowsBase.dll" ^
//     /reference:"%FW%\System.Xaml.dll" ^
//     /resource:payload\global_config.gd,payload_global_config.gd ^
//     /resource:payload\global_game.gd,payload_global_game.gd ^
//     /resource:payload\pause_menu.tscn,payload_pause_menu.tscn ^
//     NopheniaDisplayTool.cs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;

namespace NopheniaDisplayTool
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--patch")
            {
                try
                {
                    string output = args.Length >= 3 ? args[2] : PatchEngine.DefaultOutput(args[1]);
                    string log = PatchEngine.Patch(args[1], output);
                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "nophenia_display_patch_ok.txt"), log); } catch { }
                    return 0;
                }
                catch (Exception ex)
                {
                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "nophenia_display_patch_error.txt"), ex.ToString()); } catch { }
                    return 1;
                }
            }

            // ---- single instance: one copy of the tool at a time
            bool _createdNew = true;
            Mutex _mutex = null;
            string _mutexName = @"Local\NopheniaDisplayPatch";
            try { string _suf = Environment.GetEnvironmentVariable("NOPHENIA_TOOL_MUTEX_SUFFIX"); if (!string.IsNullOrEmpty(_suf)) _mutexName += _suf; } catch { }
            try { _mutex = new Mutex(true, _mutexName, out _createdNew); }
            catch { _createdNew = true; }
            if (!_createdNew)
            {
                bool _found = false;
                try
                {
                    foreach (var _p in Process.GetProcesses())
                    {
                        if (_p.Id == Process.GetCurrentProcess().Id) continue;
                        IntPtr _h = IntPtr.Zero;
                        string _t = "";
                        try { _h = _p.MainWindowHandle; _t = _p.MainWindowTitle ?? ""; } catch { continue; }
                        if (_h == IntPtr.Zero) continue;
                        if (!_t.Contains("拍照模式增强工具")) continue;
                        ShowWindow(_h, 9); // SW_RESTORE
                        SetForegroundWindow(_h);
                        _found = true;
                        break;
                    }
                }
                catch { }
                if (!_found)
                {
                    try { MessageBox.Show("nophenia 宽屏补丁 & 拍照模式增强工具 正在运行，请勿重复启动。", "提示", MessageBoxButton.OK, MessageBoxImage.Information); } catch { }
                }
                try { if (_mutex != null) _mutex.Dispose(); } catch { }
                return 0;
            }

            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            try
            {
                // Built-in WPF Windows XP "Luna" (blue) theme dictionary.
                var dict = new ResourceDictionary();
                dict.Source = new Uri("pack://application:,,,/PresentationFramework.Luna, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35;component/themes/Luna.NormalColor.xaml", UriKind.Absolute);
                app.Resources.MergedDictionaries.Add(dict);
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "nophenia_tool_theme_error.txt"), ex.ToString()); } catch { }
            }
            app.Run(new MainWindow());
            GC.KeepAlive(_mutex);
            return 0;
        }

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    }
    // ------------------------------------------------------------------ patch engine

    class PckEntry
    {
        public string Path;
        public ulong Ofs;
        public ulong Size;
        public byte[] Md5;
        public uint Flags;
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    class ShellLinkObject { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cch, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0000010b-0000-0000-C000-000000000046")]
    interface IPersistFile
    {
        void GetClassID(out Guid pClassID);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
    }

    static class PatchEngine
    {
        public static readonly string[] PayloadPaths = { "gdscript/global_config.gd", "gdscript/global_game.gd", "resource/pause_menu.tscn", "gdscript/freecam.gd" };
        static readonly string[] PayloadResNames = { "payload_global_config.gd", "payload_global_game.gd", "payload_pause_menu.tscn", "payload_freecam.gd" };
        static readonly string[] RemovedPaths = { "gdscript/global_config.gd.remap", "gdscript/global_game.gd.remap", "gdscript/freecam.gd.remap" };
        const string ModExeName = "nophenia_mod.exe";
        public const string Version = "1.57";
        public const string OrigV103Sha256 = "F61B0C7F65413A765ECC464EC9537DFCC1C3B3ED9ADD9E5D5934D58F56970108";
        public const long OrigV103Size = 639435608;
        public const string OrigV103PckSha256 = "0a3c6c3b1261f1c714756be48c5cfb5525a0f4503445ca2e30b870a95f97db99";
        static readonly string[] BaseCheckPaths = { "gdscript/global_game.gd.remap", "gdscript/global_config.gd.remap", "gdscript/freecam.gd.remap", "resource/pause_menu.tscn" };
        static readonly string[] BaseCheckMd5 = { "67b0e57a07101655c809bf33e3c319d7", "9c3f932dedb34c0f088a7a7a7528ce30", "5e3d7deced7271e4665e1f4acb9812d3", "d32a1fb2ae243df0d80d0f2d36fd2169" };

        // Returns "v1.03" only when the file is byte-identical to the supported original exe.
        public static string CheckOriginalExe(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
                if (new FileInfo(path).Length != OrigV103Size) return "";
                using (var sha = SHA256.Create())
                using (var fs = File.OpenRead(path))
                {
                    string h = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
                    return string.Equals(h, OrigV103Sha256, StringComparison.OrdinalIgnoreCase) ? "v1.03" : "";
                }
            }
            catch { return ""; }
        }

        // ---- mod-aware helpers: PCK fingerprint / version marker / user dir ----

        static string Sha256Hex(byte[] data, int offset, int count)
        {
            using (var sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data, offset, count);
                return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
            }
        }

        static string Md5Hex(byte[] data, int offset, int count)
        {
            using (var md5 = MD5.Create())
            {
                byte[] h = md5.ComputeHash(data, offset, count);
                return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
            }
        }

        static bool LocatePck(byte[] all, out long pckStart, out ulong pckSize)
        {
            pckStart = 0; pckSize = 0;
            int len = all.Length;
            if (len < 1024 * 1024) return false;
            if (!(all[len - 4] == (byte)'G' && all[len - 3] == (byte)'D' && all[len - 2] == (byte)'P' && all[len - 1] == (byte)'C')) return false;
            ulong ps = BitConverter.ToUInt64(all, len - 12);
            long st = (long)len - 12 - (long)ps;
            if (st < 0 || st > len - 104) return false;
            if (!(all[st] == (byte)'G' && all[st + 1] == (byte)'D' && all[st + 2] == (byte)'P' && all[st + 3] == (byte)'C')) return false;
            if (BitConverter.ToUInt32(all, (int)st + 4) != 4) return false;
            pckStart = st; pckSize = ps; return true;
        }

        static Dictionary<string, PckEntry> PckDirectory(byte[] all, long pckStart, out ulong fileBase)
        {
            fileBase = 0;
            var map = new Dictionary<string, PckEntry>();
            ulong fb = BitConverter.ToUInt64(all, (int)pckStart + 24);
            ulong dirOff = BitConverter.ToUInt64(all, (int)pckStart + 32);
            int p = (int)(pckStart + (long)dirOff);
            uint count = BitConverter.ToUInt32(all, p); p += 4;
            if (count == 0 || count > 100000) return map;
            for (uint i = 0; i < count; i++)
            {
                uint plen = BitConverter.ToUInt32(all, p); p += 4;
                string path = Encoding.UTF8.GetString(all, p, (int)plen).TrimEnd('\0'); p += (int)plen;
                var e = new PckEntry();
                e.Path = path;
                e.Ofs = BitConverter.ToUInt64(all, p); p += 8;
                e.Size = BitConverter.ToUInt64(all, p); p += 8;
                e.Md5 = new byte[16]; Array.Copy(all, p, e.Md5, 0, 16); p += 16;
                e.Flags = BitConverter.ToUInt32(all, p); p += 4;
                map[path] = e;
            }
            fileBase = fb;
            return map;
        }

        static string ReadProjectVersion(byte[] all, long pckStart, ulong fileBase, Dictionary<string, PckEntry> map)
        {
            try
            {
                PckEntry e;
                if (!map.TryGetValue("project.binary", out e)) return "";
                long off = pckStart + (long)fileBase + (long)e.Ofs;
                int sz = (int)e.Size;
                if (off < 0 || off + sz > all.Length) return "";
                byte[] pb = new byte[sz];
                Array.Copy(all, off, pb, 0, sz);
                byte[] key = Encoding.UTF8.GetBytes("application/config/version");
                int k = -1;
                for (int i = 0; i <= sz - key.Length; i++)
                {
                    bool eq = true;
                    for (int j = 0; j < key.Length; j++) if (pb[i + j] != key[j]) { eq = false; break; }
                    if (eq) { k = i; break; }
                }
                if (k < 0) return "";
                int p = k + key.Length;
                if (p + 4 > sz) return "";
                uint v0 = BitConverter.ToUInt32(pb, p); p += 4;
                uint vl;
                if (v0 == 4)
                {
                    // variant type already read (String)
                    vl = BitConverter.ToUInt32(pb, p); p += 4;
                }
                else
                {
                    // v0 = size of the value block (type + length + bytes)
                    if (p + 8 > sz) return "";
                    uint typ = BitConverter.ToUInt32(pb, p); p += 4;
                    if (typ != 4) return "";
                    vl = BitConverter.ToUInt32(pb, p); p += 4;
                }
                if (vl == 0 || vl > 64 || p + (int)vl > sz) return "";
                return Encoding.UTF8.GetString(pb, p, (int)vl).TrimEnd('\0', ' ');
            }
            catch { return ""; }
        }

        // "" | "v1.03"（原版 exe）| "v1.03-mod"（外壳被 mod 改过，PCK 仍是原版）| "v1.03-moddata"（PCK 也被 mod 改过，但版本标记 + 基础脚本仍是 v1.03）
        public static string CheckGameExe(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
                byte[] all = File.ReadAllBytes(path);
                if (all.Length == OrigV103Size && string.Equals(Sha256Hex(all, 0, all.Length), OrigV103Sha256, StringComparison.OrdinalIgnoreCase)) return "v1.03";
                long pckStart; ulong pckSize;
                if (!LocatePck(all, out pckStart, out pckSize)) return "";
                if (string.Equals(Sha256Hex(all, (int)pckStart, all.Length - (int)pckStart), OrigV103PckSha256, StringComparison.OrdinalIgnoreCase)) return "v1.03-mod";
                ulong fileBase;
                var map = PckDirectory(all, pckStart, out fileBase);
                if (map.Count == 0) return "";
                if (ReadProjectVersion(all, pckStart, fileBase, map) != "1.03") return "";
                for (int i = 0; i < BaseCheckPaths.Length; i++)
                {
                    PckEntry e;
                    if (!map.TryGetValue(BaseCheckPaths[i], out e)) return "";
                    long off = pckStart + (long)fileBase + (long)e.Ofs;
                    if (off < 0 || off + (long)e.Size > all.Length) return "";
                    if (!string.Equals(Md5Hex(all, (int)off, (int)e.Size), BaseCheckMd5[i], StringComparison.OrdinalIgnoreCase)) return "";
                }
                return "v1.03-moddata";
            }
            catch { return ""; }
        }

        // 用户目录：默认 %APPDATA%\nophenia；exe 旁有 override.cfg 时按它的 custom_user_dir_name 走（mod 环境）
        public static bool HasOverrideCfg(string exePath)
        {
            try
            {
                if (string.IsNullOrEmpty(exePath)) return false;
                string d = Path.GetDirectoryName(Path.GetFullPath(exePath));
                return File.Exists(Path.Combine(d, "override.cfg"));
            }
            catch { return false; }
        }

        public static string UserDirFor(string exePath)
        {
            string appdata = Environment.GetEnvironmentVariable("APPDATA");
            if (string.IsNullOrEmpty(appdata)) appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string name = "nophenia";
            bool custom = true;
            try
            {
                if (!string.IsNullOrEmpty(exePath))
                {
                    string d = Path.GetDirectoryName(Path.GetFullPath(exePath));
                    string cfg = Path.Combine(d, "override.cfg");
                    if (File.Exists(cfg))
                    {
                        bool inApp = false;
                        foreach (string raw in File.ReadAllLines(cfg, Encoding.UTF8))
                        {
                            string line = raw.Trim();
                            if (line.StartsWith("[") && line.EndsWith("]")) { inApp = (line == "[application]"); continue; }
                            if (!inApp || line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                            int eq = line.IndexOf('=');
                            if (eq <= 0) continue;
                            string k = line.Substring(0, eq).Trim();
                            string v = line.Substring(eq + 1).Trim().Trim('"');
                            if (k == "config/custom_user_dir_name" && v.Length > 0) name = v;
                            else if (k == "config/use_custom_user_dir") custom = v.Equals("true", StringComparison.OrdinalIgnoreCase);
                        }
                    }
                }
            }
            catch { }
            if (custom) return Path.Combine(appdata, name);
            return Path.Combine(appdata, "Godot", "app_userdata", name);
        }

        static string _activeExe = "";
        public static void SetActiveGameExe(string exePath) { _activeExe = exePath ?? ""; }
        public static string UserDataDir()
        {
            if (!string.IsNullOrEmpty(_activeExe) && File.Exists(_activeExe)) return UserDirFor(_activeExe);
            return AppDataDir();
        }

        public static string AppDataDir()
        {
            // %APPDATA% normally equals the roaming AppData folder; using the env var keeps this
            // consistent with Godot's user:// directory and allows portable/test overrides.
            string a = Environment.GetEnvironmentVariable("APPDATA");
            if (!string.IsNullOrEmpty(a)) return Path.Combine(a, "nophenia");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "nophenia");
        }

        public static string ModIniPath() { return Path.Combine(UserDataDir(), "nophenia_mod.ini"); }
        public static string ToolIniPath() { return Path.Combine(AppDataDir(), "nophenia_tool.ini"); }

        public static string DefaultOutput(string originalExe)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(originalExe));
            return Path.Combine(dir, ModExeName);
        }

        static Dictionary<string, byte[]> LoadPayloads()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            var d = new Dictionary<string, byte[]>();
            for (int i = 0; i < PayloadPaths.Length; i++)
            {
                using (Stream s = asm.GetManifestResourceStream(PayloadResNames[i]))
                {
                    if (s == null) throw new Exception("内置资源缺失: " + PayloadResNames[i]);
                    using (MemoryStream ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        d[PayloadPaths[i]] = ms.ToArray();
                    }
                }
            }
            return d;
        }

        public static string CreateDesktopShortcut(string exePath, string lnkName)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop))
                throw new Exception("找不到桌面文件夹（Desktop）。");
            string lnk = Path.Combine(desktop, lnkName);
            IShellLinkW link = (IShellLinkW)new ShellLinkObject();
            try
            {
                link.SetPath(exePath);
                link.SetWorkingDirectory(Path.GetDirectoryName(exePath));
                link.SetDescription("nophenia 改版（显示补丁）");
                link.SetIconLocation(exePath, 0);
                ((IPersistFile)link).Save(lnk, true);
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
            return lnk;
        }

        public static string Patch(string origExe, string outExe)
        {
            if (!File.Exists(origExe)) throw new Exception("找不到原版 exe：" + origExe);
            string fullOrig = Path.GetFullPath(origExe);
            string fullOut = Path.GetFullPath(outExe);
            if (string.Equals(fullOrig, fullOut, StringComparison.OrdinalIgnoreCase))
                throw new Exception("输出文件不能覆盖原版 exe。");

            byte[] all = File.ReadAllBytes(fullOrig);
            int len = all.Length;
            string _origSha;
            using (SHA256 _sha = SHA256.Create()) _origSha = BitConverter.ToString(_sha.ComputeHash(all)).Replace("-", "");
            bool _exactOrig = (len == OrigV103Size && string.Equals(_origSha, OrigV103Sha256, StringComparison.OrdinalIgnoreCase));
            if (len < 1024 * 1024) throw new Exception("文件太小，不像是 nophenia.exe。");
            if (!(all[len - 4] == (byte)'G' && all[len - 3] == (byte)'D' && all[len - 2] == (byte)'P' && all[len - 1] == (byte)'C'))
                throw new Exception("没有找到嵌入的 PCK（这不是受支持的 nophenia 原版 exe）。");
            ulong pckSize = BitConverter.ToUInt64(all, len - 12);
            long pckStart = (long)len - 12 - (long)pckSize;
            if (pckStart < 0 || pckStart > len - 104) throw new Exception("PCK 位置无效。");
            if (!(all[pckStart] == (byte)'G' && all[pckStart + 1] == (byte)'D' && all[pckStart + 2] == (byte)'P' && all[pckStart + 3] == (byte)'C'))
                throw new Exception("PCK 头无效。");
            uint fmt = BitConverter.ToUInt32(all, (int)pckStart + 4);
            if (fmt != 4) throw new Exception("不支持的 PCK 格式版本 " + fmt + "（本补丁只支持 nophenia v1.03 Steam版 / Godot 4.7.2 的 PCK v4）。");
            ulong fileBaseOrig = BitConverter.ToUInt64(all, (int)pckStart + 24);
            ulong dirOff = BitConverter.ToUInt64(all, (int)pckStart + 32);

            var entries = new List<PckEntry>();
            var origMap = new Dictionary<string, PckEntry>();
            int p = (int)(pckStart + (long)dirOff);
            uint count = BitConverter.ToUInt32(all, p); p += 4;
            if (count == 0 || count > 100000) throw new Exception("PCK 目录数量异常。");
            for (uint i = 0; i < count; i++)
            {
                uint plen = BitConverter.ToUInt32(all, p); p += 4;
                string path = Encoding.UTF8.GetString(all, p, (int)plen).TrimEnd('\0'); p += (int)plen;
                var e = new PckEntry();
                e.Path = path;
                e.Ofs = BitConverter.ToUInt64(all, p); p += 8;
                e.Size = BitConverter.ToUInt64(all, p); p += 8;
                e.Md5 = new byte[16]; Array.Copy(all, p, e.Md5, 0, 16); p += 16;
                e.Flags = BitConverter.ToUInt32(all, p); p += 4;
                entries.Add(e);
                origMap[path] = e;
            }

            // ---- version gate: exact original, or a modded installation ----
            if (!_exactOrig)
            {
                string _pckSha = Sha256Hex(all, (int)pckStart, len - (int)pckStart);
                if (!string.Equals(_pckSha, OrigV103PckSha256, StringComparison.OrdinalIgnoreCase))
                {
                    string _ver = ReadProjectVersion(all, pckStart, fileBaseOrig, origMap);
                    if (_ver != "1.03")
                        throw new Exception(string.Format("原版 SHA256 校验失败，且 GodotModLoader 环境校验未通过：游戏版本不是 v1.03（检测为「{0}」）。\n\n本补丁只支持 nophenia v1.03 Steam版（兼容 GodotModLoader ）；请确认游戏版本。", _ver == "" ? "未知" : _ver));
                    for (int _bi = 0; _bi < BaseCheckPaths.Length; _bi++)
                    {
                        PckEntry _be;
                        if (!origMap.TryGetValue(BaseCheckPaths[_bi], out _be))
                            throw new Exception("原版 SHA256 校验失败，且 GodotModLoader 环境校验未通过：找不到基础文件 " + BaseCheckPaths[_bi] + "。");
                        long _boff = pckStart + (long)fileBaseOrig + (long)_be.Ofs;
                        if (_boff < 0 || _boff + (long)_be.Size > len)
                            throw new Exception("原版 SHA256 校验失败，且 GodotModLoader 环境校验未通过：基础文件位置无效 " + BaseCheckPaths[_bi] + "。");
                        if (!string.Equals(Md5Hex(all, (int)_boff, (int)_be.Size), BaseCheckMd5[_bi], StringComparison.OrdinalIgnoreCase))
                            throw new Exception("原版 SHA256 校验失败，且 GodotModLoader 环境校验未通过：检测到本补丁工具与其他mod冲突（" + BaseCheckPaths[_bi] + "）。\n\n你可以把本补丁工具和当前游戏文件交给 DSH 或 AI Agent 执行框架，由 AI 执行安装。");
                    }
                }
            }
            // verify this is the supported version
            foreach (string r in RemovedPaths)
                if (!origMap.ContainsKey(r)) throw new Exception("找不到预期的脚本映射 " + r + "；这可能不是 nophenia v1.03 Steam版的 exe。");
            if (!origMap.ContainsKey("resource/pause_menu.tscn")) throw new Exception("找不到预期的 pause_menu.tscn；版本不支持。");
            if (origMap.ContainsKey("gdscript/global_game.gd")) throw new Exception("原版 exe 里已经含有 .gd 源码，这不符合受支持的 v1.03 Steam版原版。");

            var payloads = LoadPayloads();
            var removed = new HashSet<string>(RemovedPaths);

            var order = new List<string>();
            foreach (var e in entries) if (!removed.Contains(e.Path)) order.Add(e.Path);
            foreach (string pay in PayloadPaths) if (!origMap.ContainsKey(pay)) order.Add(pay);

            string tmpOut = fullOut + ".tmp";
            if (File.Exists(tmpOut)) File.Delete(tmpOut);

            string log;
            using (var fs = new FileStream(tmpOut, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                fs.Write(all, 0, (int)pckStart);
                long pos0 = pckStart;
                byte[] hdr = new byte[104];
                Array.Copy(all, pckStart, hdr, 0, 104);
                fs.Write(hdr, 0, 104);
                while ((fs.Position - pos0) % 16 != 0) fs.WriteByte(0);
                long fileBase = fs.Position - pos0;

                var recs = new List<PckEntry>();
                MD5 md5 = MD5.Create();
                foreach (string path in order)
                {
                    byte[] data;
                    byte[] m;
                    uint flags = 0;
                    if (payloads.ContainsKey(path))
                    {
                        data = payloads[path];
                        m = md5.ComputeHash(data);
                    }
                    else
                    {
                        PckEntry oe = origMap[path];
                        data = new byte[oe.Size];
                        Array.Copy(all, (int)(pckStart + (long)fileBaseOrig + (long)oe.Ofs), data, 0, (int)oe.Size);
                        m = oe.Md5;
                        flags = oe.Flags;
                    }
                    long relOfs = fs.Position - pos0 - fileBase;
                    fs.Write(data, 0, data.Length);
                    var r = new PckEntry();
                    r.Path = path; r.Ofs = (ulong)relOfs; r.Size = (ulong)data.Length; r.Md5 = m; r.Flags = flags;
                    recs.Add(r);
                    while ((fs.Position - pos0) % 16 != 0) fs.WriteByte(0);
                }

                while ((fs.Position - pos0) % 16 != 0) fs.WriteByte(0);
                long dirOffset = fs.Position - pos0;
                fs.Write(BitConverter.GetBytes((uint)recs.Count), 0, 4);
                foreach (var r in recs)
                {
                    byte[] pb = Encoding.UTF8.GetBytes(r.Path);
                    int pad = (4 - (pb.Length % 4)) % 4;
                    fs.Write(BitConverter.GetBytes((uint)(pb.Length + pad)), 0, 4);
                    fs.Write(pb, 0, pb.Length);
                    for (int k = 0; k < pad; k++) fs.WriteByte(0);
                    fs.Write(BitConverter.GetBytes(r.Ofs), 0, 8);
                    fs.Write(BitConverter.GetBytes(r.Size), 0, 8);
                    fs.Write(r.Md5, 0, 16);
                    fs.Write(BitConverter.GetBytes(r.Flags), 0, 4);
                }
                while ((fs.Position - pos0) % 16 != 0) fs.WriteByte(0);
                long pckSizeOut = fs.Position - pos0;

                fs.Seek(pos0 + 24, SeekOrigin.Begin);
                fs.Write(BitConverter.GetBytes((ulong)fileBase), 0, 8);
                fs.Seek(pos0 + 32, SeekOrigin.Begin);
                fs.Write(BitConverter.GetBytes((ulong)dirOffset), 0, 8);
                fs.Seek(0, SeekOrigin.End);
                fs.Write(BitConverter.GetBytes((ulong)pckSizeOut), 0, 8);
                fs.Write(Encoding.ASCII.GetBytes("GDPC"), 0, 4);
                fs.Flush(true);

                log = string.Format("patched: entries={0} pckStart={1} pckSize={2} dirOffset={3} size={4}",
                    recs.Count, pckStart, pckSizeOut, dirOffset, fs.Length);
            }
            if (File.Exists(fullOut))
            {
                try { File.Delete(fullOut); }
                catch (Exception ex)
                {
                    try { File.Delete(tmpOut); } catch { }
                    throw new Exception("改版文件正被占用（改版游戏可能正在运行）：\n" + fullOut + "\n\n请先关闭改版游戏，再点「保存并启动改版游戏」。\n（" + ex.Message + "）");
                }
            }
            try { File.Move(tmpOut, fullOut); }
            catch (Exception ex)
            {
                try { File.Delete(tmpOut); } catch { }
                throw new Exception("无法写入改版文件（可能被占用，或没有权限）：\n" + fullOut + "\n\n请先关闭正在运行的改版游戏；若仍失败，请关闭本工具、右键它 →「以管理员身份运行」后再试。\n（" + ex.Message + "）");
            }
            return log;
        }

        // ------------------------------------------------------------ settings files

        public static string[] ReadModSettings()
        {
            string aspect = "16:9";
            string scale = "1.0";
            string height = "0";
            string grid = "0";
            string level = "0";
            string photoAspects = "";
            string customAspects = "";
            string gameAspects = "0";
            string screenW = "0";
            string screenH = "0";
            string cameraEnhance = "0";
            string focalDisplay = "diag";
            string focalConvert = "0";
            string focalFactor = "1";
            string exposureEv = "0";
            string exposureOutside = "0";
            try
            {
                if (File.Exists(ModIniPath()))
                {
                    foreach (string line in File.ReadAllLines(ModIniPath(), Encoding.UTF8))
                    {
                        Match m = Regex.Match(line, @"^\s*aspect\s*=\s*""?([^""\r\n]+)""?\s*$");
                        if (m.Success) aspect = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*scale\s*=\s*([0-9.]+)\s*$");
                        if (m.Success) scale = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*height\s*=\s*([0-9]+)\s*$");
                        if (m.Success) height = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*grid\s*=\s*([01])\s*$");
                        if (m.Success) grid = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*level\s*=\s*([01])\s*$");
                        if (m.Success) level = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*photo_aspects\s*=\s*""?([^""\r\n]*)""?\s*$");
                        if (m.Success) photoAspects = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*custom_aspects\s*=\s*""?([^""\r\n]*)""?\s*$");
                        if (m.Success) customAspects = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*game_aspects\s*=\s*([01])\s*$");
                        if (m.Success) gameAspects = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*screen_w\s*=\s*([0-9]+)\s*$");
                        if (m.Success) screenW = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*screen_h\s*=\s*([0-9]+)\s*$");
                        if (m.Success) screenH = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*camera_enhance\s*=\s*([01])\s*$");
                        if (m.Success) cameraEnhance = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*focal_display\s*=\s*""?(\w+)""?\s*$");
                        if (m.Success) focalDisplay = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*focal_convert\s*=\s*([01])\s*$");
                        if (m.Success) focalConvert = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*focal_factor\s*=\s*([0-9.]+)\s*$");
                        if (m.Success) focalFactor = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*exposure_ev\s*=\s*(-?[0-9.]+)\s*$");
                        if (m.Success) exposureEv = m.Groups[1].Value.Trim();
                        m = Regex.Match(line, @"^\s*exposure_outside\s*=\s*([01])\s*$");
                        if (m.Success) exposureOutside = m.Groups[1].Value.Trim();
                    }
                }
            }
            catch { }
            return new string[] { aspect, scale, height, grid, level, photoAspects, customAspects, gameAspects, screenW, screenH, cameraEnhance, focalDisplay, focalConvert, focalFactor, exposureEv, exposureOutside };
        }

        public static void WriteModSettings(string aspect, string scale, string height, bool grid, bool level, string photoAspects, string customAspects, bool gameAspects, string screenW, string screenH, bool cameraEnhance, string focalDisplay, string focalConvert, string focalFactor, string exposureEv, string exposureOutside)
        {
            Directory.CreateDirectory(UserDataDir());
            var sb = new StringBuilder();
            sb.Append("[display]\n");
            sb.Append("aspect=\"").Append(aspect).Append("\"\n");
            sb.Append("scale=").Append(scale).Append("\n");
            sb.Append("height=").Append(height).Append("\n");
            sb.Append("grid=").Append(grid ? "1" : "0").Append("\n");
            sb.Append("level=").Append(level ? "1" : "0").Append("\n");
            if (photoAspects == null) photoAspects = "";
            sb.Append("photo_aspects=\"").Append(photoAspects).Append("\"\n");
            if (customAspects == null) customAspects = "";
            sb.Append("custom_aspects=\"").Append(customAspects).Append("\"\n");
            sb.Append("game_aspects=").Append(gameAspects ? "1" : "0").Append("\n");
            sb.Append("screen_w=").Append(string.IsNullOrEmpty(screenW) ? "0" : screenW).Append("\n");
            sb.Append("screen_h=").Append(string.IsNullOrEmpty(screenH) ? "0" : screenH).Append("\n");
            sb.Append("camera_enhance=").Append(cameraEnhance ? "1" : "0").Append("\n");
            sb.Append("focal_display=\"").Append(string.IsNullOrEmpty(focalDisplay) ? "diag" : focalDisplay).Append("\"\n");
            sb.Append("focal_convert=").Append(string.IsNullOrEmpty(focalConvert) ? "0" : focalConvert).Append("\n");
            sb.Append("focal_factor=").Append(string.IsNullOrEmpty(focalFactor) ? "1" : focalFactor).Append("\n");
            sb.Append("exposure_ev=").Append(string.IsNullOrEmpty(exposureEv) ? "0" : exposureEv).Append("\n");
            sb.Append("exposure_outside=").Append(string.IsNullOrEmpty(exposureOutside) ? "0" : exposureOutside).Append("\n");
            File.WriteAllText(ModIniPath(), sb.ToString(), new UTF8Encoding(false));
        }

        public static void SetStartStage(string stage)
        {
            Directory.CreateDirectory(UserDataDir());
            string path = ModIniPath();
            string text = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : "[display]\n";
            text = text.Replace("\r\n", "\n");
            var lines = new List<string>(text.Split('\n'));
            var outp = new List<string>();
            bool hasDisplay = false;
            foreach (string ln in lines)
            {
                if (ln.TrimStart().StartsWith("start_stage=")) continue;
                outp.Add(ln);
                if (!hasDisplay && ln.Trim() == "[display]") { hasDisplay = true; outp.Add("start_stage=\"" + stage + "\""); }
            }
            if (!hasDisplay) { outp.Insert(0, "start_stage=\"" + stage + "\""); outp.Insert(0, "[display]"); }
            File.WriteAllText(path, string.Join("\n", outp.ToArray()), new UTF8Encoding(false));
        }

        public static string ReadToolIni(string key)
        {
            try
            {
                if (File.Exists(ToolIniPath()))
                {
                    foreach (string line in File.ReadAllLines(ToolIniPath(), Encoding.UTF8))
                    {
                        if (line.StartsWith(key + "=")) return line.Substring(key.Length + 1).Trim();
                    }
                }
            }
            catch { }
            return "";
        }

        public static void WriteToolIni(string key, string value)
        {
            Directory.CreateDirectory(AppDataDir());
            var lines = new List<string>();
            bool done = false;
            try
            {
                if (File.Exists(ToolIniPath()))
                {
                    foreach (string line in File.ReadAllLines(ToolIniPath(), Encoding.UTF8))
                    {
                        if (line.StartsWith(key + "=")) { lines.Add(key + "=" + (value ?? "")); done = true; }
                        else if (line.Trim().Length > 0) lines.Add(line);
                    }
                }
            }
            catch { }
            if (!done) lines.Add(key + "=" + (value ?? ""));
            File.WriteAllLines(ToolIniPath(), lines.ToArray(), new UTF8Encoding(false));
        }

        public static string ReadToolGameExe() { return ReadToolIni("game_exe"); }
        public static void WriteToolGameExe(string exe) { WriteToolIni("game_exe", exe); }

        // ------------------------------------------------------------ detection

        public static string DetectGameExe()
        {
            // 1) Steam app uninstall registry entry (most reliable)
            string[] uninstallKeys = {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 3979330",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Steam App 3979330"
            };
            RegistryHive[] hives = { RegistryHive.LocalMachine, RegistryHive.CurrentUser };
            RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
            foreach (RegistryHive hive in hives)
            {
                foreach (RegistryView view in views)
                {
                    try
                    {
                        using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                        {
                            foreach (string sub in uninstallKeys)
                            {
                                using (RegistryKey k = baseKey.OpenSubKey(sub))
                                {
                                    if (k != null)
                                    {
                                        string loc = k.GetValue("InstallLocation") as string;
                                        if (!string.IsNullOrEmpty(loc))
                                        {
                                            string exe = Path.Combine(loc.Trim('"'), "nophenia.exe");
                                            if (File.Exists(exe)) return exe;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }
            }

            // 2) Steam path + libraryfolders.vdf
            try
            {
                string steam = null;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k != null) steam = k.GetValue("SteamPath") as string;
                }
                if (!string.IsNullOrEmpty(steam))
                {
                    steam = steam.Replace('/', '\\');
                    var dirs = new List<string>();
                    dirs.Add(Path.Combine(steam, "steamapps", "common", "nophenia"));
                    string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf))
                    {
                        string text = File.ReadAllText(vdf);
                        foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                        {
                            string lib = m.Groups[1].Value.Replace("\\\\", "\\");
                            dirs.Add(Path.Combine(lib, "steamapps", "common", "nophenia"));
                        }
                    }
                    foreach (string d in dirs)
                    {
                        string exe = Path.Combine(d, "nophenia.exe");
                        if (File.Exists(exe)) return exe;
                    }
                }
            }
            catch { }

            // 3) common locations
            string[] roots = {
                @"C:\SteamLibrary", @"D:\SteamLibrary", @"E:\SteamLibrary", @"F:\SteamLibrary",
                @"C:\Program Files (x86)\Steam", @"C:\Steam", @"D:\Steam", @"E:\Steam"
            };
            foreach (string r in roots)
            {
                string exe = Path.Combine(r, "steamapps", "common", "nophenia", "nophenia.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }
    }

    // ------------------------------------------------------------------ UI (WPF, Windows XP "Luna" look)

    public class MainWindow : Window
    {
        class GenState { public volatile bool Done; public Exception Error; }
        class LangItem { public string Code; public string Name; }
        static List<LangItem> LangItems = new List<LangItem>();
        static Dictionary<string, string> LangMap = new Dictionary<string, string>();
        static string LangCode = "zh";
        static bool LangEn = false;
        static string Tr(string s) { string v; if (s != null && LangMap.TryGetValue(s, out v)) return v; return s; }
        static string TrText(string s)
        {
            if (s == null) return s;
            string all = Tr(s);
            if (all != s) return all;
            if (s.Contains("\n"))
            {
                string[] parts = s.Split('\n');
                for (int i = 0; i < parts.Length; i++) parts[i] = Tr(parts[i]);
                return string.Join("\n", parts);
            }
            return s;
        }
        static void LoadLanguages()
        {
            LangItems.Clear(); LangMap.Clear(); LangCode = "zh"; LangEn = false;
            try
            {
                string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string ldir = Path.Combine(dir ?? ".", "lang");
                if (Directory.Exists(ldir))
                {
                    var files = Directory.GetFiles(ldir, "*.txt");
                    Array.Sort(files);
                    foreach (string f in files)
                    {
                        string code = Path.GetFileNameWithoutExtension(f);
                        string nm = code;
                        try
                        {
                            foreach (string ln in File.ReadAllLines(f, Encoding.UTF8))
                            {
                                if (ln.StartsWith("@name=")) { nm = ln.Substring(6).Trim(); break; }
                            }
                        }
                        catch { }
                        LangItems.Add(new LangItem { Code = code, Name = nm });
                    }
                }
                if (LangItems.Count == 0) LangItems.Add(new LangItem { Code = "zh", Name = "简体中文" });
                string want = PatchEngine.ReadToolIni("language");
                if (string.IsNullOrEmpty(want)) want = "zh";
                LangItem pick = null;
                foreach (LangItem it in LangItems) if (it.Code == want) pick = it;
                if (pick == null) pick = LangItems[0];
                LangCode = pick.Code;
                LangEn = LangCode == "en";
                string file = Path.Combine(ldir, LangCode + ".txt");
                if (File.Exists(file))
                {
                    foreach (string ln in File.ReadAllLines(file, Encoding.UTF8))
                    {
                        if (ln.StartsWith("@") || ln.StartsWith("#")) continue;
                        if (ln.Length < 2) continue;
                        int eq = ln.IndexOf('=', 1);
                        if (eq <= 0) continue;
                        string k = ln.Substring(0, eq);
                        string v = ln.Substring(eq + 1);
                        if (k.Length > 0 && !LangMap.ContainsKey(k)) LangMap[k] = v;
                    }
                }
            }
            catch { }
        }
        void ApplyLanguage()
        {
            if (LangMap.Count == 0) return;
            TranslateTree(this);
        }
        void TranslateTree(DependencyObject o)
        {
            if (o == null) return;
            var w = o as Window;
            if (w != null) w.Title = Tr(w.Title);
            var hcc = o as HeaderedContentControl;
            if (hcc != null && hcc.Header is string) hcc.Header = Tr((string)hcc.Header);
            var cc = o as ContentControl;
            if (cc != null && cc.Content is string) cc.Content = Tr((string)cc.Content);
            var tb = o as TextBlock;
            if (tb != null && tb.Text != null) tb.Text = TrText(tb.Text);
            var cb = o as ComboBox;
            if (cb != null)
            {
                int si = cb.SelectedIndex;
                bool oldSync = _langSyncing;
                _langSyncing = true;
                for (int i = 0; i < cb.Items.Count; i++)
                {
                    var it = cb.Items[i] as string;
                    if (it != null) cb.Items[i] = Tr(it);
                }
                if (si >= 0 && si < cb.Items.Count) cb.SelectedIndex = si;
                _langSyncing = oldSync;
            }
            var box = o as TextBox;
            if (box != null && box.IsReadOnly && box.Text != null) box.Text = TrText(box.Text);
            foreach (object ch in LogicalTreeHelper.GetChildren(o))
            {
                var d = ch as DependencyObject;
                if (d != null) TranslateTree(d);
            }
        }

        readonly string[] AspectCodes = { "16:9", "4:3", "16:10", "3:2", "21:9", "65:24", "32:9" };
        readonly string[] AspectLabels = {
            "16:9   — 宽屏（默认）",
            "4:3    — 原版比例",
            "16:10  — 笔记本常见",
            "3:2    — 轻薄本 / 平板",
            "21:9   — 超宽（电影宽银幕）",
            "65:24  — XPan 全景画幅",
            "32:9   — 超超宽"
        };
        // short descriptions for the checklist (same order as AspectCodes)
        readonly string[] AspectDescs = {
            "经典屏幕比例",
            "手机/m43/4433中画幅",
            "部分笔记本/平板屏幕比例",
            "经典全画幅",
            "带鱼屏比例",
            "Xpan-宽幅135",
            "超宽带鱼屏"
        };
        readonly string[] ScaleCodes = { "1.0", "1.5", "2.0" };
        readonly string[] FocalModes = { "diag", "horiz", "vert" };
        readonly string[] FocalLabels = { "等效135焦距 - 对角线", "等效135焦距 - 水平", "等效135焦距 - 垂直" };
        readonly string[] StageIds = { "stage_waterpark", "apartment_balcony", "stage_clocks", "stage_pipedream", "stage_canyon", "stage_normal", "stage_tvs", "stage_underwater", "stage_kasei", "stage_maze", "stage_blocks", "stage_quarters", "stage_vision", "stage_realistic_outside", "stage_hills", "stage_chess", "stage_bryce_day", "stage_dandelion", "stage_park", "stage_snowy_street_after", "stage_apartment", "stage_ash", "stage_background", "stage_backrooms", "stage_beach", "stage_bedroom", "stage_end", "stage_flowerfield", "stage_fog", "stage_garage_block", "stage_greenhouse", "stage_here", "stage_neighbourhood", "stage_overlook", "stage_parking_lot", "stage_sewer", "stage_snowy_quarters", "stage_snowy_street", "stage_spider_lily", "stage_sunflower", "stage_swing", "stage_tethered", "stage_warehouse", "upwards_metro" };
        readonly string[] StageLabels = { "stage_waterpark · world_waterpark", "apartment_balcony · world_apartment_balcony", "stage_clocks · world_clocks", "stage_pipedream · world_pipes", "stage_canyon · world_desert", "stage_normal · world_normal", "stage_tvs · world_nurture", "stage_underwater · world_underwater", "stage_kasei · world_mars", "stage_maze · world_maze", "stage_blocks · world_blocks", "stage_quarters · world_quarters", "stage_vision · world_vision", "stage_realistic_outside · world_realistic_field", "stage_hills · world_hills", "stage_chess · world_chess", "stage_bryce_day · world_bryce_3d", "stage_dandelion · world_dandelion", "stage_park · world_park", "stage_snowy_street_after · world_snowy_street_after", "stage_apartment · world_homeside", "stage_ash · world_ash", "stage_background · world_background", "stage_backrooms · world_backrooms", "stage_beach · world_beach", "stage_bedroom · world_bedroom", "stage_end · world_end", "stage_flowerfield · world_flower_field", "stage_fog · world_fog", "stage_garage_block · world_garage_block", "stage_greenhouse · world_greenhouse", "stage_here · world_lavender", "stage_neighbourhood · world_neighbourhood", "stage_overlook · world_overlook", "stage_parking_lot · world_parking_lot", "stage_sewer · world_sewer", "stage_snowy_quarters · world_snowy_quarter", "stage_snowy_street · world_snowy_street", "stage_spider_lily · world_spider_lily", "stage_sunflower · world_sunflower", "stage_swing · world_swing", "stage_tethered · world_roots", "stage_warehouse · world_warehouse", "upwards_metro · world_metro" };
        readonly string[] ScaleLabels = {
            "关闭 — 原生分辨率",
            "1.5× — 超采样",
            "2.0× — 更强的超采样"
        };

        ComboBox cbScale;
        ComboBox cbFocalDisplay;
        ComboBox cbLang;
        bool _langSyncing;
        CheckBox cbFocalConvert;
        TextBox tbFocalFactor;
        CheckBox cbExposureOutside;
        string _exposureEv = "0";
        TextBlock lblGame;
        TextBlock lblMod;
        TextBlock lblVersion;
        TextBlock lblModEnv;
        TextBox tbLog;
        StackPanel _progRow;
        ProgressBar pbGen;
        TextBlock lblGenPct;
        Slider slRender;
        TextBox tbRender;
        TextBlock lblRenderInfo;
        CheckBox cbGrid;
        CheckBox cbLevel;
        CheckBox cbGameAspect;
        CheckBox cbCameraEnhance;
        StackPanel _photoBody;
        TextBox tbCustomW;
        TextBox tbCustomH;
        List<string> _customList = new List<string>();
        StackPanel paAspectList;
        TextBlock lblRenderPct;
        List<CheckBox> _paBoxes = new List<CheckBox>();
        List<string> _allCodes = new List<string>();
        HashSet<string> _checkedAspects = new HashSet<string>();
        string _screenAspectCode = "";
        RadioButton rbAutoScreen;
        RadioButton rbManualScreen;
        TextBlock lblScreenAuto;
        TextBox tbScreenW;
        TextBox tbScreenH;
        int _detW = 0;
        int _detH = 0;
        string gameExe = "";
        bool _syncing = false;
        int _screenW = 0;
        int _screenH = 0;

        static SolidColorBrush SB(int r, int g, int b)
        {
            var x = new SolidColorBrush(Color.FromRgb((byte)r, (byte)g, (byte)b));
            x.Freeze();
            return x;
        }

        static LinearGradientBrush LG(Color a, Color b, bool horizontal)
        {
            var x = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = horizontal ? new Point(1, 0) : new Point(0, 1) };
            x.GradientStops.Add(new GradientStop(a, 0));
            x.GradientStops.Add(new GradientStop(b, 1));
            return x;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public short dmOrientation, dmPaperSize, dmPaperLength, dmPaperWidth, dmScale, dmCopies, dmDefaultSource, dmPrintQuality;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi, EntryPoint = "EnumDisplaySettingsA")]
        static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll")]
        static extern uint GetDpiForSystem();

        void ReadScreenSize()
        {
            try
            {
                var dm = new DEVMODE();
                dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                if (EnumDisplaySettings(null, -1, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
                {
                    _screenW = dm.dmPelsWidth;
                    _screenH = dm.dmPelsHeight;
                }
            }
            catch { }
            if (_screenW <= 0 || _screenH <= 0)
            {
                try
                {
                    double sc = 1.0;
                    try { sc = GetDpiForSystem() / 96.0; } catch { }
                    _screenW = (int)Math.Round(SystemParameters.PrimaryScreenWidth * sc);
                    _screenH = (int)Math.Round(SystemParameters.PrimaryScreenHeight * sc);
                }
                catch { _screenW = 1920; _screenH = 1080; }
            }
        }

        static double ParseAspectRatio(string code)
        {
            switch (code)
            {
                case "4:3": return 4.0 / 3.0;
                case "16:10": return 16.0 / 10.0;
                case "3:2": return 3.0 / 2.0;
                case "16:9": return 16.0 / 9.0;
                case "21:9": return 21.0 / 9.0;
                case "65:24": return 65.0 / 24.0;
                case "32:9": return 32.0 / 9.0;
            }
            try
            {
                string[] p = (code ?? "").Split(':');
                if (p.Length == 2)
                {
                    double a, b;
                    if (double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out a) &&
                        double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out b) && a > 0 && b > 0)
                        return a / b;
                }
            }
            catch { }
            return 0;
        }

        static double AspectNumber(string code)
        {
            double r = ParseAspectRatio(code);
            return r > 0 ? r : 16.0 / 9.0;
        }

        string ScreenAspectCode()
        {
            double r = (double)_screenW / Math.Max(1.0, (double)_screenH);
            for (int i = 0; i < AspectCodes.Length; i++)
            {
                double cr = ParseAspectRatio(AspectCodes[i]);
                if (Math.Abs(cr - r) <= 0.01 * r) return AspectCodes[i];
            }
            return _screenW + ":" + _screenH;
        }

        int CurrentMaxHeight()
        {
            // native (平时) render height follows the SCREEN, not the photo aspect
            return Math.Max(1, _screenH);
        }

        void ApplySliderRange(int max)
        {
            int lo = Math.Min(480, max);
            if (max >= slRender.Minimum)
            {
                if (slRender.Maximum != max) slRender.Maximum = max;
                if (slRender.Minimum != lo) slRender.Minimum = lo;
            }
            else
            {
                if (slRender.Minimum != lo) slRender.Minimum = lo;
                if (slRender.Maximum != max) slRender.Maximum = max;
            }
        }

        void UpdateRenderInfo()
        {
            if (lblRenderInfo == null || slRender == null) return;
            double a = (double)_screenW / Math.Max(1.0, (double)_screenH);
            int max = CurrentMaxHeight();
            int lo = Math.Min(480, max);
            int v;
            if (tbRender == null || !int.TryParse((tbRender.Text ?? "").Trim(), out v)) return;
            int cv = v;
            if (cv < lo) cv = lo;
            if (cv > max) cv = max;
            if (lblRenderPct != null) lblRenderPct.Text = string.Format(Tr("= {0}% 原版游戏渲染分辨率。"), (int)Math.Round(cv / 480.0 * 100.0));
            int w;
            int hShow = cv;
            if (cv >= max)
            {
                if (_screenW / a >= _screenH) { hShow = _screenH; w = (int)Math.Round(_screenH * a); }
                else { w = _screenW; hShow = (int)Math.Round(_screenW / a); }
            }
            else
            {
                w = (int)Math.Round(cv * a);
            }
            string range;
            if (max <= 480) range = string.Format(Tr("此画幅在本屏原生只有 {0} 像素高，可能会产生显示BUG · 当前屏幕 {1}×{2} "), max, _screenW, _screenH);
            else range = string.Format(Tr("可调范围：480 – {0}   ·  当前屏幕 {1}×{2}"), max, _screenW, _screenH);
            lblRenderInfo.Text = string.Format(Tr("{0}  ·  画面 {1}×{2}{3}"), range, w, hShow, cv >= max ? Tr("（点对点渲染）") : (cv <= lo ? Tr("（垂直方向分辨率等同原版）") : ""));
        }

        void CommitRenderBox()
        {
            if (_syncing || slRender == null || tbRender == null) return;
            int max = CurrentMaxHeight();
            int lo = Math.Min(480, max);
            int v;
            if (!int.TryParse((tbRender.Text ?? "").Trim(), out v)) v = (int)Math.Round(slRender.Value);
            if (v < lo) v = lo;
            if (v > max) v = max;
            _syncing = true;
            tbRender.Text = v.ToString();
            slRender.Value = v;
            _syncing = false;
            UpdateRenderInfo();
        }

        void UpdateRenderRange(bool keepMax)
        {
            int max = CurrentMaxHeight();
            int lo = Math.Min(480, max);
            double cur = keepMax ? max : Math.Min(slRender.Value, max);
            if (cur < lo) cur = lo;
            _syncing = true;
            if (cur <= slRender.Maximum) slRender.Value = Math.Round(cur);
            ApplySliderRange(max);
            slRender.Value = Math.Round(cur);
            tbRender.Text = ((int)Math.Round(slRender.Value)).ToString();
            _syncing = false;
            UpdateRenderInfo();
        }

        public MainWindow()
        {
            LoadLanguages();
            ReadScreenSize();
            _detW = _screenW;
            _detH = _screenH;
            BuildUi();
            LoadState();
            RefreshState();
            ApplyLanguage();
        }

        void BuildUi()
        {
            Title = "nophenia 宽屏补丁 & 拍照模式增强工具";
            Width = 950;
            Height = 900;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("SimSun");
            FontSize = 12;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            var root = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), BorderBrush = LG(Color.FromRgb(8, 49, 217), Color.FromRgb(0, 19, 140), false), Background = Brushes.White };
            root.Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 2, Opacity = 0.35, Color = Colors.Black };
            Content = root;

            // XP Luna window frame: three 1px bevel rings (colours taken from winxp.si / real Luna):
            //   #0831d9 / #00138c  ->  #166aee / #001ea0  ->  #0855dd / #003bda
            var frame2 = new Border { CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1), BorderBrush = LG(Color.FromRgb(22, 106, 238), Color.FromRgb(0, 30, 160), false) };
            root.Child = frame2;
            var frame3 = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), BorderBrush = LG(Color.FromRgb(8, 85, 221), Color.FromRgb(0, 59, 218), false) };
            frame2.Child = frame3;

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            frame3.Child = grid;

            // ---------- title bar (XP Luna blue gradient)
            // XP Luna title bar gradient — exact stops from winxp.si (which replicates real Luna):
            //   linear-gradient(#0997ff, #0053ee 8%, #0050ee 40%, #06f 88% 93%, #005bff 95%, #003dd7 96% 100%)
            var tbGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(9, 151, 255), 0.00));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 83, 238), 0.08));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 80, 238), 0.40));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 102, 255), 0.88));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 102, 255), 0.93));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 91, 255), 0.95));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 61, 215), 0.96));
            tbGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 61, 215), 1.00));

            var titleBar = new Border { CornerRadius = new CornerRadius(5, 5, 0, 0), Background = tbGrad };
            Grid.SetRow(titleBar, 0);
            grid.Children.Add(titleBar);

            var titleDock = new DockPanel { LastChildFill = false };
            titleBar.Child = titleDock;

            var titleIcon = LoadPng("assets\\appicon.png");
            if (titleIcon != null)
            {
                titleIcon.Width = 18; titleIcon.Height = 18;
                titleIcon.VerticalAlignment = VerticalAlignment.Center;
                titleIcon.Margin = new Thickness(8, 0, 0, 0);
                DockPanel.SetDock(titleIcon, Dock.Left);
                titleDock.Children.Add(titleIcon);
            }
            var titleText = new TextBlock { Text = "nophenia 宽屏补丁 & 拍照模式增强工具", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(titleIcon != null ? 6 : 11, 0, 0, 0) };
            titleText.Effect = new DropShadowEffect { BlurRadius = 0.5, ShadowDepth = 1, Opacity = 1.0, Color = Color.FromRgb(15, 16, 137) };
            DockPanel.SetDock(titleText, Dock.Left);
            titleDock.Children.Add(titleText);

            var capPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 3, 0) };
            capPanel.Children.Add(MakeCaption("min"));
            capPanel.Children.Add(MakeCaption("max"));
            capPanel.Children.Add(MakeCaption("close"));
            DockPanel.SetDock(capPanel, Dock.Right);
            titleDock.Children.Add(capPanel);

            titleBar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            // ---------- body: left task pane + right content
            var bodyGrid = new Grid();
            Grid.SetRow(bodyGrid, 1);
            grid.Children.Add(bodyGrid);
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(204) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ----- task pane (like the XP "Security Center" sidebar)
            var pane = new Border
            {
                Margin = new Thickness(10, 10, 4, 10),
                CornerRadius = new CornerRadius(6),
                BorderBrush = SB(140, 170, 212),
                BorderThickness = new Thickness(1),
                Background = LG(Color.FromRgb(242, 248, 255), Color.FromRgb(213, 228, 250), false)
            };
            var paneStack = new StackPanel();
            var paneDock = new DockPanel { LastChildFill = true };
            pane.Child = paneDock;

            var paneHeader = new Border
            {
                CornerRadius = new CornerRadius(5, 5, 0, 0),
                Background = LG(Color.FromRgb(62, 112, 205), Color.FromRgb(116, 164, 233), false),
                Padding = new Thickness(9, 4, 9, 5)
            };
            paneHeader.Child = new TextBlock { Text = "帮助", Foreground = Brushes.White, FontWeight = FontWeights.Bold, FontSize = 12 };
            paneStack.Children.Add(paneHeader);

            var paneBody = new StackPanel { Margin = new Thickness(9, 2, 9, 8) };
            paneStack.Children.Add(paneBody);
            paneBody.Children.Add(Link("打开截图文件夹", DoOpenGallery));
            paneBody.Children.Add(Link("使用说明（README）", DoOpenReadme));

            paneBody.Children.Add(new Border { Height = 1, Background = SB(168, 190, 222), Margin = new Thickness(0, 10, 0, 6) });
            paneBody.Children.Add(new TextBlock
            {
                Text = "本补丁工具不会修改原版游戏，也不会修改游戏存档文件。\n\n修改设定后需要点击「生成并启动增强版游戏」，后续可以通过桌面快捷方式进入增强版游戏。",
                FontSize = 11,
                Foreground = SB(70, 84, 110),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 16
            });

            var paneFoot = new TextBlock { Text = (LangEn ? "Version v" : "版本号 v") + PatchEngine.Version + "\nBy @Steel_Cry &\nDeepSeek-V4.1-Flash-1214", FontSize = 10, Foreground = SB(110, 128, 158), Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap };
            paneBody.Children.Add(paneFoot);
            var langRow = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            langRow.Children.Add(new TextBlock { Text = "Language:", FontSize = 11, Foreground = SB(70, 84, 110), Margin = new Thickness(0, 0, 0, 2) });
            cbLang = new ComboBox { Width = 138, Height = 22, FontSize = 11, Margin = new Thickness(0, 2, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            _langSyncing = true;
            foreach (LangItem li in LangItems) cbLang.Items.Add(li.Name);
            int li0 = 0; for (int i = 0; i < LangItems.Count; i++) if (LangItems[i].Code == LangCode) li0 = i;
            cbLang.SelectedIndex = li0;
            _langSyncing = false;
            cbLang.SelectionChanged += delegate
            {
                if (_langSyncing) return;
                int i = cbLang.SelectedIndex;
                if (i < 0 || i >= LangItems.Count) return;
                try { PatchEngine.WriteToolIni("language", LangItems[i].Code); } catch { }
                MessageBox.Show(this, "语言已保存，重启本工具后生效。\nLanguage saved — restart the tool to apply.", "语言 / Language", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            langRow.Children.Add(cbLang);
            paneBody.Children.Add(langRow);
            var mascot = LoadPng("assets\\mascot.png");
            if (mascot != null)
            {
                mascot.Width = 154;
                mascot.HorizontalAlignment = HorizontalAlignment.Left;
                mascot.Margin = new Thickness(12, 10, 0, 8);
                mascot.ToolTip = "小狼娘，由DeepSeek扮演";
                mascot.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Opacity = 0.28, Color = Color.FromRgb(40, 60, 110) };
                DockPanel.SetDock(mascot, Dock.Bottom);
                paneDock.Children.Add(mascot);
            }
            paneDock.Children.Add(paneStack);
            Grid.SetColumn(pane, 0);
            bodyGrid.Children.Add(pane);

            // ----- right content
            var right = new StackPanel { Margin = new Thickness(16, 9, 18, 8) };
            Grid.SetColumn(right, 1);
            bodyGrid.Children.Add(right);

            right.Children.Add(new TextBlock { Text = "nophenia 宽屏补丁 & 拍照模式增强工具", FontSize = 19, FontWeight = FontWeights.Bold, Foreground = SB(10, 36, 106) });
            right.Children.Add(new TextBlock { Text = "适用于 nophenia v1.03 Steam版本", FontSize = 11.5, Foreground = SB(95, 105, 122), Margin = new Thickness(0, 1, 0, 0) });

            // ---- 游戏位置（顶部常驻）
            right.Children.Add(SectionBand("nophenia.exe路径", Color.FromRgb(213, 227, 248), Color.FromRgb(241, 246, 255), Color.FromRgb(10, 36, 106), Color.FromRgb(158, 184, 222)));
            var gameRow = new StackPanel { Orientation = Orientation.Horizontal };
            lblGame = new TextBlock { Width = 400, FontSize = 12, Foreground = SB(30, 30, 30), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            gameRow.Children.Add(lblGame);
            var btnRedetect = new Button { Content = "自动搜索游戏位置", MinWidth = 120, Height = 24, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(8, 0, 8, 0) };
            btnRedetect.Click += delegate { DoRedetect(); };
            gameRow.Children.Add(btnRedetect);
            var btnBrowse = new Button { Content = "浏览…", MinWidth = 56, Height = 24, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(8, 0, 8, 0) };
            btnBrowse.Click += delegate { BrowseGame(); };
            gameRow.Children.Add(btnBrowse);
            right.Children.Add(gameRow);
            lblVersion = new TextBlock { FontSize = 11.5, Foreground = SB(20, 100, 40), Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis, Text = "游戏版本：检测中…" };
            right.Children.Add(lblVersion);
            lblModEnv = new TextBlock { FontSize = 11.5, Foreground = SB(30, 70, 150), Margin = new Thickness(0, 1, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            right.Children.Add(lblModEnv);
            lblMod = new TextBlock { FontSize = 11.5, Foreground = SB(100, 100, 100), Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            right.Children.Add(lblMod);

            // ---- tabs
            var tabs = new TabControl { Margin = new Thickness(0, 6, 0, 0), Background = Brushes.Transparent, BorderBrush = SB(150, 170, 200), BorderThickness = new Thickness(1), Padding = new Thickness(0) };
            var tabWide = new TabItem { Header = "屏幕比例与分辨率" };
            var tabPhoto = new TabItem { Header = "拍照模式增强工具" };
            var widePanel = new StackPanel { Margin = new Thickness(2, 6, 2, 4) };
            var photoPanel = new StackPanel { Margin = new Thickness(2, 6, 2, 4) };
            tabWide.Content = widePanel;
            tabPhoto.Content = photoPanel;
            tabs.Items.Add(tabWide);
            tabs.Items.Add(tabPhoto);
            right.Children.Add(tabs);

            // ======== 宽屏与清晰度 ========
            widePanel.Children.Add(SectionBand("输出分辨率", Color.FromRgb(204, 236, 236), Color.FromRgb(240, 252, 252), Color.FromRgb(18, 78, 86), Color.FromRgb(130, 190, 196)));
            var scrRow1 = new StackPanel { Orientation = Orientation.Horizontal };
            rbAutoScreen = new RadioButton { Content = "自动检测", IsChecked = true, GroupName = "outres", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            scrRow1.Children.Add(rbAutoScreen);
            lblScreenAuto = new TextBlock { FontSize = 12, Foreground = SB(45, 65, 85), VerticalAlignment = VerticalAlignment.Center };
            scrRow1.Children.Add(lblScreenAuto);
            widePanel.Children.Add(scrRow1);
            var scrRow2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            rbManualScreen = new RadioButton { Content = "手动指定", GroupName = "outres", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            scrRow2.Children.Add(rbManualScreen);
            scrRow2.Children.Add(new TextBlock { Text = "宽", FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = SB(30, 30, 30), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 3, 0) });
            tbScreenW = new TextBox { Width = 56, Height = 22, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, IsEnabled = false };
            scrRow2.Children.Add(tbScreenW);
            scrRow2.Children.Add(new TextBlock { Text = "×", FontSize = 12, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 0, 5, 0) });
            scrRow2.Children.Add(new TextBlock { Text = "高", FontSize = 12.5, FontWeight = FontWeights.Bold, Foreground = SB(30, 30, 30), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 3, 0) });
            tbScreenH = new TextBox { Width = 56, Height = 22, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, IsEnabled = false };
            scrRow2.Children.Add(tbScreenH);
            widePanel.Children.Add(scrRow2);
            widePanel.Children.Add(new TextBlock { Text = "指定高于实际屏幕分辨率的数值不会提高截图的像素量。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) });
            widePanel.Children.Add(new TextBlock { Text = "可以指定非屏幕原生比例的像素数，游戏可以正常显示。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 1, 0, 0) });

            widePanel.Children.Add(SectionBand("渲染分辨率", Color.FromRgb(226, 216, 246), Color.FromRgb(247, 243, 255), Color.FromRgb(72, 42, 122), Color.FromRgb(196, 180, 226)));
            var rrRow = new StackPanel { Orientation = Orientation.Horizontal };
            slRender = new Slider { Width = 260, Minimum = 480, Maximum = 945, SmallChange = 5, LargeChange = 30, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 8, 0) };
            tbRender = new TextBox { Width = 52, Height = 22, VerticalContentAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, FontSize = 12, Margin = new Thickness(0, 0, 6, 0) };
            rrRow.Children.Add(slRender);
            rrRow.Children.Add(tbRender);
            rrRow.Children.Add(new TextBlock { Text = "垂直像素", FontSize = 11.5, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            lblRenderPct = new TextBlock { Text = "= 100% 原版游戏分辨率", FontSize = 11.5, Foreground = SB(20, 70, 120), FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            rrRow.Children.Add(lblRenderPct);
            widePanel.Children.Add(rrRow);
            widePanel.Children.Add(new TextBlock { Text = "原版游戏垂直分辨率为480，数值越高画面越清晰，数值过高会破坏原有氛围感。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) });
            lblRenderInfo = new TextBlock { FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) };
            widePanel.Children.Add(lblRenderInfo);

            widePanel.Children.Add(SectionBand("超采样", Color.FromRgb(251, 227, 184), Color.FromRgb(254, 245, 225), Color.FromRgb(122, 75, 0), Color.FromRgb(226, 190, 122)));
            cbScale = new ComboBox { Width = 300, Height = 25, HorizontalAlignment = HorizontalAlignment.Left, FontSize = 12 };
            foreach (string s in ScaleLabels) cbScale.Items.Add(s);
            cbScale.SelectedIndex = 0;
            widePanel.Children.Add(cbScale);
            widePanel.Children.Add(new TextBlock { Text = "超采样只影响3D部分的图像质量，作者认为影响极小。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) });

            // ======== 拍照模式增强 ========
            cbCameraEnhance = new CheckBox { Content = "启用拍照模式增强（默认关闭）", FontSize = 12.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            photoPanel.Children.Add(cbCameraEnhance);
            photoPanel.Children.Add(new TextBlock { Text = "此页面设置不会影响屏幕比例与分辨率的设定。若不需要下方所示功能，就不需要打开。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 4), TextWrapping = TextWrapping.Wrap });
            _photoBody = new StackPanel();
            var rollRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            var cbRollFixed = new CheckBox { Content = "相机滚转轴控制（Z / C / X）", IsChecked = true, IsEnabled = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            rollRow.Children.Add(cbRollFixed);
            _photoBody.Children.Add(rollRow);
            var evFakeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
            var cbEvFixed = new CheckBox { Content = "启用曝光补偿（; / '，即分号和引号）", IsChecked = true, IsEnabled = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            evFakeRow.Children.Add(cbEvFixed);
            _photoBody.Children.Add(evFakeRow);
            var slowRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
            var cbSlowFixed = new CheckBox { Content = "缓慢移动相机（Shift）", IsChecked = true, IsEnabled = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            slowRow.Children.Add(cbSlowFixed);
            var cbHudFixed = new CheckBox { Content = "隐藏/显示相机UI（B）", IsChecked = true, IsEnabled = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            slowRow.Children.Add(cbHudFixed);
            _photoBody.Children.Add(slowRow);
            var hintRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
            var cbHintFixed = new CheckBox { Content = "键位提示拓展", IsChecked = true, IsEnabled = false, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            hintRow.Children.Add(cbHintFixed);
            _photoBody.Children.Add(hintRow);
            _photoBody.Children.Add(SectionBand("画幅设置", Color.FromRgb(213, 237, 196), Color.FromRgb(242, 251, 234), Color.FromRgb(38, 84, 24), Color.FromRgb(160, 200, 140)));
            _photoBody.Children.Add(new TextBlock { Text = "拍照模式下可以按【 / 】在已选定的画幅间切换", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) });
            var aspectBox = new Border { Margin = new Thickness(0, 4, 0, 2), CornerRadius = new CornerRadius(4), BorderBrush = SB(178, 196, 220), BorderThickness = new Thickness(1), Background = SB(252, 253, 255), Padding = new Thickness(5, 2, 2, 2) };
            var aspectScroll = new ScrollViewer { Height = 90, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
            paAspectList = new StackPanel { Margin = new Thickness(0) };
            aspectScroll.Content = paAspectList;
            aspectBox.Child = aspectScroll;
            _photoBody.Children.Add(aspectBox);
            cbGameAspect = new CheckBox { Content = "允许拍照模式外按【 / 】切换画幅（默认关闭）", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            _photoBody.Children.Add(cbGameAspect);
            _photoBody.Children.Add(new TextBlock { Text = "不建议开启，如需指定特殊显示比例，建议用另一页的手动指定功能。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 1, 0, 0) });
            var caRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            caRow.Children.Add(new TextBlock { Text = "自定义画幅：", FontSize = 11.5, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
            caRow.Children.Add(new TextBlock { Text = "宽", FontSize = 11.5, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 3, 0) });
            tbCustomW = new TextBox { Width = 50, Height = 22, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
            caRow.Children.Add(tbCustomW);
            caRow.Children.Add(new TextBlock { Text = ":", FontSize = 12, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 3, 0) });
            tbCustomH = new TextBox { Width = 50, Height = 22, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
            caRow.Children.Add(tbCustomH);
            var btnAddCustom = new Button { Content = "添加", MinWidth = 48, Height = 22, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(8, 0, 8, 0), FontSize = 11.5 };
            caRow.Children.Add(btnAddCustom);
            caRow.Children.Add(new TextBlock { Text = "只允许添加4:3 ～ 32:9 之间的画幅", FontSize = 11, Foreground = SB(95, 105, 115), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
            _photoBody.Children.Add(caRow);

            _photoBody.Children.Add(SectionBand("取景辅助UI", Color.FromRgb(204, 236, 236), Color.FromRgb(240, 252, 252), Color.FromRgb(18, 78, 86), Color.FromRgb(130, 190, 196)));
            var pcRow = new StackPanel { Orientation = Orientation.Horizontal };
            cbGrid = new CheckBox { Content = "三分线", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 16, 0) };
            cbLevel = new CheckBox { Content = "水平仪", FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
            pcRow.Children.Add(cbGrid);
            pcRow.Children.Add(cbLevel);
            _photoBody.Children.Add(pcRow);
            _photoBody.Children.Add(new TextBlock { Text = "拍照模式下会有键位提示，与原版风格一致。", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });

            _photoBody.Children.Add(SectionBand("焦距显示", Color.FromRgb(204, 236, 236), Color.FromRgb(240, 252, 252), Color.FromRgb(18, 78, 86), Color.FromRgb(130, 190, 196)));
            var fdRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
            fdRow.Children.Add(new TextBlock { Text = "拍照时右下角显示：", FontSize = 11.5, Foreground = SB(60, 60, 60), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            cbFocalDisplay = new ComboBox { Width = 280, Height = 25, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string s in FocalLabels) cbFocalDisplay.Items.Add(s);
            cbFocalDisplay.SelectedIndex = 0;
            fdRow.Children.Add(cbFocalDisplay);
            _photoBody.Children.Add(fdRow);
            var fcRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            cbFocalConvert = new CheckBox { Content = "额外焦距换算 - 转换系数：", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            fcRow.Children.Add(cbFocalConvert);
            tbFocalFactor = new TextBox { Width = 56, Height = 22, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, IsEnabled = false, ToolTip = "0.05 ～ 30" };
            fcRow.Children.Add(tbFocalFactor);
            _photoBody.Children.Add(fcRow);
            _photoBody.Children.Add(new TextBlock { Text = "用于换算焦距，APSC填1.5，4433填0.8", FontSize = 11, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 2, 0, 0) });
            var evRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            cbExposureOutside = new CheckBox { Content = "退出拍照模式时保持曝光补偿效果", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center };
            evRow.Children.Add(cbExposureOutside);
            _photoBody.Children.Add(evRow);

            photoPanel.Children.Add(_photoBody);

            // ---- handlers
            slRender.ValueChanged += delegate
            {
                if (_syncing) return;
                _syncing = true;
                tbRender.Text = ((int)Math.Round(slRender.Value)).ToString();
                _syncing = false;
                UpdateRenderInfo();
            };
            tbRender.TextChanged += delegate { if (_syncing) return; UpdateRenderInfo(); };
            tbRender.LostFocus += delegate { CommitRenderBox(); };
            tbRender.KeyDown += (s, e) => { if (e.Key == Key.Enter) { CommitRenderBox(); e.Handled = true; } };
            btnAddCustom.Click += delegate
            {
                int cw, ch;
                if (!int.TryParse((tbCustomW.Text ?? "").Trim(), out cw) || !int.TryParse((tbCustomH.Text ?? "").Trim(), out ch) || cw <= 0 || ch <= 0)
                {
                    MessageBox.Show(this, "自定义画幅请填两个正整数：宽 和 高（比如 239 和 100）。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                double rr = (double)cw / (double)ch;
                if (rr < (4.0 / 3.0) - 0.002 || rr > (32.0 / 9.0) + 0.002)
                {
                    MessageBox.Show(this, "比例超限，请确保自定义比例在 4:3 ～ 32:9", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                string code = ReduceRatio(cw, ch);
                if (Array.IndexOf(AspectCodes, code) >= 0)
                {
                    MessageBox.Show(this, "「" + code + "」是内置画幅，无需重复添加。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (_customList.Contains(code))
                {
                    MessageBox.Show(this, "这个自定义画幅已经有了。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                _customList.Add(code);
                _checkedAspects.Add(code);
                tbCustomW.Text = ""; tbCustomH.Text = "";
                RebuildAspectLists();
                SetStatus(string.Format(Tr("已添加自定义画幅 {0}。"), code));
            };
            rbAutoScreen.Checked += delegate { if (_syncing) return; ApplyScreenSetting(); };
            rbManualScreen.Checked += delegate { if (_syncing) return; ApplyScreenSetting(); };
            tbScreenW.LostFocus += delegate { if (_syncing) return; ApplyScreenSetting(); };
            tbScreenH.LostFocus += delegate { if (_syncing) return; ApplyScreenSetting(); };
            tbScreenW.KeyDown += (s, e) => { if (e.Key == Key.Enter) { ApplyScreenSetting(); e.Handled = true; } };
            tbScreenH.KeyDown += (s, e) => { if (e.Key == Key.Enter) { ApplyScreenSetting(); e.Handled = true; } };
            cbCameraEnhance.Checked += delegate { if (_syncing) return; ApplyCameraEnhanceUi(); };
            cbCameraEnhance.Unchecked += delegate { if (_syncing) return; ApplyCameraEnhanceUi(); };
            cbFocalConvert.Checked += delegate { if (_syncing) return; tbFocalFactor.IsEnabled = true; };
            cbFocalConvert.Unchecked += delegate { if (_syncing) return; tbFocalFactor.IsEnabled = false; };
            tbFocalFactor.LostFocus += delegate { if (_syncing) return; CommitFocalFactor(); };
            tbFocalFactor.KeyDown += (s, e) => { if (e.Key == Key.Enter) { CommitFocalFactor(); e.Handled = true; } };

            // ---- bottom: one primary button + status
            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            var btnLaunch = new Button { Content = "生成并启动增强版游戏", MinWidth = 190, Height = 28, Margin = new Thickness(0, 0, 0, 0), Padding = new Thickness(10, 0, 10, 0), FontWeight = FontWeights.Bold };
            btnLaunch.Click += delegate { DoLaunch(); };
            btnRow.Children.Add(btnLaunch);
            var btnShortcut = new Button { Content = "为增强版游戏创建桌面快捷方式", MinWidth = 190, Height = 28, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 0, 10, 0) };
            btnShortcut.Click += delegate { DoDesktopShortcut(); };
            btnRow.Children.Add(btnShortcut);
            var btnStage = new Button { Content = "以特定关卡开始游戏", MinWidth = 190, Height = 28, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 0, 10, 0) };
            btnStage.Click += delegate { DoStageDialog(); };
            btnRow.Children.Add(btnStage);
            right.Children.Add(btnRow);
            var logBox = new Border { Margin = new Thickness(0, 6, 0, 0), CornerRadius = new CornerRadius(4), BorderBrush = SB(178, 196, 220), BorderThickness = new Thickness(1), Background = SB(252, 253, 255), Padding = new Thickness(5, 2, 5, 2) };
            tbLog = new TextBox { IsReadOnly = true, IsReadOnlyCaretVisible = false, IsTabStop = false, BorderThickness = new Thickness(0), Background = Brushes.Transparent, FontSize = 11.5, Foreground = SB(20, 90, 35), TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Height = 62, Text = "就绪", Padding = new Thickness(0, 0, 2, 0) };
            logBox.Child = tbLog;
            right.Children.Add(logBox);
            _progRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
            pbGen = new ProgressBar { Width = 240, Height = 13, Minimum = 0, Maximum = 100, Value = 0, VerticalAlignment = VerticalAlignment.Center };
            _progRow.Children.Add(pbGen);
            lblGenPct = new TextBlock { FontSize = 11, Foreground = SB(20, 90, 35), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Text = "0%" };
            _progRow.Children.Add(lblGenPct);
            right.Children.Add(_progRow);

            // ---- notes
            var noteBox = new Border
            {
                Margin = new Thickness(0, 10, 0, 0),
                CornerRadius = new CornerRadius(5),
                BorderBrush = SB(178, 196, 220),
                BorderThickness = new Thickness(1),
                Background = SB(246, 249, 254),
                Padding = new Thickness(9, 6, 9, 6)
            };
            noteBox.Child = new TextBlock
            {
                FontSize = 11,
                Foreground = SB(70, 80, 96),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17,
                Text = "· 增强版游戏将与原版并立且二者共享存档和截图文件夹。\n· 本补丁工具只支持 nophenia v1.03 Steam版本\n· 原版游戏的拉伸画面开关已被移除。"
            };
            right.Children.Add(noteBox);
        }

        Border MakeCaption(string kind)
        {
            bool isClose = kind == "close";
            bool isMax = kind == "max";
            var b = new Border
            {
                Width = 21,
                Height = 21,
                CornerRadius = new CornerRadius(3),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 0, 0),
                BorderThickness = new Thickness(1)
            };
            if (isClose)
            {
                b.Cursor = Cursors.Hand;
                b.BorderBrush = SB(255, 255, 255);
                b.Background = LG(Color.FromRgb(236, 112, 86), Color.FromRgb(198, 44, 28), false);
            }
            else if (isMax)
            {
                // disabled maximize: greyed out, like a fixed-size window on XP
                b.BorderBrush = SB(196, 196, 196);
                b.Background = LG(Color.FromRgb(244, 244, 244), Color.FromRgb(206, 206, 206), false);
            }
            else
            {
                b.Cursor = Cursors.Hand;
                b.BorderBrush = SB(255, 255, 255);
                b.Background = LG(Color.FromRgb(106, 160, 240), Color.FromRgb(46, 102, 208), false);
            }

            var c = new Canvas { Width = 21, Height = 21 };
            if (isMax)
            {
                var box = new System.Windows.Shapes.Rectangle { Width = 9, Height = 8, Stroke = SB(130, 130, 130), StrokeThickness = 1.4 };
                Canvas.SetLeft(box, 6);
                Canvas.SetTop(box, 6.5);
                c.Children.Add(box);
                b.Opacity = 0.9;
            }
            else
            {
                var p = new System.Windows.Shapes.Path { Stroke = Brushes.White, StrokeThickness = 1.7, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                if (isClose) p.Data = Geometry.Parse("M6.5,6.5 L14.5,14.5 M14.5,6.5 L6.5,14.5");
                else p.Data = Geometry.Parse("M6,13.5 L15,13.5");
                c.Children.Add(p);
            }
            b.Child = c;

            if (!isMax)
            {
                b.MouseLeftButtonDown += (s, e) =>
                {
                    e.Handled = true;
                    if (isClose) Close();
                    else WindowState = WindowState.Minimized;
                };
            }
            return b;
        }

        TextBlock Link(string text, Action onClick)
        {
            var t = new TextBlock
            {
                Text = "•  " + Tr(text),
                Foreground = SB(0, 51, 153),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 7, 0, 0),
                TextDecorations = TextDecorations.Underline
            };
            t.MouseLeftButtonUp += (s, e) => { onClick(); };
            return t;
        }

        Image LoadPng(string relName)
        {
            try
            {
                string dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string p = Path.Combine(dir ?? ".", relName);
                if (!File.Exists(p)) return null;
                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(p);
                bmp.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bmp.EndInit();
                return new Image { Source = bmp, Stretch = Stretch.Uniform };
            }
            catch { return null; }
        }

        Border SectionBand(string text, Color a, Color b, Color textColor, Color borderColor)
        {
            var brd = new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = LG(a, b, true),
                BorderBrush = new SolidColorBrush(borderColor),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 2, 9, 3),
                Margin = new Thickness(0, 6, 0, 3)
            };
            brd.Child = new TextBlock { Text = text, FontWeight = FontWeights.Bold, FontSize = 13, Foreground = new SolidColorBrush(textColor) };
            return brd;
        }

        static int GcdInt(int a, int b) { while (b != 0) { int t = a % b; a = b; b = t; } return a < 0 ? -a : a; }

        static string ReduceRatio(int w, int h)
        {
            int g = GcdInt(w, h);
            if (g <= 0) g = 1;
            return (w / g) + ":" + (h / g);
        }

        void RemoveCustomAspect(string code)
        {
            _customList.Remove(code);
            _checkedAspects.Remove(code);
            RebuildAspectLists();
            SetStatus(string.Format(Tr("已删除自定义画幅 {0}。"), code));
        }

        static bool ValidCustomAspect(string code, out double ratio)
        {
            ratio = 0;
            string[] p = (code ?? "").Split(':');
            if (p.Length != 2) return false;
            double a, b;
            if (!double.TryParse(p[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out a)) return false;
            if (!double.TryParse(p[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out b)) return false;
            if (a <= 0 || b <= 0) return false;
            ratio = a / b;
            return ratio >= (4.0 / 3.0) - 0.002 && ratio <= (32.0 / 9.0) + 0.002;
        }

        void RebuildAspectLists()
        {
            if (paAspectList == null) return;
            string screenCode = ScreenAspectCode();
            _screenAspectCode = screenCode;
            var codes = new List<string>(AspectCodes);
            foreach (string c in _customList)
                if (!codes.Contains(c)) codes.Add(c);
            if (!codes.Contains(screenCode)) codes.Add(screenCode);
            codes.Sort(delegate (string a, string b)
            {
                double ra = ParseAspectRatio(a), rb = ParseAspectRatio(b);
                int cmp = ra.CompareTo(rb);
                return cmp != 0 ? cmp : string.CompareOrdinal(a, b);
            });
            _allCodes = codes;
            _checkedAspects.Add(screenCode);
            paAspectList.Children.Clear();
            _paBoxes.Clear();
            foreach (string c in _allCodes)
            {
                string code = c;
                bool isScreen = (c == screenCode);
                bool isCustom = !isScreen && Array.IndexOf(AspectCodes, c) < 0;
                int bi = Array.IndexOf(AspectCodes, c);
                string text;
                if (isScreen)
                    text = c + Tr("（输出分辨率）") + (bi >= 0 ? " — " + Tr(AspectDescs[bi]) : "");
                else if (isCustom)
                    text = c + Tr("（自定义画幅）");
                else
                    text = c + (LangEn ? " (" : "（") + Tr(AspectDescs[bi]) + (LangEn ? ")" : "）");
                var cb = new CheckBox { Content = text, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 1), IsChecked = isScreen || _checkedAspects.Contains(code) };
                if (isScreen) cb.IsEnabled = false;
                cb.Click += delegate { if (cb.IsChecked == true) _checkedAspects.Add(code); else _checkedAspects.Remove(code); };
                if (isCustom)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    cb.Margin = new Thickness(0, 1, 6, 1);
                    row.Children.Add(cb);
                    var bx = new Button { Content = "×", Width = 20, Height = 20, Padding = new Thickness(0), FontSize = 11, ToolTip = "删除这个自定义画幅" };
                    bx.Click += delegate { RemoveCustomAspect(code); };
                    row.Children.Add(bx);
                    paAspectList.Children.Add(row);
                }
                else
                {
                    paAspectList.Children.Add(cb);
                }
                _paBoxes.Add(cb);
            }
            SyncAspectChecks();
        }

        void SyncAspectChecks()
        {
            if (paAspectList == null) return;
            for (int i = 0; i < _paBoxes.Count && i < _allCodes.Count; i++)
            {
                CheckBox cb = _paBoxes[i];
                if (cb == null) continue;
                string code = _allCodes[i];
                if (code == _screenAspectCode) { cb.IsChecked = true; cb.IsEnabled = false; _checkedAspects.Add(code); }
                else { cb.IsEnabled = true; cb.IsChecked = _checkedAspects.Contains(code); }
            }
        }

        void ApplyScreenSetting()
        {
            if (_syncing || rbAutoScreen == null || slRender == null) return;
            bool auto = rbAutoScreen.IsChecked == true;
            tbScreenW.IsEnabled = !auto;
            tbScreenH.IsEnabled = !auto;
            string _oldCode = _screenAspectCode;
            int _oldH = _screenH;
            if (auto)
            {
                _screenW = _detW; _screenH = _detH;
                tbScreenW.Text = _detW.ToString();
                tbScreenH.Text = _detH.ToString();
            }
            else
            {
                int w, h;
                if (!int.TryParse((tbScreenW.Text ?? "").Trim(), out w) || w < 320) w = _screenW;
                if (!int.TryParse((tbScreenH.Text ?? "").Trim(), out h) || h < 240) h = _screenH;
                w = Math.Max(320, Math.Min(10000, w));
                h = Math.Max(240, Math.Min(10000, h));
                _screenW = w; _screenH = h;
                tbScreenW.Text = w.ToString();
                tbScreenH.Text = h.ToString();
            }
            if (lblScreenAuto != null) lblScreenAuto.Text = _detW + " × " + _detH;
            bool _changed = (ScreenAspectCode() != _oldCode) || (_screenH != _oldH);
            if (!_changed) return;
            bool atMax = Math.Abs(slRender.Value - slRender.Maximum) < 0.5;
            RebuildAspectLists();
            _syncing = true;
            UpdateRenderRange(atMax);
            _syncing = false;
        }

        void ApplyCameraEnhanceUi()
        {
            if (_photoBody != null) _photoBody.IsEnabled = cbCameraEnhance.IsChecked == true;
        }

        void LoadState()
        {
            string saved = PatchEngine.ReadToolGameExe();
            if (!string.IsNullOrEmpty(saved) && File.Exists(saved)) gameExe = saved;
            else
            {
                string detected = PatchEngine.DetectGameExe();
                if (!string.IsNullOrEmpty(detected))
                {
                    gameExe = detected;
                PatchEngine.SetActiveGameExe(gameExe);
                    try { PatchEngine.WriteToolGameExe(gameExe); } catch { }
                }
            }
            PatchEngine.SetActiveGameExe(gameExe);
            string[] ms = PatchEngine.ReadModSettings();
            _syncing = true;
            int sw0 = 0, sh0 = 0;
            if (ms.Length > 8) int.TryParse(ms[8], out sw0);
            if (ms.Length > 9) int.TryParse(ms[9], out sh0);
            if (sw0 > 0 && sh0 > 0)
            {
                _screenW = Math.Max(320, Math.Min(10000, sw0));
                _screenH = Math.Max(240, Math.Min(10000, sh0));
                rbManualScreen.IsChecked = true;
                tbScreenW.IsEnabled = true;
                tbScreenH.IsEnabled = true;
            }
            else
            {
                _screenW = _detW; _screenH = _detH;
                rbAutoScreen.IsChecked = true;
                tbScreenW.IsEnabled = false;
                tbScreenH.IsEnabled = false;
            }
            tbScreenW.Text = _screenW.ToString();
            tbScreenH.Text = _screenH.ToString();
            lblScreenAuto.Text = _detW + " × " + _detH;
            _customList.Clear();
            if (ms.Length > 6 && !string.IsNullOrEmpty(ms[6]))
            {
                foreach (string tok in ms[6].Split(','))
                {
                    string tt = tok.Trim().Trim('"');
                    double rr0;
                    if (tt.Length > 0 && ValidCustomAspect(tt, out rr0) && !_customList.Contains(tt)) _customList.Add(tt);
                }
            }
            _checkedAspects.Clear();
            if (ms.Length > 5 && !string.IsNullOrEmpty(ms[5]))
            {
                foreach (string tok in ms[5].Split(','))
                {
                    string t = tok.Trim().Trim('"');
                    if (t.Length > 0) _checkedAspects.Add(t);
                }
            }
            RebuildAspectLists();
            cbGameAspect.IsChecked = ms.Length > 7 && ms[7] == "1";
            cbCameraEnhance.IsChecked = ms.Length > 10 && ms[10] == "1";
            int _fdIdx = 0;
            if (ms.Length > 11)
            {
                int _fi = Array.IndexOf(FocalModes, (ms[11] ?? "").Trim().ToLowerInvariant());
                if (_fi >= 0) _fdIdx = _fi;
            }
            cbFocalDisplay.SelectedIndex = _fdIdx;
            bool _fcOn = ms.Length > 12 && ms[12] == "1";
            double _fcVal = 1.0;
            if (ms.Length > 13 && !string.IsNullOrEmpty(ms[13]))
            {
                double _fv;
                if (double.TryParse(ms[13], NumberStyles.Float, CultureInfo.InvariantCulture, out _fv)) _fcVal = _fv;
            }
            if (_fcVal < 0.05) _fcVal = 0.05;
            if (_fcVal > 30.0) _fcVal = 30.0;
            cbFocalConvert.IsChecked = _fcOn;
            tbFocalFactor.IsEnabled = _fcOn;
            tbFocalFactor.Text = _fcVal.ToString("0.###", CultureInfo.InvariantCulture);
            _exposureEv = (ms.Length > 14 && !string.IsNullOrEmpty(ms[14])) ? ms[14] : "0";
            cbExposureOutside.IsChecked = ms.Length > 15 && ms[15] == "1";
            int si = Array.IndexOf(ScaleCodes, ms[1]);
            if (si < 0) si = 0;
            cbScale.SelectedIndex = si;
            int h = 0;
            int.TryParse(ms[2], out h);
            int _mx = CurrentMaxHeight();
            int _lo = Math.Min(480, _mx);
            double _rv = (h <= 0 || h >= _mx) ? (double)_mx : (double)Math.Max(_lo, h);
            slRender.Maximum = Math.Max(_lo, _mx);
            slRender.Minimum = _lo;
            slRender.Value = Math.Round(_rv);
            tbRender.Text = ((int)Math.Round(_rv)).ToString();
            _syncing = false;
            UpdateRenderInfo();
            ApplyCameraEnhanceUi();
            cbGrid.IsChecked = ms.Length > 3 && ms[3] == "1";
            cbLevel.IsChecked = ms.Length > 4 && ms[4] == "1";

        }

        void RefreshState()
        {
            lblGame.Text = string.IsNullOrEmpty(gameExe) ? Tr("请点击「浏览…」，手动指定原版游戏的.exe文件") : gameExe;
            PatchEngine.SetActiveGameExe(gameExe);
            string _gv = (!string.IsNullOrEmpty(gameExe) && File.Exists(gameExe)) ? PatchEngine.CheckGameExe(gameExe) : "";
            if (_gv == "v1.03")
            {
                lblVersion.Text = Tr("游戏版本：v1.03 Steam版 ✓（SHA-256校验通过）");
                lblVersion.Foreground = SB(20, 100, 40);
            }
            else if (_gv == "v1.03-mod")
            {
                lblVersion.Text = Tr("游戏版本：v1.03 + GodotModLoader ✓（整体校验通过）");
                lblVersion.Foreground = SB(20, 100, 40);
            }
            else if (_gv == "v1.03-moddata")
            {
                lblVersion.Text = Tr("游戏版本：v1.03 + GodotModLoader ✓（最小校验通过）");
                lblVersion.Foreground = SB(20, 100, 40);
            }
            else if (!string.IsNullOrEmpty(gameExe) && File.Exists(gameExe))
            {
                lblVersion.Text = Tr("⚠ 不支持修改当前版本的nophenia（只支持 Steam 版 v1.03）");
                lblVersion.Foreground = SB(170, 70, 10);
            }
            else
            {
                lblVersion.Text = Tr("游戏版本：未找到原版游戏的.exe文件");
                lblVersion.Foreground = SB(120, 90, 20);
            }
            if (lblModEnv != null)
            {
                if (!string.IsNullOrEmpty(gameExe) && File.Exists(gameExe) && PatchEngine.HasOverrideCfg(gameExe))
                {
                    lblModEnv.Text = string.Format(Tr("已检测到 GodotModLoader 环境 · 设置写入：{0}"), PatchEngine.UserDirFor(gameExe));
                    lblModEnv.Visibility = Visibility.Visible;
                }
                else { lblModEnv.Text = ""; lblModEnv.Visibility = Visibility.Collapsed; }
            }
            if (string.IsNullOrEmpty(gameExe))
            {
                lblMod.Text = Tr("增强版文件：尚未生成");
                return;
            }
            string outExe = PatchEngine.DefaultOutput(gameExe);
            if (File.Exists(outExe))
            {
                long size = new FileInfo(outExe).Length;
                lblMod.Text = string.Format(Tr("增强版文件：已生成  —  {0}  ({1} MB)"), outExe, size / (1024 * 1024));
                lblMod.Foreground = SB(20, 100, 40);
            }
            else
            {
                lblMod.Text = Tr("增强版文件：尚未生成");
                lblMod.Foreground = SB(120, 90, 20);
            }
        }

        void BrowseGame()
        {
            var dlg = new OpenFileDialog();
            dlg.Title = "请选择 nophenia.exe（原版 / GodotModLoader版本）";
            dlg.Filter = "nophenia.exe|nophenia.exe|所有 exe|*.exe";
            dlg.CheckFileExists = true;
            try
            {
                if (!string.IsNullOrEmpty(gameExe) && File.Exists(gameExe))
                    dlg.InitialDirectory = Path.GetDirectoryName(gameExe);
            }
            catch { }
            if (dlg.ShowDialog(this) == true)
            {
                if (!string.Equals(Path.GetFileName(dlg.FileName), "nophenia.exe", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "请选择 nophenia.exe（原版 / GodotModLoader版本）", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                gameExe = dlg.FileName;
                PatchEngine.SetActiveGameExe(gameExe);
                try { PatchEngine.WriteToolGameExe(gameExe); } catch { }
                RefreshState();
            }
        }

        bool SaveAll(bool showStatus)
        {
            PatchEngine.SetActiveGameExe(gameExe);
            string aspect = ScreenAspectCode();
            string scale = ScaleCodes[cbScale.SelectedIndex];
            int rh = (int)Math.Round(slRender.Value);
            int rmax = CurrentMaxHeight();
            int rlo = Math.Min(480, rmax);
            if (rh < rlo) rh = rlo;
            if (rh > rmax) rh = rmax;
            var customList = new List<string>(_customList);
            foreach (string c in customList)
            {
                double rr;
                if (!ValidCustomAspect(c, out rr))
                {
                    MessageBox.Show(this, "自定义画幅「" + c + "」无效。\n\n格式：宽:高（如 2.39:1）；范围 4:3 ～ 32:9。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            var paList = new List<string>();
            foreach (string c in _checkedAspects)
                if (_allCodes.Contains(c)) paList.Add(c);
            if (!paList.Contains(aspect)) paList.Add(aspect);
            int swOut = 0, shOut = 0;
            if (rbAutoScreen.IsChecked != true) { swOut = _screenW; shOut = _screenH; }
            try
            {
                CommitFocalFactor();
                PatchEngine.WriteModSettings(aspect, scale, rh >= rmax ? "0" : rh.ToString(), cbGrid.IsChecked == true, cbLevel.IsChecked == true, string.Join(",", paList.ToArray()), string.Join(",", customList.ToArray()), cbGameAspect.IsChecked == true, swOut.ToString(), shOut.ToString(), cbCameraEnhance.IsChecked == true, FocalModes[Math.Max(0, cbFocalDisplay.SelectedIndex)], cbFocalConvert.IsChecked == true ? "1" : "0", (tbFocalFactor.Text ?? "").Trim(), _exposureEv, cbExposureOutside.IsChecked == true ? "1" : "0");
                if (!string.IsNullOrEmpty(gameExe)) PatchEngine.WriteToolGameExe(gameExe);
                if (showStatus) SetStatus(Tr("设置已保存。重启游戏后生效。"));
                RefreshState();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存设置失败：\n" + ex.Message + (ex is UnauthorizedAccessException ? "\n\n访问被拒绝。请关闭本工具，再右键本工具 →「以管理员身份运行」后再试。" : ""), "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        void SetStatus(string msg)
        {
            if (tbLog == null) return;
            if (tbLog.Text == Tr("就绪") || string.IsNullOrEmpty(tbLog.Text)) tbLog.Text = msg;
            else tbLog.AppendText("\n" + msg);
            tbLog.ScrollToEnd();
        }

        void CommitFocalFactor()
        {
            if (_syncing || tbFocalFactor == null) return;
            string t = (tbFocalFactor.Text ?? "").Trim();
            double f = 1.0;
            double parsed;
            if (t != "" && (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) || double.TryParse(t, out parsed)))
            {
                if (!double.IsNaN(parsed) && !double.IsInfinity(parsed)) f = parsed;
            }
            if (f < 0.05) f = 0.05;
            if (f > 30.0) f = 30.0;
            _syncing = true;
            tbFocalFactor.Text = f.ToString("0.###", CultureInfo.InvariantCulture);
            _syncing = false;
        }

        void ShowGenProgress(bool on)
        {
            if (_progRow != null) _progRow.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            if (on && pbGen != null) pbGen.Value = 0;
        }

        void DoPatch(bool showMessage)
        {
            if (string.IsNullOrEmpty(gameExe) || !File.Exists(gameExe))
            {
                MessageBox.Show(this, "请先选择 nophenia.exe（原版 / GodotModLoader版本）", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SaveAll(false);
            try
            {
                if (Process.GetProcessesByName("nophenia_mod").Length > 0)
                {
                    MessageBox.Show(this, "增强版游戏正在运行（nophenia_mod.exe）。\n\n请先关闭它，再点「生成并启动增强版游戏」。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch { }
            Cursor = Cursors.Wait;
            SetStatus(Tr("正在生成增强版，请稍候…"));
            string _genOut = PatchEngine.DefaultOutput(gameExe);
            GenState _gs = new GenState();
            Stopwatch _sw = Stopwatch.StartNew();
            Thread _th = new Thread(delegate()
            {
                try { PatchEngine.Patch(gameExe, _genOut); }
                catch (Exception ex) { _gs.Error = ex; }
                finally { _gs.Done = true; }
            });
            _th.IsBackground = true;
            _th.Start();
            ShowGenProgress(true);
            pbGen.Value = 2; lblGenPct.Text = "2%";
            DispatcherTimer _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
            _timer.Tick += delegate
            {
                double _p = Math.Min(90.0, 2.0 + _sw.Elapsed.TotalSeconds * 9.0);
                pbGen.Value = _p;
                lblGenPct.Text = ((int)_p) + "%";
            };
            _timer.Start();
            DispatcherFrame _frame = new DispatcherFrame();
            DispatcherTimer _poll = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(60) };
            _poll.Tick += delegate
            {
                if (_gs.Done) { _poll.Stop(); _frame.Continue = false; }
            };
            _poll.Start();
            try
            {
                if (!_gs.Done) Dispatcher.PushFrame(_frame);
                _th.Join(3000);
                _timer.Stop(); _poll.Stop();
                pbGen.Value = 100; lblGenPct.Text = "100%";
                if (_gs.Error != null) throw _gs.Error;
                try { PatchEngine.WriteToolIni("patched_version", PatchEngine.Version); } catch { }
                RefreshState();
                SetStatus(string.Format(Tr("增强版已生成：{0}"), _genOut));
                if (showMessage)
                    MessageBox.Show(this, "增强版已生成：\n" + _genOut + "\n\n点「生成并启动增强版游戏」即可开始玩。", "完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                SetStatus(Tr("生成失败。"));
                MessageBox.Show(this, "生成增强版失败：\n" + ex.Message + (ex is UnauthorizedAccessException ? "\n\n访问被拒绝。请关闭本工具，再右键本工具 →「以管理员身份运行」后再试。" : ""), "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _timer.Stop(); _poll.Stop();
                ShowGenProgress(false);
                Cursor = Cursors.Arrow;
            }
        }

        void DoLaunch()
        {
            if (string.IsNullOrEmpty(gameExe) || !File.Exists(gameExe))
            {
                MessageBox.Show(this, "请先选择 nophenia.exe（原版 / GodotModLoader版本）", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                if (Process.GetProcessesByName("nophenia_mod").Length > 0)
                {
                    MessageBox.Show(this, "增强版正在运行，请勿重复启动。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch { }
            if (!SaveAll(true)) return;
            string outPath = PatchEngine.DefaultOutput(gameExe);
            bool needPatch = !File.Exists(outPath) || PatchEngine.ReadToolIni("patched_version") != PatchEngine.Version;
            if (needPatch)
            {
                DoPatch(false);
                if (!File.Exists(outPath)) return;
            }
            LaunchMod(outPath);
            SetStatus(Tr("已启动增强版游戏。"));
        }

        void LaunchMod(string outPath)
        {
            try
            {
                var psi = new ProcessStartInfo();
                bool _elevated = false;
                try { using (var _id = WindowsIdentity.GetCurrent()) { _elevated = new WindowsPrincipal(_id).IsInRole(WindowsBuiltInRole.Administrator); } } catch { }
                if (_elevated)
                {
                    // This tool runs elevated (UAC). Launch the game through Explorer so it keeps normal user rights.
                    Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "\"" + outPath + "\"", UseShellExecute = false });
                }
                else
                {
                    psi.FileName = outPath;
                    psi.WorkingDirectory = Path.GetDirectoryName(gameExe);
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "启动失败：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void DoStageDialog()
        {
            if (string.IsNullOrEmpty(gameExe) || !File.Exists(gameExe))
            {
                MessageBox.Show(this, "请先选择 nophenia.exe（原版 / GodotModLoader版本）", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                if (Process.GetProcessesByName("nophenia_mod").Length > 0)
                {
                    MessageBox.Show(this, "增强版正在运行，请勿重复启动。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch { }
            var dlg = new Window
            {
                Title = "以特定关卡开始游戏",
                Width = 500,
                Height = 210,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.SingleBorderWindow,
                FontFamily = new FontFamily("SimSun"),
                FontSize = 12,
                Background = Brushes.White
            };
            var panel = new StackPanel { Margin = new Thickness(16, 14, 16, 12) };
            panel.Children.Add(new TextBlock { Text = "选择起始关卡：", FontSize = 12, Foreground = SB(40, 40, 40) });
            var box = new ComboBox { Width = 452, Height = 25, FontSize = 11.5, Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            foreach (string s in StageLabels) box.Items.Add(s);
            box.SelectedIndex = 0;
            panel.Children.Add(box);
            panel.Children.Add(new TextBlock { Text = "选好后点「开始游戏」：会直接进入该关（走原版切关，带转场）。只对这一次启动有效，下次正常启动不受影响。\n注意：会写存档的 visited / last_visited，并可能解锁该关的壁纸。", FontSize = 10.5, Foreground = SB(95, 105, 115), Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap });
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            var btnOk = new Button { Content = "开始游戏", MinWidth = 88, Height = 26, Margin = new Thickness(0, 0, 8, 0) };
            var btnCancel = new Button { Content = "取消", MinWidth = 80, Height = 26 };
            btnCancel.Click += delegate { dlg.Close(); };
            btnOk.Click += delegate
            {
                if (box.SelectedIndex < 0)
                {
                    MessageBox.Show(dlg, "请先选一个关卡。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                string stage = StageIds[box.SelectedIndex];
                dlg.Close();
                LaunchAtStage(stage);
            };
            row.Children.Add(btnOk);
            row.Children.Add(btnCancel);
            panel.Children.Add(row);
            dlg.Content = panel;
            dlg.Title = Tr(dlg.Title);
            TranslateTree(panel);
            dlg.ShowDialog();
        }

        void LaunchAtStage(string stage)
        {
            if (!SaveAll(true)) return;
            string outPath = PatchEngine.DefaultOutput(gameExe);
            bool needPatch = !File.Exists(outPath) || PatchEngine.ReadToolIni("patched_version") != PatchEngine.Version;
            if (needPatch)
            {
                DoPatch(false);
                if (!File.Exists(outPath)) return;
            }
            try { PatchEngine.SetStartStage(stage); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "写入起始关卡失败：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            LaunchMod(outPath);
            SetStatus(string.Format(Tr("已启动增强版游戏（起始关卡：{0}）。"), stage));
        }

        void DoDesktopShortcut()
        {
            if (string.IsNullOrEmpty(gameExe) || !File.Exists(gameExe))
            {
                MessageBox.Show(this, "请先选择 nophenia.exe（原版 / GodotModLoader版本）", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            string outPath = PatchEngine.DefaultOutput(gameExe);
            if (!File.Exists(outPath))
            {
                MessageBox.Show(this, "增强版游戏未生成，请先点击「生成并启动增强版游戏」，退出游戏后重试。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                string lnk = PatchEngine.CreateDesktopShortcut(outPath, "nophenia 增强版.lnk");
                SetStatus(Tr("已创建桌面快捷方式：nophenia 增强版"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "创建桌面快捷方式失败：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void DoOpenGallery()
        {
            try
            {
                string dir = Path.Combine(PatchEngine.UserDataDir(), "gallery");
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
                SetStatus(string.Format(Tr("已打开截图文件夹：{0}"), dir));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开截图文件夹失败：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void DoOpenReadme()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string p = Path.Combine(exeDir, "README.txt");
                if (!File.Exists(p))
                {
                    MessageBox.Show(this, "没有找到 README.txt（它应该和本工具放在同一个文件夹里）。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                Process.Start("notepad.exe", "\"" + p + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打开说明失败：\n" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void DoRedetect()
        {
            string detected = PatchEngine.DetectGameExe();
            if (!string.IsNullOrEmpty(detected))
            {
                gameExe = detected;
                PatchEngine.SetActiveGameExe(gameExe);
                try { PatchEngine.WriteToolGameExe(gameExe); } catch { }
                RefreshState();
                SetStatus(Tr("自动搜索成功"));
            }
            else
            {
                SetStatus(Tr("自动搜索失败，请点「浏览…」手动指定"));
            }
        }
    }
}
