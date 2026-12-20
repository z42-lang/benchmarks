using System.Text.Json;

sealed class RecursiveSumCase(JsonElement input) : IWorkload
{
    readonly int[] values = input.Deserialize<int[]>()!;
    public int Size => values.Length;

    static long RecursiveSum(int[] values, int start, int end)
    {
        if (start == end) return 0;
        if (end - start == 1) return values[start];
        int mid = start + (end - start) / 2;
        return RecursiveSum(values, start, mid) + RecursiveSum(values, mid, end);
    }

    public long RunBatch(int count)
    {
        var data = values;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            checksum += RecursiveSum(data, 0, data.Length);
        }
        return checksum;
    }
}
