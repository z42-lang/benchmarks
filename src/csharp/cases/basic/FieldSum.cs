using System.Text.Json;

sealed class NumberBox(int value)
{
    public int Value = value;
}

sealed class FieldSumCase : IWorkload
{
    readonly NumberBox[] values;
    public int Size => values.Length;

    public FieldSumCase(JsonElement input)
    {
        var raw = input.Deserialize<int[]>()!;
        values = new NumberBox[raw.Length];
        for (int i = 0; i < raw.Length; i++) values[i] = new NumberBox(raw[i]);
    }

    internal static int FieldSum(NumberBox[] values)
    {
        int total = 0;
        for (int i = 0; i < values.Length; i++)
        {
            total += values[i].Value;
        }
        return total;
    }

    public long RunBatch(int count)
    {
        var data = values;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            checksum += FieldSum(data);
        }
        return checksum;
    }
}
