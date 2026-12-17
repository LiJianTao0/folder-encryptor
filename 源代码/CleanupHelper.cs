using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace FolderEncryptor
{
    public static class CleanupHelper
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool RemoveDirectoryW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool DeleteFileW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFileAttributesW(string p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindFirstFileW(string lpFileName, IntPtr lpFindFileData);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool FindNextFileW(IntPtr hFindFile, IntPtr lpFindFileData);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FindClose(IntPtr hFindFile);

        private const uint INVALID_ATTRS = 0xFFFFFFFF;
        private const uint FA_DIRECTORY = 0x10;
        private static readonly IntPtr INVALID_HANDLE = new IntPtr(-1);

        private static string SafeReadWStr(IntPtr buf, int offset) {
            // Read at most 260 * 2 bytes, but stop at null
            byte[] bytes = new byte[520];
            try { Marshal.Copy(buf, bytes, offset, 520); }
            catch { return ""; }
            int len = 0;
            for (int i = 0; i < 518; i += 2) {
                if (bytes[i] == 0 && bytes[i+1] == 0) { len = i; break; }
                if (i + 2 >= 518) len = 518; // full buffer
            }
            if (len <= 0) return "";
            try { return Encoding.Unicode.GetString(bytes, 0, len); }
            catch { return ""; }
        }

        private static int RecursiveDelete(string dir) {
            if (GetFileAttributesW(dir) == INVALID_ATTRS) return 0;
            int count = 0;
            IntPtr buffer = IntPtr.Zero;
            try {
                buffer = Marshal.AllocHGlobal(592);
                IntPtr hFind = FindFirstFileW(dir.TrimEnd('\\','/') + "\\*", buffer);
                if (hFind == INVALID_HANDLE) return 0;
                try {
                    do {
                        uint attr;
                        try { attr = (uint)Marshal.ReadInt32(buffer, 0); }
                        catch { break; }
                        string name = SafeReadWStr(buffer, 44);
                        if (string.IsNullOrEmpty(name) || name == "." || name == "..") continue;
                        string full = dir.TrimEnd('\\','/') + "\\" + name;
                        if ((attr & FA_DIRECTORY) != 0) {
                            count += RecursiveDelete(full);
                            if (RemoveDirectoryW(full)) count++;
                        } else {
                            if (DeleteFileW(full)) count++;
                        }
                    } while (FindNextFileW(hFind, buffer));
                } finally { FindClose(hFind); }
            } catch {
                // swallow to keep cleanup alive
            } finally {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
            }
            if (RemoveDirectoryW(dir)) count++;
            return count;
        }

        public static bool CleanEncryptedState(string baseDir) {
            bool allOk = true;
            try {
                // Clean baseDir\Thumbs.db (with \\?\ prefix)
                string tdb = Path.Combine(baseDir, "Thumbs.db");
                string tdbPath = @"\\?\" + tdb;
                if (GetFileAttributesW(tdbPath) != INVALID_ATTRS || Directory.Exists(tdb)) {
                    RecursiveDelete(tdbPath);
                    if (GetFileAttributesW(tdbPath) != INVALID_ATTRS) allOk = false;
                }
            } catch { allOk = false; }

            try {
                // Clean desktop.ini
                string di = Path.Combine(baseDir, "desktop.ini");
                if (File.Exists(di)) File.Delete(di);
            } catch { allOk = false; }

            try {
                // Remove System flag from baseDir itself
                uint attr = GetFileAttributesW(baseDir);
                if (attr != INVALID_ATTRS) {
                    uint cleared = attr & ~0x4u;
                    SetFileAttributesW(baseDir, cleared);
                }
            } catch {}

            return allOk;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetFileAttributesW(string p, uint a);
    }
}
