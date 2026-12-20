def linear_search(values, queries, output):
    for i in range(len(queries)):
        x = queries[i]
        pos = 0
        size = len(values)
        while pos < size and values[pos] < x:
            pos += 1
        output[i] = pos


class LinearSearchCase:
    def __init__(self, data):
        self.values = data["a"]
        self.queries = data["q"]
        self.size = len(self.queries)
        self.output = [0] * self.size

    def run_batch(self, count):
        values = self.values
        queries = self.queries
        size = self.size
        output = self.output
        checksum = 0
        for i in range(count):
            linear_search(values, queries, output)
            if size:
                checksum += output[i % size]
        return checksum
