namespace YwOverlay.Models;

public record GpuProcessInfo(
    string ProcessName,
    int Pid,
    long DedicatedBytes,
    long SharedBytes
)
{
    public double DedicatedMB => DedicatedBytes / (1024.0 * 1024.0);
    public double SharedMB => SharedBytes / (1024.0 * 1024.0);
}
