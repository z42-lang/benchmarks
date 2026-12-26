def gather(values, order, output):
    for i in range(len(values)):
        output[i] = values[order[i]]


class GatherCase:
    def __init__(self, data):
        self.values = data["values"]
        self.order = data["order"]
        self.size = len(self.values)
        self.output = [0] * self.size

    def run_batch(self, count):
        values = self.values
        order = self.order
        output = self.output
        size = self.size
        checksum = 0
        for i in range(count):
            gather(values, order, output)
            if size:
                checksum += output[i % size]
        return checksum
