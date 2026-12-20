using System.Text.Json;

sealed class HashSetContainsCase : IWorkload
{
    readonly int[] values;
    readonly HashSet<int> odds;
    public int Size => values.Length;

    public HashSetContainsCase(JsonElement input)
    {
        values = input.Deserialize<int[]>()!;
        odds = new HashSet<int>();
        foreach (var x in values)
        {
            if ((x & 1) != 0) odds.Add(x);
        }
    }

    static int HashSetContains(int[] values, HashSet<int> odds)
    {
        int total = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (odds.Contains(values[i])) total++;
        }
        return total;
    }

    public long RunBatch(int count)
    {
        var data = values;
        var lookup = odds;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            checksum += HashSetContains(data, lookup);
        }
        return checksum;
    }
}
