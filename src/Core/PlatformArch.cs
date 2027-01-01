using System;
using System.IO;
using System.Runtime.InteropServices;

namespace LiteMonitor.src.Core
{
    /// <summary>
    /// 进程 / PE 可执行文件架构相关的判断与命名。
    /// 主程序是 IL 程序集，可执行文件架构由 apphost 或 RuntimeIdentifier 决定；
    /// 不要用 Is64BitProcess 判断是否为 x64（ARM64 下同样返回 true）。
    /// </summary>
    public static class PlatformArch
    {
        public const ushort MachineX86 = 0x014C;
        public const ushort MachineX64 = 0x8664;
        public const ushort MachineArm64 = 0xAA64;

        public static bool IsArm64 => RuntimeInformation.ProcessArchitecture == Architecture.Arm64;

        /// <summary>当前进程架构对应的发布包/更新包后缀：win-arm64 / win-x64。</summary>
        public static string UpdateAssetSuffix => IsArm64 ? "win-arm64" : "win-x64";

        public static ushort? GetCurrentMachine()
        {
            return RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.Arm64 => MachineArm64,
                Architecture.X64 => MachineX64,
                Architecture.X86 => MachineX86,
                _ => null,
            };
        }

        /// <summary>读取 PE 文件的 Machine 字段；文件不存在或不是有效 PE 时返回 null。</summary>
        public static ushort? GetExecutableMachine(string? path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                return ReadMachine(fs);
            }
            catch
            {
                return null;
            }
        }

        public static ushort? ReadMachine(Stream stream)
        {
            try
            {
                if (stream.Length < 0x40) return null;

                using var br = new BinaryReader(stream, System.Text.Encoding.ASCII, leaveOpen: true);
                stream.Position = 0;
                if (br.ReadUInt16() != 0x5A4D) return null; // "MZ"

                stream.Position = 0x3C;
                int peOffset = br.ReadInt32();
                if (peOffset <= 0 || (long)peOffset + 6 > stream.Length) return null;

                stream.Position = peOffset;
                if (br.ReadUInt32() != 0x00004550) return null; // "PE\0\0"
                return br.ReadUInt16();
            }
            catch
            {
                return null;
            }
        }

        public static bool IsExecutableForCurrentProcess(string? path)
        {
            ushort? expected = GetCurrentMachine();
            if (expected == null) return false;
            return GetExecutableMachine(path) == expected;
        }

        public static string GetArchName(ushort machine) => machine switch
        {
            MachineX86 => "x86",
            MachineX64 => "x64",
            MachineArm64 => "ARM64",
            _ => $"0x{machine:X4}",
        };
    }
}
