# 语言工程

每个语言目录维护一个独立工程、依赖锁定信息、入口和用例注册表。源码放在语言目录下的 cases/<领域>/<名称>.*，入口只做协议转换、准备、调用和返回结果。禁止在热循环里按 ID 查找函数。平台相关代码留给运行后端。

| 目录 | 首期基线 | 必须记录 |
|---|---|---|
| z42 | 固定版本 SDK 的默认执行模式 | SDK、编译器、运行时、实际引擎及优化选项 |
| csharp | .NET 11 Release，关闭调试器 | SDK、目标框架、运行时、分层 JIT、PGO 和 GC 设置 |
| python | CPython 默认解释器 | 完整版本、构建选项、GC、哈希种子和扩展依赖 |

其他引擎、AOT、PyPy、原生扩展加速均登记独立变体。语言工程不负责计算跨语言比值。

桌面和浏览器共用三种语言的注册表及用例。各工程的 `platforms/browser/` 只负责浏览器适配。C# 使用同一个 [Candidate.csproj](csharp/Candidate.csproj)，发布时通过 `-r browser-wasm` 切换 SDK 和入口。C# 与 Python 在两个平台分别复用各自的 Runner，只有 Linux 读取 procfs。

[Z42 控制器](../tools/bench/src/browser/) 生成运行时资源清单，[浏览器宿主](../tools/bench/platforms/browser/) 按清单加载适配器。每个适配器导出 `load`，返回版本和统一的 `measure(id, json, loops, warmup)` 函数。详见[平台说明](../docs/platforms.md)。

## 新增用例

以 [algorithm.binary_search](assets/spec/cases/algorithm/binary_search.json) 为例，三种语言都采用相同的分工。

1. 在 `assets/spec/cases/<领域>/` 新建规格，填写 `title`、`generator`、`oracle`、操作单位及校验向量。在 [共享用例清单](../profiles/cases.json) 登记 ID 和工作量。报告按 ID 首段自动分组，标题来自规格。
2. 在各语言的 `cases/<领域>/` 中放置算法和对应的用例类。构造时解析输入、准备可复用缓冲区，声明单次操作数。二分查找按查询数计量。规范要求计时的分配（如每次追加前新建列表）仍放在算法内部。
3. 在各语言的 `Registry.z42`、`Registry.cs` 和 `registry.py` 中登记 ID 与构造函数。入口只处理命令行与 JSON，Runner 负责预热、计时、采样与结果封装。新增用例无需修改这两层。
4. 在仓库根目录运行 `z42 run tools/bench --release -- check` 和 `z42 run tools/bench --release -- smoke algorithm.binary_search`，把命令中的 ID 换成新用例。

### 复用输入和答案

| generator | 输入 | 可用的 oracle |
|---|---|---|
| `integers` | 有正负数的整数数组 | `sum`、`positive_sum`、`prefix_sum`、`identity`、`sorted`、`odd_count`、`max_subarray`、`square_sum`、`gcd_sum`、`histogram`、`sliding_sum` |
| `gather_ordered`、`gather_shuffled` | 相同的 32768 项整数和顺序或固定种子洗牌的索引排列 | `gather` |
| `ascii_logs` | ASCII 日志行，关键词分别位于开头、中间、结尾或缺失 | `error_offsets` |
| `wide_pairs` | 约 ±15 亿的相邻整数，每对和为 1 | `sum` |
| `sparse_positive` | 约 3% 正数，其余为负数 | `positive_sum` |
| `distinct_keys` | 32768 个互异键，奇数建表，半数查询命中 | `odd_count` |
| `tags` | 0/1 标签数组 | `steps` |
| `queries` | 有序表与查询序列 | `lower_bound` |

已有规则可直接复用。需要新行为时，在 [Workload.z42](../tools/bench/src/Workload.z42) 添加生成和计数逻辑，在 [Oracle.z42](../tools/bench/src/Oracle.z42) 实现独立验算。语义或计量口径改变时递增规格版本。用 `z42 run tools/bench --release -- cases` 确认配置。

### 可配对观察的用例

| 新用例 | 对照用例 | 观察重点 |
|---|---|---|
| `basic.gather_shuffled` | `basic.gather_ordered` | 三种语言分别共用相同的读取和写出循环，仅索引顺序改变。计时前准备映射和缓冲区，验算时逆转排列并逐项核对。 |
| `basic.object_create` | `basic.field_sum` | 前者计时内逐个构造对象并替换缓冲区内的引用，随后复用同一字段读取逻辑。批次大小不同，按对象比较。 |
| `basic.int_sum_wide` | `basic.int_sum` | 避开小整数缓存范围，前缀和保持在 int32 范围内。 |
| `basic.positive_sum_sparse` | `basic.positive_sum` | 观察正数比例较低的固定分布，输入值域也有变化。 |
| `stdlib.hashset_contains_large` | `stdlib.hashset_contains` | 查询 32768 个不同键，计时前建表，比较每次查询耗时。 |
| `basic.double_square_sum` | `basic.square_sum` | 计时前将整数乘以 0.5。双精度累加平方后乘以 4，精确复用整数答案。 |
| `language.recursive_sum` | `basic.int_sum` | 二分区间递归到单元素，不复制数组。子区间可能超出 int32，递归用 64 位累加，循环用 32 位。 |
| `stdlib.hashset_contains` | `basic.odd_count` | 计时前将奇数加入集合，计时内逐项查找并计数。重复命中也计入结果。 |
| `algorithm.linear_search` | `algorithm.binary_search` | 对同一张有序表查询首个大于等于目标的位置。两者均按查询次数归一化。 |

- `basic.square_sum` 与 `stdlib.dictionary_lookup` 使用同一整数序列和平方和答案。后者在计时前建表，所有查询命中。两个用例的批次长度不同，比较时使用每元素耗时。
- `language.interface_call` 与 `language.virtual_call` 使用相同的标签序列和批次长度。Z42、C# 分别通过接口和基类引用调用，Python 两项复用同一个动态调用实现。
- `algorithm.sliding_sum` 每步移除过期值并加入当前值，写出最近至多 8 项的和。校验器逐个窗口重新计算。
- `algorithm.histogram` 每轮清零 16 个桶，按低四位更新计数。校验器按有符号余数归一化，逐桶核对结果。
- `stdlib.string_search` 用各语言标准库定位首个 `ERROR`，按行计量。校验器逐位置比较子串并核对全部下标。
- `algorithm.gcd_sum` 对每个元素与 60 求最大公约数。计时使用欧几里得算法，验算枚举公约数，零元素贡献 60。

### 防止重复测量

需要同机对照时，可在清单用 `paired_with` 指定前序用例。两项仍各自测量，详见[CI 分组](../docs/platforms.md#ci-并行与发布)。

新增用例前检查输入、容器类型、热循环和操作单位。相同答案可以来自不同算法。若某一对照语言执行的代码和准备过程相同，应共享该语言的测量。

当前 Python 有三组同轮复用。Z42 和 C# 各自单独测量数组与列表、基类与接口。

| 用例 | Python 读数来源 | 原因 |
|---|---|---|
| `stdlib.list_index` | `basic.int_sum` | 都按索引读取 Python list |
| `stdlib.list_foreach` | `language.foreach_sum` | 都用 for-in 遍历 Python list |
| `language.interface_call` | `language.virtual_call` | 都通过对象查找并调用 step 方法 |

在共享用例清单用 `python_case` 指向靠前的独立实现，无需另写 Python 类和注册项。控制器逐项执行校验向量，在生成规则、答案规则、输入摘要、操作单位、元素数、预热和迭代次数一致时共享本轮计时与内存读数。单独运行 `smoke <id>` 时现场测量。报告通过 `python_baseline` 标注来源，不跨轮次或平台复用。工作量变化会使已有趋势在对应版本断开。

### 批次约定

Runner 调用 `RunBatch(count)`（Python 为 `run_batch`）完成预热和正式测量。Linux 预热一段，浏览器预热三段并检查三段校验和一致。每批从索引 0 开始，返回本批校验和。标量逐次累加，序列逐次取 `output[i % size]` 累加，空序列跳过取值。一段预热与正式批次的校验和相加，操作数只统计正式批次。完整序列在计时和峰值采样结束后写入结果。热循环直接调用算法，禁止逐次查询注册表或通过通用回调分派。

### JSON 类库用例

[共享生成器](../tools/bench/src/JsonRecords.z42) 生成同一份紧凑 ASCII 文本，每轮处理整个数组，按记录数折算。计时输入只含整数、布尔值、字符串、数组、对象和 null，避免浮点格式和 Unicode 转义策略影响逐字符校验。

- `json.parse` 从字符串构建可查询的 JSON 树。C# 使用 System.Text.Json 的 JsonElement，Python 使用 json.loads，Z42 使用 JsonValue.Parse。各库对字符串和数值的解码时机不同，解析结果应结合字段读取一起看。
- `json.stringify` 从预先解析的树输出紧凑字符串，要求保留键顺序。
- `json.field_read` 从预先解析的树按名称读取 active，仅对启用的记录读取 meta.score，结果写入预分配数组。

解析和序列化的期望值使用 `{"checksum": …, "output": …}`。每轮只累加记录数或文本长度，计时后再校验末轮的完整结构或字符串。
