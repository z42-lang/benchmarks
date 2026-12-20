using System.Text.Json;

static class LinearSearch
{
    public static void Run(int[] values, int[] queries, int[] output)
    {
        for (int i = 0; i < queries.Length; i++)
        {
            int x = queries[i], pos = 0;
            while (pos < values.Length && values[pos] < x) pos++;
            output[i] = pos;
        }
    }
}

sealed class LinearSearchCase(JsonElement input) : IWorkload
{
    readonly int[] values = input.GetProperty("a").Deserialize<int[]>()!;
    readonly int[] queries = input.GetProperty("q").Deserialize<int[]>()!;
    readonly int[] output = new int[input.GetProperty("q").GetArrayLength()];
    public object Output => output;
    public int Size => queries.Length;

    public long RunBatch(int count)
    {
        var data = values;
        var keys = queries;
        var buffer = output;
        int size = Size;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            LinearSearch.Run(data, keys, buffer);
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
