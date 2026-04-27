using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using YwOverlay.Models;

namespace YwOverlay.Services;

public static partial class GpuProcessService
{
    /// <summary>
    /// GPU Process Memory パフォーマンスカウンターからプロセス別のGPUメモリ使用量を取得する。
    /// Dedicated降順で上位N件を返す。
    /// </summary>
    public static List<GpuProcessInfo> GetTopProcesses(int topN = 10)
    {
        var results = new List<GpuProcessInfo>();

        try
        {
            var category = new PerformanceCounterCategory("GPU Process Memory");
            var instanceNames = category.GetInstanceNames();

            foreach (var instanceName in instanceNames)
            {
                try
                {
                    int pid = ExtractPid(instanceName);
                    if (pid <= 0) continue;

                    using var dedicatedCounter = new PerformanceCounter("GPU Process Memory", "Dedicated Usage", instanceName, readOnly: true);
                    using var sharedCounter = new PerformanceCounter("GPU Process Memory", "Shared Usage", instanceName, readOnly: true);

                    long dedicated = (long)dedicatedCounter.NextValue();
                    long shared = (long)sharedCounter.NextValue();

                    if (dedicated <= 0 && shared <= 0) continue;

                    string processName;
                    try
                    {
                        var proc = Process.GetProcessById(pid);
                        processName = proc.ProcessName;
                    }
                    catch
                    {
                        processName = $"<pid:{pid}>";
                    }

                    // 同じPIDが複数インスタンスに存在する場合がある（複数GPUアダプタ等）
                    var existing = results.FindIndex(r => r.Pid == pid);
                    if (existing >= 0)
                    {
                        var prev = results[existing];
                        results[existing] = prev with
                        {
                            DedicatedBytes = prev.DedicatedBytes + dedicated,
                            SharedBytes = prev.SharedBytes + shared
                        };
                    }
                    else
                    {
                        results.Add(new GpuProcessInfo(processName, pid, dedicated, shared));
                    }
                }
                catch
                {
                    // 個別のインスタンスでの失敗は無視
                }
            }
        }
        catch
        {
            // カテゴリ自体が見つからない場合は空リストを返す
        }

        return results
            .OrderByDescending(r => r.DedicatedBytes)
            .Take(topN)
            .ToList();
    }

    private static int ExtractPid(string instanceName)
    {
        // インスタンス名の形式: "pid_1234_luid_0x00000000_0x0000ABCD_phys_0_eng_0_engtype_3D"
        var match = PidRegex().Match(instanceName);
        if (match.Success && int.TryParse(match.Groups[1].Value, out int pid))
            return pid;
        return -1;
    }

    [GeneratedRegex(@"pid_(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PidRegex();
}
