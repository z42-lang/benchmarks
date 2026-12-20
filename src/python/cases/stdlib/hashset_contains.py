def hashset_contains(values, odds):
    total = 0
    for i in range(len(values)):
        if values[i] in odds:
            total += 1
    return total


class HashSetContainsCase:
    def __init__(self, data):
        self.values = data
        self.odds = set()
        for x in data:
            if x & 1:
                self.odds.add(x)
        self.size = len(self.values)
        self.output = None

    def run_batch(self, count):
        values = self.values
        odds = self.odds
        checksum = 0
        for _ in range(count):
            checksum += hashset_contains(values, odds)
        return checksum
