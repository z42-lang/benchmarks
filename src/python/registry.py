from cases.algorithm.binary_search import BinarySearchCase
from cases.algorithm.gcd_sum import GcdSumCase
from cases.algorithm.histogram import HistogramCase
from cases.algorithm.insertion_sort import InsertionSortCase
from cases.algorithm.linear_search import LinearSearchCase
from cases.algorithm.max_subarray import MaxSubarrayCase
from cases.json.field_read import JsonFieldReadCase
from cases.json.stringify import JsonStringifyCase
from cases.json.parse import JsonParseCase
from cases.basic.double_square_sum import DoubleSquareSumCase
from cases.basic.field_sum import FieldSumCase
from cases.basic.int_sum import IntSumCase
from cases.basic.object_create import ObjectCreateCase
from cases.basic.odd_count import OddCountCase
from cases.basic.positive_sum import PositiveSumCase
from cases.basic.gather import GatherCase
from cases.algorithm.sliding_sum import SlidingSumCase
from cases.basic.prefix_sum import PrefixSumCase
from cases.basic.square_sum import SquareSumCase
from cases.language.direct_call import DirectCallCase
from cases.language.foreach_sum import ForeachSumCase
from cases.language.recursive_sum import RecursiveSumCase
from cases.language.virtual_call import VirtualCallCase
from cases.stdlib.dictionary_lookup import DictionaryLookupCase
from cases.stdlib.hashset_contains import HashSetContainsCase
from cases.stdlib.list_append import ListAppendCase
from cases.stdlib.string_search import StringSearchCase

CASES = {
    "basic.int_sum": IntSumCase,
    "basic.int_sum_wide": IntSumCase,
    "language.virtual_call": VirtualCallCase,
    "algorithm.binary_search": BinarySearchCase,
    "stdlib.list_append": ListAppendCase,
    "basic.positive_sum": PositiveSumCase,
    "basic.positive_sum_sparse": PositiveSumCase,
    "basic.field_sum": FieldSumCase,
    "basic.prefix_sum": PrefixSumCase,
    "algorithm.sliding_sum": SlidingSumCase,
    "basic.gather_ordered": GatherCase,
    "basic.gather_shuffled": GatherCase,
    "language.direct_call": DirectCallCase,
    "algorithm.insertion_sort": InsertionSortCase,
    "basic.odd_count": OddCountCase,
    "language.foreach_sum": ForeachSumCase,
    "algorithm.max_subarray": MaxSubarrayCase,
    "basic.square_sum": SquareSumCase,
    "stdlib.dictionary_lookup": DictionaryLookupCase,
    "algorithm.gcd_sum": GcdSumCase,
    "basic.double_square_sum": DoubleSquareSumCase,
    "language.recursive_sum": RecursiveSumCase,
    "stdlib.hashset_contains": HashSetContainsCase,
    "stdlib.hashset_contains_large": HashSetContainsCase,
    "algorithm.linear_search": LinearSearchCase,
    "basic.object_create": ObjectCreateCase,
    "algorithm.histogram": HistogramCase,
    "stdlib.string_search": StringSearchCase,
    "json.field_read": JsonFieldReadCase,
    "json.stringify": JsonStringifyCase,
    "json.parse": JsonParseCase,
}
