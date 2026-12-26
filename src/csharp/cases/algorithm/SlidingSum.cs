using System.Text.Json;

sealed class SlidingSumCase : IWorkload
{
    readonly int[] values;
    readonly int[] output;
    public object Output => output;
    public int Size => values.Length;

    public SlidingSumCase(JsonElement input)
    {
        values = input.Deserialize<int[]>()!;
        output = new int[values.Length];
    }

    static void SlidingSum(int[] values, int[] output)
    {
        int total = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (i >= 8) total -= values[i - 8];
            total += values[i];
            output[i] = total;
        }
    }

    public long RunBatch(int count)
    {
        var data = values;
        var buffer = output;
        int size = buffer.Length;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            SlidingSum(data, buffer);
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
