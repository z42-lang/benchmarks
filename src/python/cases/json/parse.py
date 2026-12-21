import json


class JsonParseCase:
    def __init__(self, data):
        self.source = data["text"]
        self.size = data["records"]
        self.output = None

    def run_batch(self, count):
        source = self.source
        value = self.output
        checksum = 0
        for _ in range(count):
            value = json.loads(source)
            checksum += len(value)
        self.output = value
        return checksum
