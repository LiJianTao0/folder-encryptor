using System;
using System.IO;
using System.Windows.Forms;

namespace FolderEncryptor
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Theme.Load();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            string[] args = Environment.GetCommandLineArgs();
            bool forceEncrypt = false;
            foreach (string a in args) {
                if (a == "/encrypt" || a == "-encrypt" || a == "/e") forceEncrypt = true;
            }

            if (forceEncrypt) {
                Application.Run(new EncryptForm(baseDir));
                return;
            }

            if (FolderCrypto.IsEncrypted(baseDir)) {
                string name = FolderCrypto.GetEncryptedFolderName(baseDir);
                if (!string.IsNullOrEmpty(name)) {
                    Application.Run(new DecryptForm(baseDir));
                    return;
                }

                // ====== 有Thumbs.db但是找不到加密文件夹名 ======
                // 1. 先做深度检查: 内部容器是否存在且里面有内容?
                bool hasInnerStructure = false;
                try {
                    string sysPath = Path.Combine(baseDir, "Thumbs.db", "sys");
                    string sysQ = @"\\?\" + sysPath;
                    string sdQ = sysQ + "\\" + "system..";
                    string innerQ = sdQ + "\\Thumbs.db.{d3e34b21-9d75-101a-8c3d-00aa001a1652}";
                    if (CheckExists(sdQ) && CheckExists(innerQ)) hasInnerStructure = true;
                } catch {}

                string msg;
                if (hasInnerStructure) {
                    msg =
                        "检测到本目录下有加密容器(Thumbs.db)，但无法读取加密的文件夹名。\n" +
                        "这可能是原程序创建的加密、或本工具的老版本加密格式。\n\n" +
                        "请选择处理方式：\n\n" +
                        "[是(Y)] 强制进入解密界面（推荐尝试，密码正确就能解密）\n" +
                        "[否(N)] 清除加密容器（会丢失里面加密的文件！谨慎选择）";
                } else {
                    msg =
                        "检测到本目录下有Thumbs.db文件夹，但内部加密容器缺失或不完整。\n" +
                        "这很可能是不完整的残留数据。\n\n" +
                        "请选择处理方式：\n\n" +
                        "[是(Y)] 进入解密界面尝试一下\n" +
                        "[否(N)] 清除残留数据 → 进入加密界面（推荐）";
                }

                DialogResult r = MessageBox.Show(msg, "文件夹加密器 - 提示",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1); // 默认[是]=尝试解密, 避免误操作

                if (r == DialogResult.Yes) {
                    Application.Run(new DecryptForm(baseDir));
                } else {
                    if (CleanupHelper.CleanEncryptedState(baseDir)) {
                        MessageBox.Show("已清除残留容器", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    } else {
                        MessageBox.Show("部分内容无法自动清除，请手动删除 Thumbs.db / desktop.ini",
                            "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    Application.Run(new EncryptForm(baseDir));
                }
            } else {
                Application.Run(new EncryptForm(baseDir));
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern uint GetFileAttributesW(string p);
        private static bool CheckExists(string p) { return GetFileAttributesW(p) != 0xFFFFFFFF; }
    }
}
