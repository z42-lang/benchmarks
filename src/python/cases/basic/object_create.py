from cases.basic.field_sum import NumberBox, field_sum


def object_create(values, buffer):
    for i in range(len(values)):
        buffer[i] = NumberBox(values[i])
    return field_sum(buffer)


class ObjectCreateCase:
    def __init__(self, data):
        self.values = data
        self.size = len(self.values)
        self.output = None
        self.boxes = [None] * self.size

    def run_batch(self, count):
        values = self.values
        buffer = self.boxes
        checksum = 0
        for _ in range(count):
            checksum += object_create(values, buffer)
        return checksum
