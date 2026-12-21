using System.Text.Json;

sealed class JsonParseCase(JsonElement input) : IWorkload
{
    readonly string text = input.GetProperty("text").GetString()!;
    JsonElement output;
    public object Output => output;
    public int Size { get; } = input.GetProperty("records").GetInt32();

    public long RunBatch(int count)
    {
        var source = text;
        var value = output;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            value = JsonElement.Parse(source);
            checksum += value.GetArrayLength();
        }
        output = value;
        return checksum;
    }
}
