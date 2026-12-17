using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace FolderEncryptor
{
    public static class FolderCrypto
    {
        private const string PRINTER_CLSID = "{2227A280-3AEA-1069-A2DE-08002B30309D}";
        private const string INNER_CLSID = "{d3e34b21-9d75-101a-8c3d-00aa001a1652}";
        private const string THUMBS_DB = "Thumbs.db";
        private const string SYS_FOLDER = "sys\uE347\uE347";   // 原版 sys 目录名带两个私有区不可见字符(U+E347)做混淆(实测确认)
        private const string SYSTEM_DOT = "system..";          // 原版用两个尾点(已从脱壳EXE确认 hex 2e 2e)
        private const string INNER_CONTAINER = "Thumbs.db." + INNER_CLSID;
        private const string PS_FOD = "ps.fod";
        private const string DIR_FOD = "dir.fod";
        private const string FILE_FOD = "file.fod";

        /// <summary>是否显示加密标志(写desktop.ini带锁图标). 原版"显示/隐藏加密标志"选项</summary>
        public static bool ShowEncryptFlag = true;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateDirectoryW(string p, IntPtr s);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool RemoveDirectoryW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileW(string a, string b);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool DeleteFileW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetFileAttributesW(string p, uint a);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFileAttributesW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string fn, uint da, uint sm, IntPtr sa, uint cd, uint fa, IntPtr t);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteFile(IntPtr h, byte[] b, uint n, out uint w, IntPtr o);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadFile(IntPtr h, byte[] b, uint n, out uint r, IntPtr o);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindFirstFileW(string lpFileName, IntPtr lpFindFileData);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool FindNextFileW(IntPtr hFindFile, IntPtr lpFindFileData);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FindClose(IntPtr hFindFile);

        private const uint FA_HIDDEN = 0x2;
        private const uint FA_SYSTEM = 0x4;
        private const uint FA_DIRECTORY = 0x10;
        private const uint INVALID_ATTRS = 0xFFFFFFFF;
        private const uint GENERIC_WRITE = 0x40000000;
        private const uint GENERIC_READ = 0x80000000;
        private const uint CREATE_ALWAYS = 2;
        private const uint OPEN_EXISTING = 3;
        private const uint FS_R = 1;
        private const uint FS_W = 2;
        private static readonly IntPtr INVALID_HANDLE = new IntPtr(-1);
        private static readonly Encoding GB = Encoding.GetEncoding("GB2312");

        private static bool DirExists(string path)
        {
            return GetFileAttributesW(path) != INVALID_ATTRS;
        }

        private static string[] SafeList(string dirPath, bool wantDirs, bool wantFiles)
        {
            List<string> result = new List<string>();
            IntPtr buffer = IntPtr.Zero;
            try
            {
                buffer = Marshal.AllocHGlobal(640);
                IntPtr hFind = FindFirstFileW(dirPath.TrimEnd('\\', '/') + "\\*", buffer);
                if (hFind == INVALID_HANDLE) return result.ToArray();
                try
                {
                    do
                    {
                        uint attr = (uint)Marshal.ReadInt32(buffer, 0);
                        IntPtr namePtr = new IntPtr(buffer.ToInt64() + 44);
                        string name = Marshal.PtrToStringUni(namePtr);
                        if (string.IsNullOrEmpty(name) || name == "." || name == "..") continue;
                        bool isDir = (attr & FA_DIRECTORY) != 0;
                        if (isDir && wantDirs) result.Add(name);
                        else if (!isDir && wantFiles) result.Add(name);
                    } while (FindNextFileW(hFind, buffer));
                }
                finally { FindClose(hFind); }
            }
            catch { }
            finally { if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer); }
            return result.ToArray();
        }

        // ====== 原版密码加密算法 (从脱壳EXE 0x48DFE0 反汇编还原, 2004->i//M 实测通过) ======
        // 第1段: 每个字节 -1;  第2段: 固定替换表
        public static string EncryptPassword(string password)
        {
            byte[] raw = GB.GetBytes(password ?? "");
            byte[] table = new byte[256];
            for (int i = 0; i < 256; i++) table[i] = (byte)i;
            table[0x31] = 0x69; // '1' -> 'i'
            table[0x35] = 0x4B; // '5' -> 'K'
            table[0x33] = 0x4D; // '3' -> 'M'
            table[0x37] = 0x4E; // '7' -> 'N'
            table[0x30] = 0x4E; // '0' -> 'N'
            table[0x36] = 0x38; // '6' -> '8'
            table[0x65] = 0x6F; // 'e' -> 'o'
            byte[] outBytes = new byte[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                int c = (raw[i] - 1) & 0xFF;
                outBytes[i] = table[c];
            }
            return GB.GetString(outBytes);
        }

        private static void WriteFileWin32(string path, byte[] data)
        {
            IntPtr hFile = CreateFileW(path, GENERIC_WRITE, FS_R | FS_W,
                IntPtr.Zero, CREATE_ALWAYS, 0, IntPtr.Zero);
            if (hFile == (IntPtr)(-1))
                throw new Exception("CreateFile失败: " + path + " 错误码:" + Marshal.GetLastWin32Error());
            try
            {
                uint written;
                if (!WriteFile(hFile, data, (uint)data.Length, out written, IntPtr.Zero))
                    throw new Exception("写入文件失败");
            }
            finally { CloseHandle(hFile); }
        }

        private static byte[] ReadAllBytesWin32(string path)
        {
            IntPtr hFile = CreateFileW(path, GENERIC_READ, FS_R | FS_W,
                IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (hFile == (IntPtr)(-1))
                throw new Exception("无法读取文件(密码错误或容器损坏): " + path);
            try
            {
                byte[] buffer = new byte[4096];
                using (var ms = new MemoryStream())
                {
                    uint read;
                    while (ReadFile(hFile, buffer, (uint)buffer.Length, out read, IntPtr.Zero) && read > 0)
                        ms.Write(buffer, 0, (int)read);
                    return ms.ToArray();
                }
            }
            finally { CloseHandle(hFile); }
        }

        // ====== 路径构造 (system.. 必须用 \\?\ 前缀绕过尾点规范化) ======
        private static string LongPath(string p) { return @"\\?\" + p; }

        private static string GetThumbsPath(string baseDir) { return Path.Combine(baseDir, THUMBS_DB); }
        private static string GetSysPath(string baseDir) { return Path.Combine(GetThumbsPath(baseDir), SYS_FOLDER); }
        private static string GetSystemDotPath(string baseDir) { return LongPath(GetSysPath(baseDir) + "\\" + SYSTEM_DOT); }
        private static string GetInnerPath(string baseDir) { return GetSystemDotPath(baseDir) + "\\" + INNER_CONTAINER; }
        private static string GetPsFodPath(string baseDir) { return GetSystemDotPath(baseDir) + "\\" + PS_FOD; }
        private static string GetDirFodPath(string baseDir) { return GetSystemDotPath(baseDir) + "\\" + DIR_FOD; }
        private static string GetFileFodPath(string baseDir) { return GetSystemDotPath(baseDir) + "\\" + FILE_FOD; }

        // ====== 创建容器结构: baseDir\Thumbs.db\sys\system..\ + inner ======
        private static void CreateContainerStructure(string baseDir, out string innerPath)
        {
            string thumbsPath = GetThumbsPath(baseDir);
            if (!CreateDirectoryW(thumbsPath, IntPtr.Zero))
            {
                uint err = (uint)Marshal.GetLastWin32Error();
                if (err != 183) throw new Exception("创建Thumbs.db失败,错误码:" + err);
            }
            SetFileAttributesW(thumbsPath, FA_HIDDEN | FA_SYSTEM);

            // Thumbs.db\desktop.ini (打印机CLSID伪装) — 原版此文件保持普通属性(0x20), 不设隐藏/系统
            string thumbsIni = Path.Combine(thumbsPath, "desktop.ini");
            WriteHiddenFile(thumbsIni, "[.ShellClassInfo]\r\nCLSID=" + PRINTER_CLSID + "\r\n");

            string sysPath = GetSysPath(baseDir);
            if (!CreateDirectoryW(sysPath, IntPtr.Zero))
            {
                uint err = (uint)Marshal.GetLastWin32Error();
                if (err != 183) throw new Exception("创建sys失败,错误码:" + err);
            }

            string systemDotPath = GetSystemDotPath(baseDir);
            if (!CreateDirectoryW(systemDotPath, IntPtr.Zero))
            {
                uint err = (uint)Marshal.GetLastWin32Error();
                if (err != 183) throw new Exception("创建system..失败,错误码:" + err);
            }

            innerPath = GetInnerPath(baseDir);
            if (!CreateDirectoryW(innerPath, IntPtr.Zero))
            {
                uint err = (uint)Marshal.GetLastWin32Error();
                if (err != 183) throw new Exception("创建内部容器失败,错误码:" + err);
            }
        }

        private static void WriteHiddenFile(string path, string content)
        {
            if (File.Exists(path)) { SetFileAttributesW(path, 0); File.Delete(path); }
            File.WriteAllBytes(path, GB.GetBytes(content));
        }

        // 写 ps.fod: enc_pwd + \r\n + folderName + \r\n  (GB2312)
        private static void WritePsFod(string baseDir, string password, string folderName)
        {
            string enc = EncryptPassword(password);
            string content = enc + "\r\n" + folderName + "\r\n";
            WriteFileWin32(GetPsFodPath(baseDir), GB.GetBytes(content));
        }

        // 写 dir.fod / file.fod: 每行一个名字 + \r\n, 空列表则写0字节
        private static void WriteFodManifest(string path, List<string> names)
        {
            if (names == null || names.Count == 0)
            {
                WriteFileWin32(path, new byte[0]);
                return;
            }
            StringBuilder sb = new StringBuilder();
            foreach (string n in names) sb.Append(n).Append("\r\n");
            WriteFileWin32(path, GB.GetBytes(sb.ToString()));
        }

        // 读取 ps.fod: 返回 (enc_pwd, folderName)
        private static Tuple<string, string> ReadPsFod(string baseDir)
        {
            byte[] data = ReadAllBytesWin32(GetPsFodPath(baseDir));
            string content = GB.GetString(data);
            string line1 = "", line2 = "";
            int idx = content.IndexOf("\r\n");
            if (idx < 0) idx = content.IndexOf('\n');
            if (idx < 0) { line1 = content.TrimEnd('\r', '\n'); }
            else
            {
                line1 = content.Substring(0, idx);
                int start = idx + (content.Substring(idx).StartsWith("\r\n") ? 2 : 1);
                string rest = content.Substring(start);
                int idx2 = rest.IndexOf("\r\n");
                if (idx2 < 0) idx2 = rest.IndexOf('\n');
                line2 = idx2 < 0 ? rest.TrimEnd('\r', '\n') : rest.Substring(0, idx2);
            }
            return Tuple.Create(line1.TrimEnd('\r', '\n'), line2.TrimEnd('\r', '\n'));
        }

        // 读取 dir.fod / file.fod 名单
        private static List<string> ReadFodManifest(string path)
        {
            List<string> result = new List<string>();
            byte[] data;
            try { data = ReadAllBytesWin32(path); }
            catch { return result; }
            if (data.Length == 0) return result;
            string content = GB.GetString(data);
            string[] parts = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                string t = p.TrimEnd('\r');
                if (t.Length > 0) result.Add(t);
            }
            return result;
        }

        private static void WriteRootDesktopIni(string baseDir)
        {
            string exeName = "文件夹加密器.exe";
            try { exeName = Path.GetFileName(Assembly.GetExecutingAssembly().Location); } catch { }
            string content = "[.ShellClassInfo]\r\nInfoTip=加密的文件夹\r\nIconIndex=0\r\nIconFile=" + exeName + "\r\n";
            string iniPath = Path.Combine(baseDir, "desktop.ini");
            WriteHiddenFile(iniPath, content);
            SetFileAttributesW(iniPath, FA_HIDDEN | FA_SYSTEM);
        }

        private static string GetCurrentExeName()
        {
            try { return Path.GetFileName(Assembly.GetExecutingAssembly().Location).ToLower(); }
            catch { return ""; }
        }

        // ====== 判断文件夹是否已加密(原版结构) ======
        public static bool IsEncrypted(string baseDir)
        {
            if (!DirExists(GetThumbsPath(baseDir))) return false;
            if (!DirExists(GetSystemDotPath(baseDir))) return false;
            return DirExists(GetPsFodPath(baseDir));
        }

        // 收集 baseDir 下待加密的子文件夹与散文件 (排除 Thumbs.db / desktop.ini / exe自身)
        private static void CollectContent(string baseDir, out List<string> subDirs, out List<string> looseFiles)
        {
            subDirs = new List<string>();
            looseFiles = new List<string>();
            string exeName = GetCurrentExeName();
            foreach (string d in SafeList(LongPath(baseDir), true, false))
            {
                if (d.Equals(THUMBS_DB, StringComparison.OrdinalIgnoreCase)) continue;
                subDirs.Add(d);
            }
            foreach (string f in SafeList(LongPath(baseDir), false, true))
            {
                if (f.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                if (f.ToLower() == exeName) continue;
                looseFiles.Add(f);
            }
        }

        public static bool CurrentFolderHasContent(string baseDir)
        {
            List<string> d, f;
            CollectContent(baseDir, out d, out f);
            return d.Count > 0 || f.Count > 0;
        }

        // ====== 加密(把 baseDir 的全部内容移入内部容器) ======
        // folderNameForPs: ps.fod 第2行记录的被加密文件夹名(= baseDir 的末级名称)
        private static bool EncryptInternal(string baseDir, string password, string folderNameForPs)
        {
            try
            {
                List<string> subDirs, looseFiles;
                CollectContent(baseDir, out subDirs, out looseFiles);

                string innerPath;
                CreateContainerStructure(baseDir, out innerPath);

                // 写 dir.fod / file.fod 清单
                WriteFodManifest(GetDirFodPath(baseDir), subDirs);
                WriteFodManifest(GetFileFodPath(baseDir), looseFiles);

                // 移动子文件夹 (原版会把移入容器的内容文件夹设为 SYSTEM 属性)
                foreach (string n in subDirs)
                {
                    string src = LongPath(Path.Combine(baseDir, n));
                    string dst = innerPath + "\\" + n;
                    if (!MoveFileW(src, dst))
                    {
                        uint err = (uint)Marshal.GetLastWin32Error();
                        throw new Exception("移动文件夹[" + n + "]失败,错误码:" + err);
                    }
                    SetFileAttributesW(dst, GetFileAttributesW(dst) | FA_SYSTEM);
                }
                // 移动散文件
                foreach (string n in looseFiles)
                {
                    string src = LongPath(Path.Combine(baseDir, n));
                    string dst = innerPath + "\\" + n;
                    if (!MoveFileW(src, dst))
                    {
                        uint err = (uint)Marshal.GetLastWin32Error();
                        throw new Exception("移动文件[" + n + "]失败,错误码:" + err);
                    }
                }

                // ps.fod + (按"显示/隐藏加密标志"决定是否写desktop.ini锁图标)
                WritePsFod(baseDir, password, folderNameForPs);
                if (ShowEncryptFlag)
                {
                    WriteRootDesktopIni(baseDir);
                    SetFileAttributesW(baseDir, GetFileAttributesW(baseDir) | FA_SYSTEM);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("加密失败: " + ex.Message);
            }
        }

        // 加密当前文件夹 (exe 所在文件夹)
        public static bool EncryptCurrentFolder(string baseDir, string password)
        {
            if (!CurrentFolderHasContent(baseDir))
                throw new Exception("当前文件夹里没有可加密的内容!");
            string name = Path.GetFileName(baseDir.TrimEnd('\\'));
            return EncryptInternal(baseDir, password, name);
        }

        // 加密其他文件夹 (目标文件夹不在 exe 所在处): 先复制 exe 进去, 再加密
        public static bool EncryptOtherFolder(string targetDir, string password)
        {
            string exeSrc = Assembly.GetExecutingAssembly().Location;
            string exeName = Path.GetFileName(exeSrc);
            string exeDst = Path.Combine(targetDir, exeName);
            if (!string.Equals(exeSrc, exeDst, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Copy(exeSrc, exeDst, true); }
                catch (Exception ex) { throw new Exception("解密程序复制失败，请把本加密程序复制到被加密的文件夹内! (" + ex.Message + ")"); }
            }
            string name = Path.GetFileName(targetDir.TrimEnd('\\'));
            return EncryptInternal(targetDir, password, name);
        }

        // 校验密码 (只读 ps.fod 第1行比对, 不移动内容)
        public static bool VerifyPassword(string baseDir, string password)
        {
            try
            {
                if (!IsEncrypted(baseDir)) return false;
                var ps = ReadPsFod(baseDir);
                return string.Equals(ps.Item1, EncryptPassword(password), StringComparison.Ordinal);
            }
            catch { return false; }
        }

        // 返回 ps.fod 第2行(被加密文件夹名), 仅作展示
        public static string GetEncryptedFolderName(string baseDir)
        {
            try
            {
                if (!IsEncrypted(baseDir)) return null;
                return ReadPsFod(baseDir).Item2;
            }
            catch { return null; }
        }

        // ====== 把容器内容还原回 baseDir (用于完全解密 / 临时解密) ======
        private static void RestoreContent(string baseDir)
        {
            string innerPath = GetInnerPath(baseDir);
            List<string> subDirs = ReadFodManifest(GetDirFodPath(baseDir));
            List<string> looseFiles = ReadFodManifest(GetFileFodPath(baseDir));

            // 若清单为空(原版空文件夹加密), 兜底枚举容器
            if (subDirs.Count == 0 && looseFiles.Count == 0)
            {
                subDirs = new List<string>(SafeList(innerPath, true, false));
                looseFiles = new List<string>(SafeList(innerPath, false, true));
            }

            foreach (string n in looseFiles)
            {
                string src = innerPath + "\\" + n;
                string dst = LongPath(Path.Combine(baseDir, n));
                if (!MoveFileW(src, dst))
                {
                    uint err = (uint)Marshal.GetLastWin32Error();
                    if (err != 2) throw new Exception("恢复文件[" + n + "]失败,错误码:" + err);
                }
            }
            foreach (string n in subDirs)
            {
                string src = innerPath + "\\" + n;
                string dst = LongPath(Path.Combine(baseDir, n));
                if (!MoveFileW(src, dst))
                {
                    uint err = (uint)Marshal.GetLastWin32Error();
                    if (err != 2) throw new Exception("恢复文件夹[" + n + "]失败,错误码:" + err);
                }
            }
        }

        // 清理容器结构
        private static void CleanupContainer(string baseDir)
        {
            string innerPath = GetInnerPath(baseDir);
            string systemDotPath = GetSystemDotPath(baseDir);
            try { DeleteFileW(GetPsFodPath(baseDir)); } catch { }
            try { DeleteFileW(GetDirFodPath(baseDir)); } catch { }
            try { DeleteFileW(GetFileFodPath(baseDir)); } catch { }
            try { RemoveDirectoryW(innerPath); } catch { }
            try { RemoveDirectoryW(systemDotPath); } catch { }
            string sysPath = GetSysPath(baseDir);
            try { if (Directory.Exists(sysPath)) Directory.Delete(sysPath, true); } catch { }
            string thumbsPath = GetThumbsPath(baseDir);
            try { if (Directory.Exists(thumbsPath)) Directory.Delete(thumbsPath, true); } catch { }
            string ini = Path.Combine(baseDir, "desktop.ini");
            try { if (File.Exists(ini)) { SetFileAttributesW(ini, 0); File.Delete(ini); } } catch { }
            try { SetFileAttributesW(baseDir, GetFileAttributesW(baseDir) & ~FA_SYSTEM); } catch { }
        }

        // ====== 完全解密 ======
        public static bool Decrypt(string baseDir, string password)
        {
            try
            {
                if (!IsEncrypted(baseDir)) throw new Exception("未找到加密文件夹");
                var ps = ReadPsFod(baseDir);
                if (!string.Equals(ps.Item1, EncryptPassword(password), StringComparison.Ordinal))
                    throw new Exception("密码错误");
                RestoreContent(baseDir);
                CleanupContainer(baseDir);
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("解密失败: " + ex.Message);
            }
        }

        // ====== 临时解密 (只还原内容, 保留容器结构与密码文件) ======
        public static bool TempDecrypt(string baseDir, string password)
        {
            try
            {
                if (!IsEncrypted(baseDir)) throw new Exception("未找到加密文件夹");
                var ps = ReadPsFod(baseDir);
                if (!string.Equals(ps.Item1, EncryptPassword(password), StringComparison.Ordinal))
                    throw new Exception("密码错误");
                RestoreContent(baseDir);
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("临时解密失败: " + ex.Message);
            }
        }

        // ====== 重新加密 (临时解密后恢复): 把 baseDir 当前内容重新移回容器 ======
        public static bool ReEncrypt(string baseDir, string password)
        {
            try
            {
                if (!IsEncrypted(baseDir)) throw new Exception("未找到加密文件夹");
                // 验证密码
                var ps = ReadPsFod(baseDir);
                if (!string.Equals(ps.Item1, EncryptPassword(password), StringComparison.Ordinal))
                    throw new Exception("密码错误");

                List<string> subDirs, looseFiles;
                CollectContent(baseDir, out subDirs, out looseFiles);
                string innerPath = GetInnerPath(baseDir);
                if (!DirExists(innerPath))
                {
                    string dummy;
                    CreateContainerStructure(baseDir, out dummy);
                    innerPath = GetInnerPath(baseDir);
                }

                // 更新清单
                WriteFodManifest(GetDirFodPath(baseDir), subDirs);
                WriteFodManifest(GetFileFodPath(baseDir), looseFiles);

                foreach (string n in subDirs)
                {
                    string src = LongPath(Path.Combine(baseDir, n));
                    string dst = innerPath + "\\" + n;
                    if (!MoveFileW(src, dst)) { uint e = (uint)Marshal.GetLastWin32Error(); throw new Exception("重新加密移动文件夹失败,错误码:" + e); }
                }
                foreach (string n in looseFiles)
                {
                    string src = LongPath(Path.Combine(baseDir, n));
                    string dst = innerPath + "\\" + n;
                    if (!MoveFileW(src, dst)) { uint e = (uint)Marshal.GetLastWin32Error(); throw new Exception("重新加密移动文件失败,错误码:" + e); }
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("重新加密失败: " + ex.Message);
            }
        }

        // 是否"当前目录全部内容"模式 — 现在统一用清单判断, 保留API兼容
        public static bool IsCurrentFolderMode(string baseDir)
        {
            return IsEncrypted(baseDir);
        }
    }
}
