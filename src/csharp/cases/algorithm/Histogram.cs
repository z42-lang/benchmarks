using System.Text.Json;

sealed class HistogramCase : IWorkload
{
    readonly int[] values;
    readonly int[] output;
    public object Output => output;
    public int Size => values.Length;

    public HistogramCase(JsonElement input)
    {
        values = input.Deserialize<int[]>()!;
        output = new int[16];
    }

    static void Histogram(int[] values, int[] output)
    {
        for (int i = 0; i < 16; i++) output[i] = 0;
        for (int i = 0; i < values.Length; i++) output[values[i] & 15] += 1;
    }

    public long RunBatch(int count)
    {
        var data = values;
        var buffer = output;
        int size = buffer.Length;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            Histogram(data, buffer);
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
