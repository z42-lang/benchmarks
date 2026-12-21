import json


class JsonStringifyCase:
    def __init__(self, data):
        self.source = json.loads(data["text"])
        self.size = len(self.source)
        self.output = None

    def run_batch(self, count):
        source = self.source
        value = self.output
        checksum = 0
        for _ in range(count):
            value = json.dumps(source, separators=(",", ":"))
            checksum += len(value)
        self.output = value
        return checksum
