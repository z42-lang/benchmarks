using System.Text.Json;

sealed class GatherCase : IWorkload
{
    readonly int[] values;
    readonly int[] order;
    readonly int[] output;
    public object Output => output;
    public int Size => values.Length;

    public GatherCase(JsonElement input)
    {
        values = input.GetProperty("values").Deserialize<int[]>()!;
        order = input.GetProperty("order").Deserialize<int[]>()!;
        output = new int[values.Length];
    }

    static void Gather(int[] values, int[] order, int[] output)
    {
        for (int i = 0; i < values.Length; i++) output[i] = values[order[i]];
    }

    public long RunBatch(int count)
    {
        var data = values;
        var indices = order;
        var buffer = output;
        int size = buffer.Length;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            Gather(data, indices, buffer);
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
