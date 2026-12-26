def sliding_sum(values, output):
    total = 0
    for i in range(len(values)):
        if i >= 8:
            total -= values[i - 8]
        total += values[i]
        output[i] = total


class SlidingSumCase:
    def __init__(self, data):
        self.values = data
        self.size = len(self.values)
        self.output = [0] * self.size

    def run_batch(self, count):
        values = self.values
        output = self.output
        size = self.size
        checksum = 0
        for i in range(count):
            sliding_sum(values, output)
            if size:
                checksum += output[i % size]
        return checksum
