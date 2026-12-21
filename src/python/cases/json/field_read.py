import json


class JsonFieldReadCase:
    def __init__(self, data):
        self.records = json.loads(data["text"])
        self.size = len(self.records)
        self.output = [0] * self.size

    def run_batch(self, count):
        records = self.records
        size = self.size
        output = self.output
        checksum = 0
        for i in range(count):
            for j, row in enumerate(records):
                output[j] = row["meta"]["score"] if row["active"] else 0
            if size:
                checksum += output[i % size]
        return checksum
