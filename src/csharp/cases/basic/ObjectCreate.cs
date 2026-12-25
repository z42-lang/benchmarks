using System.Text.Json;

sealed class ObjectCreateCase : IWorkload
{
    readonly int[] values;
    readonly NumberBox[] boxes;
    public int Size => values.Length;

    public ObjectCreateCase(JsonElement input)
    {
        values = input.Deserialize<int[]>()!;
        boxes = new NumberBox[values.Length];
    }

    static int ObjectCreate(int[] values, NumberBox[] buffer)
    {
        for (int i = 0; i < values.Length; i++) buffer[i] = new NumberBox(values[i]);
        return FieldSumCase.FieldSum(buffer);
    }

    public long RunBatch(int count)
    {
        var data = values;
        var buffer = boxes;
        long checksum = 0;
        for (int i = 0; i < count; i++)
        {
            checksum += ObjectCreate(data, buffer);
        }
        return checksum;
    }
}
