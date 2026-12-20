def recursive_sum(values, start, end):
    if start == end:
        return 0
    if end - start == 1:
        return values[start]
    mid = start + (end - start) // 2
    return recursive_sum(values, start, mid) + recursive_sum(values, mid, end)


class RecursiveSumCase:
    def __init__(self, data):
        self.values = data
        self.size = len(self.values)
        self.output = None

    def run_batch(self, count):
        values = self.values
        size = self.size
        checksum = 0
        for _ in range(count):
            checksum += recursive_sum(values, 0, size)
        return checksum
