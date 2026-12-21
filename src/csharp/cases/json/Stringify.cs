using System.Text.Json;

sealed class JsonStringifyCase(JsonElement input) : IWorkload
{
    readonly JsonElement records = JsonElement.Parse(input.GetProperty("text").GetString()!);
    string output = "";
    public object Output => output;
    public int Size => records.GetArrayLength();

    public long RunBatch(int count)
    {
        var source = records;
        var value = output;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            value = JsonSerializer.Serialize(source);
            checksum += value.Length;
        }
        output = value;
        return checksum;
    }
}
