using System.Security.Cryptography;
using System.Text;

namespace MultiGitCommit;

/// <summary>
/// 配置文件写入工具：原子写 + 跨进程互斥。
///
/// 背景：<c>settings.json</c> 与 <c>multigitcommit.config.json</c> 都是整文件覆盖写，
/// 原先直接 <c>File.WriteAllText</c>——写到一半崩溃 / 断电会留下半截 JSON（下次读取回落默认值，配置全丢）；
/// GUI 与 MCP / CLI 两个进程同时写同一文件时也可能交错。
///
/// 做法：
/// 1. 先写同目录下的临时文件（<c>.{文件名}.{guid}.tmp</c>），写完再 <c>File.Move(overwrite: true)</c> 替换；
///    替换失败或中途异常都会清掉临时文件，目标文件保持原样。
/// 2. 同一目标路径的写入通过系统临时目录下的哈希命名锁文件串行化（<c>FileShare.None</c>），
///    锁文件不放在仓库 / 数据目录里，不会污染工作区。等待超时抛出 IO 异常，由调用方提示。
///
/// 说明：锁只保证「不会同时写、不会写坏」，整文件覆盖的语义不变（后写者覆盖先写者）。
/// </summary>
public static class AtomicFile
{
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(5);
    private const int LockRetryDelayMs = 25;

    /// <summary>原子写入文本（UTF-8 无 BOM 或调用方指定的编码）。</summary>
    public static void WriteAllText(string path, string contents, Encoding encoding)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Write(path, tempPath => File.WriteAllText(tempPath, contents, encoding));
    }

    /// <summary>原子写入字节（如凭据密钥文件）。</summary>
    public static void WriteAllBytes(string path, byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Write(path, tempPath => File.WriteAllBytes(tempPath, bytes));
    }

    private static void Write(string path, Action<string> writeTemp)
    {
        string fullPath = Path.GetFullPath(path);
        string dir = Path.GetDirectoryName(fullPath) ?? ".";
        Directory.CreateDirectory(dir);

        using FileStream lockHandle = AcquireLock(fullPath);

        string tempPath = Path.Combine(dir,
            "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            writeTemp(tempPath);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch (Exception)
            {
                // 清理临时文件失败不影响主流程（下次写入不会复用该文件名）
            }
        }
    }

    /// <summary>以「目标路径的哈希」命名的锁文件获取跨进程独占锁；等待超时抛 <see cref="IOException"/>。</summary>
    private static FileStream AcquireLock(string fullPath)
    {
        string lockDir = Path.Combine(Path.GetTempPath(), "MultiGitCommit", "locks");
        Directory.CreateDirectory(lockDir);

        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fullPath)))[..16];
        string lockPath = Path.Combine(lockDir, hash + ".lock");

        DateTime deadline = DateTime.UtcNow + LockTimeout;
        while (true)
        {
            try
            {
                return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (DateTime.UtcNow < deadline)
            {
                Thread.Sleep(LockRetryDelayMs);
            }
            catch (IOException)
            {
                throw new IOException(Loc.T("配置文件正被其他进程写入，请稍后重试。"));
            }
        }
    }
}
