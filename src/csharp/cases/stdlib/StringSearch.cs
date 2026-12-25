using System.Text.Json;

sealed class StringSearchCase : IWorkload
{
    readonly string[] values;
    readonly int[] output;
    public object Output => output;
    public int Size => values.Length;

    public StringSearchCase(JsonElement input)
    {
        values = input.Deserialize<string[]>()!;
        output = new int[values.Length];
    }

    static void StringSearch(string[] values, int[] output)
    {
        for (int i = 0; i < values.Length; i++)
        {
            output[i] = values[i].IndexOf("ERROR", StringComparison.Ordinal);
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
            StringSearch(data, buffer);
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
