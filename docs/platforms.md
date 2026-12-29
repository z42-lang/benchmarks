# 多平台报告与发布

[平台首页](https://z42-lang.github.io/benchmarks/)汇总同一 Git 提交的 Linux x64 和 Browser wasm 报告。CI 在独立的 GitHub 托管运行器上并行测试两个平台，全部校验通过才部署一次。任一平台失败都保留上次发布。各平台分别比较，不合并样本或计算跨平台排名。

## 平台与产物

[目标注册表](../profiles/targets.json)记录稳定 ID、运行方式、计量口径和报告类型。每个目标的文件位于 `<id>/`。旧的 `platforms/<id>/*.html` 链接会自动跳转。程序读取数据时请使用已发布的 `platforms.json` 中各目标的 `path`。站点根目录的 `index.html` 和 `platforms.json` 是平台索引，原 Linux 报告直链继续有效。

| 目标 | 运行时 | 指标与产物 |
|---|---|---|
| linux-x64 | Z42 解释与 JIT、.NET、CPython 独立进程 | CPU、墙钟、峰值 RSS，提供 HTML、JSON、Markdown、Z42 历史和稳定性 |
| browser-wasm | Chromium 内的 Z42 解释器、.NET Wasm、Pyodide 嵌入 CPython | 渲染主线程 CPU、墙钟、渲染进程采样峰值 RSS，提供 report.html 和含各轮原值的 summary.json |

两个平台共用概览、时间指标切换、基准切换和用例卡片。浏览器详情列出各轮 CPU 和墙钟总耗时、预热后 RSS、采样最高 RSS 和读数次数。两个平台都有 Z42 版本趋势和运行稳定性页。趋势按平台归档，每个版本用同次测量的中位数计算倍数。稳定性按本次轮换顺序展示各轮原值和相对首轮变化。浏览器的计时与内存分别采样，采样最高 RSS 可能漏掉短暂峰值。

## CI 并行与发布

1. `snapshot` 查询一次 nightly，校验 Linux SDK 和 Wasm 归档，构建 Release 版 Z42 控制器并检查用例。归档与控制器一起保存在本次工作流的临时产物中。
2. `measure` 按平台和用例分组，当前每个平台三组，共六个独立任务。每个用例的全部语言、执行模式和轮次在同一台机器上串行测量。Linux 计时结束后读取同一进程的 VmHWM，浏览器另起内存轮采样 RSS。每组只上传本组的样本摘要。
3. `benchmark` 等待所有任务成功，每个平台仅恢复一次已发布历史。Z42 按提交、平台、分组、工作量和工具链核验样本，按共享清单顺序还原报告，缺组或重复用例都会阻止发布。中间产物保留 2 天，完整报告保留 30 天。
4. `publish` 在部署前复核主分支最新提交。不同主分支工作流之间仍串行，避免并发更新历史记录。

[Z42 控制器](../tools/bench/src/Shards.z42)按用例在清单中的位置轮流分组。`paired_with` 和 `python_case` 跟随指定的前序用例，前者只约定同机，后者还共享 Python 读数。新增用例无需调整工作流。若耗时失衡，先检查各组的计时、输入规模和浏览器加载成本。

`summary.json` 的 `hosts` 按组号记录 CPU 型号和开始时间，`cases[].shard` 指向相应条目。查看某项用例时以该项 `cpu_model` 为准。版本趋势按用例判断 CPU 型号，旧报告回退到平台级记录。不同组即使 CPU 型号相同也可能运行在不同机器上，不能把不同用例的绝对耗时直接相减来估算某条指令的开销。

## 本地复现

在可读取 Chromium 渲染进程 `/proc/<pid>/status` 的 Linux 主机上准备与 nightly 同一发布的 Linux x64 SDK、Node.js 22 或更新版本、npm、Chromium、jq 和 curl。所有命令从仓库根目录执行。CI 从一次发布查询中锁定 SDK、Wasm 归档摘要及 Z42 提交。手动运行时也请保持这三个值一致。

```sh
z42 run tools/bench --release -- prepare-ci
export CHROME_BIN=$(command -v chromium)
release=$(curl -fsSL https://api.github.com/repos/z42-lang/z42/releases/tags/nightly)
export Z42_COMMIT=$(echo "$release" | jq -er '.body | capture("commit `(?<rev>[0-9a-f]{7,40})`").rev')
export Z42_WASM_SHA256=$(echo "$release" | jq -er '.assets[] | select(.name=="z42-runtime-nightly-browser-wasm.tar.gz") | .digest | sub("^sha256:";"")')
z42 run tools/bench --release --no-build -- browser
z42 run tools/bench --release --no-build -- ci
z42 run tools/bench --release --no-build -- site commit browser-wasm
```

执行 `browser` 时，Z42 自动在 `artifacts/dependencies/browser/` 下按锁文件安装 Pyodide 和 Playwright。仅验证浏览器时，运行到 `browser` 即可。浏览器报告写入 `artifacts/browser-wasm/`。合并站点输出到全新的 `artifacts/site-<完整 SHA>/`，离线查看请保留目录层次。只发布 Linux 时可运行 `site commit`。

## 执行与计量

- [共享用例清单](../profiles/cases.json)定义用例、元素数、预热和基准迭代数。[CasePlan](../tools/bench/src/CasePlan.z42)统一构造向量、正式输入、摘要与答案。[浏览器配置](../profiles/browser-wasm.json)按比例缩短正式批次，三种语言共用同一工作量。二分查找、字典查表和哈希集合查询使用更长批次以降低时钟量化误差。
- [Z42 控制器](../tools/bench/src/browser/)负责构建、顺序调度、校验和报告。先通过全部正确性向量，再轮换四轮，每种配置在每个位置执行一次。计时和内存分别启动无头 Chromium，每个用例独立创建浏览器上下文并重新加载运行时，只有正确性向量共享页面。仅允许从本地路由加载资源。启动、加载、解析、预热和输出序列化均在计时外。
- [浏览器宿主](../tools/bench/platforms/browser/)通过 Playwright 加载各语言适配器。Z42 使用官方 Release Wasm 和 Release 字节码。由于部分 Wasm 客户端时钟无法测得真实耗时，宿主在同步起止标记处读取 performance.now，包含两次标记间的少量调用开销。.NET 11 使用 Release 发布与 Stopwatch，未启用 AOT。Pyodide 加载共享 Python 注册表及用例，在嵌入的非调试 CPython 内使用 perf_counter_ns。
- [Bundle](../tools/bench/src/Bundle.z42)按报告类型校验和发布文件。[Site](../tools/bench/src/Site.z42)核对 HEAD、平台和轮次，生成首页与返回链接。只接受本项目可信任务生成的报告。

### Browser wasm 执行模式

| 报告名称 | JSON 键 | 执行方式 |
|---|---|---|
| Z42 解释 | `z42-interp` | Z42 Wasm 虚拟机解释字节码 |
| C# 解释 | `csharp-interp` | Mono 解释 IL，关闭 Jiterpreter 的热点编译和两种调用优化 |
| C# 默认 | `csharp` | Mono 默认配置，允许 Jiterpreter 将热点编译成 Wasm |
| Python | `python` | Pyodide 内嵌 CPython |

C# 两组共享同一份 .NET 11 Release 产物。每次创建运行时后，适配器读取 Mono 的 `enableTraces`、`enableInterpEntry`、`enableJitCall`。解释组要求全部为 0，默认组要求全部为 1。读不到开关或配置变化会停止测试。结果保存在 `summary.json` 的 `jiterpreter`。解释模式描述的是语言运行时，Chromium 自身仍会编译底层 Wasm。对照解释器时可将基准切换为 C# 解释，评估默认部署时选 C# 默认。

### Chromium 计量方法

`chromium-thread-rss-v3` 在执行前校准当前主机。等待和忙循环各约 150 ms，检查线程 CPU 能否区分两者。再写满 64 MiB Wasm 线性内存，检查渲染进程 RSS 增量是否落在 56–72 MiB。校准时若内外时钟偏差超过下述阈值，使用新页面和浏览器上下文重新校准，最多重试两次。日志中的 `rejected` 保留被拒绝的时钟读数。持续偏差、缺失时钟、CPU 或内存校准异常、结果校验失败都会阻止生成新报告。

- **预热**。浏览器使用同一工作负载实例连续执行三段，每段运行清单指定的 `warmup` 次。校验三段返回值相同，沿用一段预热加正式批次的校验和协议。计时轮在页面内记录三段墙钟时间 `warmup_ns`，不计入正式读数。后两段任一不足 1 ms 标记为过短，较慢一段耗时超过较快一段的 1.2 倍标记为波动。该诊断只能提示复测，无法保证运行时已达到稳态。所有轮次都参与汇总。Linux 仍沿用原有单段预热。
- **时间**。三种运行时在预热后用同步标记包围计时器和工作循环。CDP 只跟踪 User Timing，在同一渲染主线程上取两个 `tts` 之差，微秒转纳秒。同一对标记的 `ts` 差值作为墙钟时间。另存运行时内部时钟 `guest_wall_ns` 交叉检查，允许 2 ms 或 10% 中较大者的偏差。仅当内外时钟超出偏差时，用新上下文重测该项，最多两次，取首个合格样本。原始时钟读数保存在各轮 `rejected` 数组，重测前后的操作数、校验和和输出必须相同。缺失时钟、追踪错误、持续偏差均会阻止发布。主线程 CPU 包含少量标记和跨语言调用开销，排除等待和后台编译、并行 GC 等其他线程的工作。每轮保留 `cpu_ns` 和 `wall_ns`，以四轮中位数除以操作数。
- **内存**。每个计时批次之后单独重跑同一批用例，逐例创建新浏览器上下文。通过页面标记定位渲染 PID 并核对进程类型。预热后和输出前用同步本地请求通知宿主读取 VmRSS，期间每 5 ms 尝试读取一次。两端读数都计入 `rss_samples`。记录 `baseline_rss_bytes` 与 `sampled_rss_bytes`，图表展示四个采样最高值的中位数（MiB）。内存轮同样校验输出、校验和及操作数，不将其耗时纳入计时轮。
- **比较范围**。RSS 包含浏览器渲染开销、运行时、输入和共享驻留页。采样受调度和内核记账粒度影响，可能遗漏瞬时峰值。不能从两次 RSS 的差推算分配量，也不能用 Wasm 容量或 JavaScript 堆大小代替 RSS。请在同一平台和计量版本内比较，Linux 桌面报告使用进程 CPU 和 VmHWM。

## 接入后续平台

1. 增加目标配置、工具链锁和运行后端，先验证正确性、计时边界和采集精度。构建主机与被测设备分别记录。注册新 ID，同时让被测端探测的系统、架构与目标一致。
2. 在 CI 的测量矩阵中登记新平台，同步更新汇总任务的下载清单与站点参数。每个任务只上传自己的 `benchmarks-<SHA>-<id>`，按 ID 下载到独立目录。单独的汇总任务从同一工作流运行按计划获取报告，调用一次 `site`，最后只部署一次。禁止各平台分别覆盖 Pages。
3. 汇总前核对计划矩阵。必测目标失败时保留上次成功站点，检查页说明失败原因。可选设备离线或缺少语言时记录 unavailable 或 unsupported，不能拿旧提交补位，也不能按零计算。
4. 远程设备未来只回传受校验的结构化样本，使用可信 z42 工具重建公开页面。排除设备序列号、主机路径、凭据和原始日志。每次发布保存脱敏配置摘要、采样器版本、运行时摘要及样本来源供复核。

## 可比性与指标

| 目标 | 时间 | 内存 | 限制 |
|---|---|---|---|
| Linux 桌面、嵌入式 Linux | 进程 CPU 时间与墙钟时间 | 进程 VmHWM | 独立进程和宿主内嵌分组，注明是否含运行时 |
| Windows、macOS、移动端 | 目标进程 CPU 时间与单调时钟 | 对应系统原生峰值或采样值 | 明确 API、单位和采样周期，峰值工作集、RSS 与 footprint 独立标识 |
| RTOS、裸机 | cycles/op，注明频率与计数器回绕 | 栈高水位、堆峰值、静态 RAM 和 Flash 单列 | 区分板型、固件、时钟和缓存配置，禁止换算成桌面 RSS |

跨提交趋势还需匹配目标、设备环境、执行模式、计量版本、用例版本、数据摘要、工作量及采样阶段。共享 CI 的波动仅提示复测。缺少 C# 或 CPython 的板卡可展示 z42 自身历史，MicroPython 单列。新增不同指标或轮数前先扩展报告格式和渲染器，保留旧格式读取测试。详见[计量与统计设计](architecture.md)和[执行管线](pipeline.md)。
