using System.Text.Json;

static class Registry
{
    public static IWorkload Prepare(string id, JsonElement input) => id switch
    {
        "basic.int_sum" => new IntSumCase(input),
        "basic.int_sum_wide" => new IntSumCase(input),
        "language.virtual_call" => new VirtualCallCase(input),
        "algorithm.binary_search" => new BinarySearchCase(input),
        "stdlib.list_append" => new ListAppendCase(input),
        "basic.positive_sum" => new PositiveSumCase(input),
        "basic.positive_sum_sparse" => new PositiveSumCase(input),
        "basic.field_sum" => new FieldSumCase(input),
        "basic.prefix_sum" => new PrefixSumCase(input),
        "algorithm.sliding_sum" => new SlidingSumCase(input),
        "basic.gather_ordered" => new GatherCase(input),
        "basic.gather_shuffled" => new GatherCase(input),
        "language.direct_call" => new DirectCallCase(input),
        "stdlib.list_index" => new ListIndexCase(input),
        "algorithm.insertion_sort" => new InsertionSortCase(input),
        "basic.odd_count" => new OddCountCase(input),
        "language.foreach_sum" => new ForeachSumCase(input),
        "stdlib.list_foreach" => new ListForeachCase(input),
        "algorithm.max_subarray" => new MaxSubarrayCase(input),
        "basic.square_sum" => new SquareSumCase(input),
        "language.interface_call" => new InterfaceCallCase(input),
        "stdlib.dictionary_lookup" => new DictionaryLookupCase(input),
        "algorithm.gcd_sum" => new GcdSumCase(input),
        "basic.double_square_sum" => new DoubleSquareSumCase(input),
        "language.recursive_sum" => new RecursiveSumCase(input),
        "stdlib.hashset_contains" => new HashSetContainsCase(input),
        "stdlib.hashset_contains_large" => new HashSetContainsCase(input),
        "algorithm.linear_search" => new LinearSearchCase(input),
        "basic.object_create" => new ObjectCreateCase(input),
        "algorithm.histogram" => new HistogramCase(input),
        "stdlib.string_search" => new StringSearchCase(input),
        "json.field_read" => new JsonFieldReadCase(input),
        "json.stringify" => new JsonStringifyCase(input),
        "json.parse" => new JsonParseCase(input),
        _ => throw new ArgumentException(id)
    };
}
