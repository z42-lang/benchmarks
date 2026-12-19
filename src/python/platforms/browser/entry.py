"""CPython entry point embedded by Pyodide. Use the desktop case registry."""
import json
import sys
import sysconfig
import js

if sysconfig.get_config_var("Py_DEBUG"):
    raise RuntimeError("Debug CPython is not a benchmark runtime")

sys.path.insert(0, "/bench")
from registry import CASES
from runner import measure as run_workload


def measure(case, data, loops, warmup):
    workload = CASES[case](json.loads(data))
    return json.dumps(run_workload(workload, loops, warmup, procfs=False, mark=js.benchMark))
