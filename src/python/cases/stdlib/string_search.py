def string_search(values, output):
    for i in range(len(values)):
        output[i] = values[i].find("ERROR")


class StringSearchCase:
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
            string_search(values, output)
            if size:
                checksum += output[i % size]
        return checksum
