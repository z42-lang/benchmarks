using System.Text.Json;

sealed class JsonFieldReadCase : IWorkload
{
    readonly JsonElement records;
    readonly int[] output;
    public object Output => output;
    public int Size => output.Length;

    public JsonFieldReadCase(JsonElement input)
    {
        records = JsonElement.Parse(input.GetProperty("text").GetString()!);
        output = new int[records.GetArrayLength()];
    }

    public long RunBatch(int count)
    {
        var data = records;
        var buffer = output;
        int size = Size;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            int j = 0;
            foreach (var row in data.EnumerateArray())
                buffer[j++] = row.GetProperty("active").GetBoolean()
                    ? row.GetProperty("meta").GetProperty("score").GetInt32() : 0;
            if (size > 0) checksum += buffer[i % size];
        }
        return checksum;
    }
}
