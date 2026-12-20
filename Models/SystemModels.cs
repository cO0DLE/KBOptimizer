namespace KBOptimizer.Models;

public sealed record SpecItem(string Name, string Details);

public sealed record DiskItem(string Name, long Total, long Free)
{
    public long Used => Total - Free;
    public double Percent => Total <= 0 ? 0 : Used * 100.0 / Total;
}
