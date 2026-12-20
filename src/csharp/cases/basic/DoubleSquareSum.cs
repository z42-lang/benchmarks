using System.Text.Json;

sealed class DoubleSquareSumCase : IWorkload
{
    readonly double[] values;
    public int Size => values.Length;

    public DoubleSquareSumCase(JsonElement input)
    {
        var raw = input.Deserialize<int[]>()!;
        values = new double[raw.Length];
        for (int i = 0; i < raw.Length; i++) values[i] = raw[i] * 0.5;
    }

    static int DoubleSquareSum(double[] values)
    {
        double total = 0.0;
        for (int i = 0; i < values.Length; i++)
        {
            double x = values[i];
            total += x * x;
        }
        return (int)(total * 4.0);
    }

    public long RunBatch(int count)
    {
        var data = values;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            checksum += DoubleSquareSum(data);
        }
        return checksum;
    }
}
