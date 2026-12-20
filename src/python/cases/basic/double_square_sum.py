def double_square_sum(values):
    total = 0.0
    for i in range(len(values)):
        x = values[i]
        total += x * x
    return int(total * 4.0)


class DoubleSquareSumCase:
    def __init__(self, data):
        self.values = [x * 0.5 for x in data]
        self.size = len(self.values)
        self.output = None

    def run_batch(self, count):
        values = self.values
        checksum = 0
        for _ in range(count):
            checksum += double_square_sum(values)
        return checksum
