namespace WoodRun.Balancer.Health;

public enum HealthCounter
{
    Success = 0x00000001,
    Http = 0x00000100,
    Tcp = 0x00010000,
    Timeout = 0x01000000,
}
