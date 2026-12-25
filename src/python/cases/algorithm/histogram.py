def histogram(values, output):
    for i in range(16):
        output[i] = 0
    for i in range(len(values)):
        output[values[i] & 15] += 1


class HistogramCase:
    def __init__(self, data):
        self.values = data
        self.size = len(self.values)
        self.output = [0] * 16

    def run_batch(self, count):
        values = self.values
        output = self.output
        size = len(output)
        checksum = 0
        for i in range(count):
            histogram(values, output)
            if size:
                checksum += output[i % size]
        return checksum
