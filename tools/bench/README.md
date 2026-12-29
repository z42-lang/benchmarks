# bench · z42 仓库工具

在仓库根目录执行。首次需要可用的 [z42 SDK](https://github.com/z42-lang/z42#quick-start)，默认使用 Linux x64 最新 nightly。首次引导由外部 SDK 完成，后续工具代码统一用 z42。运行时包留在本地，不提交二进制。

| 命令（前缀为 `z42 run tools/bench --release --`） | 作用 |
|---|---|
| check | 离线检查规格、参考页、答案 |
| check --gaps | 同时输出未关联页面 |
| cases | 按当前 Linux x64 配置列出用例 ID、名称和操作单位 |
| list | 列出 Linux x64 锁定包 |
| fetch 包名 | 按锁文件下载、校验、解压并探测一个版本 |
| probe [包名] | 只探测指定包的版本和库路径。省略包名时检查全部锁定包，首个缺失项会终止检查 |
| prepare-ci [target] | 默认准备 linux-x64 的四个包。browser-wasm 只准备 .NET SDK，其余依赖由 browser 安装 |
| shards | 输出 CI 分组编号列表 |
| measure &lt;target&gt; &lt;shard&gt; | 仅测量该组的完整轮换，写入 artifacts/shards/ |
| combine &lt;target&gt; | 检查并合并同一提交、同一平台的全部分组，生成报告 |
| ci | 按当前 HEAD 完成轮换，写入 artifacts/commit/ |
| browser | 在独立 Chromium 进程中验证和轮换三个嵌入式运行时，见[平台说明](../../docs/platforms.md) |
| site commit browser-wasm | 校验两份报告并生成平台首页 |
| smoke [用例 ID] | 构建三种语言的工程，运行全部用例或指定用例，归档并生成报告 |
| report 运行目录名 | 离线重建 HTML、Markdown 和 JSON 报告 |
| history 基线ID 后续ID … | 重新校验至少两次归档，生成趋势图和首尾变化表 |

下载由 z42 调用系统 curl，解压调用 tar。摘要使用 Std.Crypto，整包读入内存，较大 SDK 会占用较多主机内存。下载与校验只在准备阶段执行。

## 查看结果

Linux x64 需要 tar、uname、可读的 procfs 和用于下载的 curl。使用 [根目录快速开始](../../README.md) 准备工具链。版本选择见[工具链说明](../../docs/toolchains.md)，构建和采样流程见[流水线](../../docs/pipeline.md)。

在 GitHub Actions 的 **Summary** 查看对比表，或下载保留 30 天的 `benchmarks-<SHA>`，解压后打开 `index.html` 选择平台。本地 `ci` 写入 `artifacts/commit/`。两个平台的概览都可切换对比基准。Linux 展示时间和峰值内存，浏览器展示渲染主线程 CPU、墙钟时间和渲染进程采样峰值 RSS。点用例名跳至详情，展开原始读数可查输入摘要和 CPU 纳秒读数。版本趋势和运行稳定性也可按领域筛选。

## SDK 使用反馈

在仓库根目录分别运行下列最小复现。它们独立于正常构建。现象仅针对上述 SDK，需结合语言规范判断预期行为。

| 复现命令 | 实测现象 | 工具中的处理 |
|---|---|---|
| `z42 run tools/repros/args.z42 -- check` | 带 string[] 参数的 Main 报 arg-count-mismatch，期望 1 个参数，收到 0 个 | 无参 Main 读取 Environment.GetCommandLineArgs() |
| `z42 run tools/repros/foreach.z42` | 遍历非空 ASCII 字符串，调用循环变量的 ToString() 抛出 NullReferenceException | 对十六进制摘要按索引调用 Substring |
| `z42 run tools/repros/bool-foreach.z42` | 2026-12-17 nightly 遍历布尔数组并调用 JsonValue.OfBool 时抛出 NullReferenceException，预期依次输出 false、true | 使用整数索引生成布尔值 |

本环境下 HttpClient 直连 GitHub 被拒绝，curl 经代理成功。尚不能据此断定 SDK 网络栈有缺陷。后续用可控代理测试重定向、证书及超时。每次升级主控 SDK 时重跑复现，记录版本、系统、预期、实际、规避方法以及上游问题链接。修复确认后将最小复现转为正常回归测试。

## 语言适配器接口（设计）

- probe(target) 返回工具链版本、引擎、特性、可用计量接口与限制。
- build(revision, variant, target) 在计时外构建，返回产物、摘要和完整命令。解释器返回锁定的环境和源码摘要。
- launchSpec(artifact, case) 返回参数数组与环境变量，由目标后端启动。构建失败要保留诊断，不能降级为另一种执行模式。

主控及所有适配器统一在 tools/bench 中使用 z42 实现。主控 SDK 与被测 SDK 独立锁定。包括 z42 自身在内的每个候选都使用独立进程。

## 目标后端接口（设计）

- discover() 返回设备身份、系统、CPU、时钟、内存预算和可测指标。
- deploy(artifact) 部署并校验摘要。桌面直接使用本地产物。
- execute(launchSpec, request, timeout) 隔离执行，返回原始结果、资源计数和诊断。
- cleanup() 释放进程或复位设备，失败时也要执行。

桌面使用子进程，嵌入式 Linux 可使用远程代理，RTOS 和裸机使用板级计时器与串口。主机端统一归档，传输时间不计入内核。

## Linux x64 冒烟测试

目标配置中的 `z42_jit` 为布尔值。主控始终使用 `--mode interp`。仅当该值为 `true` 时才额外运行 `--mode jit`。两者复用同一个 SDK 和 Release 包，分别记录正确性、计时与内存。声明支持的模式执行失败会中止本次测试。历史对比要求模式集合一致。

用[仓库根目录的命令](../../README.md)准备锁定版本。主控用候选 SDK 构建 z42 Release 包和 .NET 11 Release DLL，显式指定 CoreCLR 框架版本，CPython 以隔离模式运行源码。各子进程入口都接收同一 JSON 文件路径、迭代数、预热次数和用例 ID。每种实现每批只选择一次内核。

1. 所选用例的所有配置先通过全部向量，再统一开始采样。向量包括空数组、int32 边界、重复键和共享样例。错误答案写入 samples.jsonl 并终止本次运行。
2. 主控按用例生成确定性输入，保存输入、SHA-256 和期望值。每轮中各配置在独立进程执行一次正式负载，同一进程提供时间和峰值内存。累计校验值包括预热，计时和操作数只包括正式迭代。
3. 正式循环前后读取同一进程的 CPU 时间。Linux x64 的 Z42 使用 `Clock.ProcessCpuNanos()`，C# 使用 `clock_gettime(CLOCK_PROCESS_CPUTIME_ID)`，CPython 使用 `time.process_time_ns()`。三者都累计进程所有线程的用户态及内核态时间。墙钟使用各运行时的单调计时器。只在循环外读取时钟。
4. CPU 和墙钟计时结束后读取 /proc/self/status 的 VmHWM，按 KiB 换算字节。它包含运行时、输入、预热和测量期间的驻留峰值，采样点在结果序列化之前，未覆盖进程退出阶段。
5. 格式 5（`linux-process-v3`）在运行根目录保存构建日志、manifest.json、report.html、report.md 和 summary.json，每个用例目录分别保存输入及 samples.jsonl。格式 4 仍从刻度换算 CPU。格式 1–3 仍从单独的内存轮取峰值。格式 1 和 2 归档仍可读取，保留原始 z42 标签，不推断运行模式。重建时检查输入摘要、请求 ID、状态、操作数与校验值。只需要 z42 主控和归档，不启动候选。

本轮不做自适应预热、多轮配对或排名。各语言原生数据布局和 JIT 策略可能不同。正式测量仍按[架构草案](../../docs/architecture.md)实施。

### 正确性与计时边界

- 求和与调用用例逐次累加标量结果。虚调用序列在计时前建立，循环内仅对已选对象调用方法。
- 普通调用和虚调用使用相同的 0/1 标签。普通调用在计时前转为 +1/-1，循环内调用双参数函数，允许自动内联。为满足 CPU 计时精度要求，普通调用使用更多迭代，报告按调用次数归一化。虚调用预建接收者。这两项的差值包括数据布局和内联差异，不能直接作为一次虚分派的成本。
- 正数分支、对象字段、列表索引和整数求和使用相同的 8192 个整数。对象和动态列表在计时前构建，峰值内存仍包含这些对象。
- 前缀和与插入排序复用输出缓冲区。插入排序从原输入逐项构建有序前缀，按输入元素计数，主控使用选择排序独立验算。
- 列表追加使用默认容量，每次迭代在计时区内新建列表。二分查找使用预分配的输出缓冲区，按查询数统计操作量，主控用线性扫描独立验算。
- 序列输出用例每次迭代在计时区内读取一个输出元素加入校验值，位置按迭代号循环，预热和正式测量分别从零开始。计时结束后取最后一次调用的完整输出，逐项核对顺序与内容。该读取开销包含在批次时间内。
- 离线重建只使用归档的预期值和测量记录。格式 2 和 3 保留各向量的期望答案与操作数，重建时重新核对，包括完整序列。格式 1 仅记录向量通过状态。

### 报告与汇总

`smoke` 和 `report` 先核验归档，再从同一份汇总生成三种文件。HTML 内嵌样式，基线和时间指标使用原生单选控件，展开读数使用 details，无脚本、网络或字体下载依赖。可单独复制 HTML 文件查看。

`summary.json` 的格式版本独立于归档版本。格式 2 包含运行 ID、平台、测量方式与 cases 数组。每个用例保存规格版本、组别、逻辑单位、操作数、输入摘要，以及按 z42-interp、可选的 z42-jit、csharp、python 索引的 metrics。各语言都有版本、进程 CPU 时间、墙钟时间、每次操作耗时及进程峰值内存。汇总不包含本地工具链路径和原始输入。

- 新样本直接用 `cpu_ns ÷ ops` 计算 CPU ns/op。纳秒是时间单位，实际分辨率由系统决定。正式轮读数非正或读取失败会中止测试。格式 1–4 的历史归档仍用 `cpu_ticks × 10⁹ ÷ ticks_per_second ÷ ops`，少于 10 刻度时保留空值。
- 墙钟 ns/op 取同一轮的 wall_ns ÷ ops。峰值 MiB 取计时进程的 peak_rss_bytes ÷ 1,048,576，不按操作数平摊。
- 每行并列显示实测值和相对值。基准行为 1，其他行用未舍入的实测值除以基准，显示最多两位小数。基准为零时，其他行显示带“原值”标记的实测值。缺失或精度不足时不做除法。读数只在同一用例、同一工作量内比较，不跨用例计算总分。

## 历史对比

`history` 使用原始归档重新核验每次运行，忽略缓存的 summary.json。按开始时间严格递增传入不同 ID。输出目录由有序 ID 列表的摘要确定，相同列表可离线重建。格式 1 和较早的格式 2 归档缺少环境字段时，仍能单独运行 `report`。

- **环境**。首次运行在 artifacts/.runner-id 创建随机标识，仅将其摘要写入归档。保留本机标识，复制归档时只复制各 smoke 目录。清空缓存导致标识变化时，应重新采集基线。还会检查平台、CPU 型号、允许使用的核心列表、内核、测量方式及旧归档的 CPU 刻度频率。此检查不能保证频率、温度、后台负载和源代码完全一致。
- **工作量**。需要相同的用例集合和顺序。逐项检查 ID、规格版本、组别、单位、输入 SHA-256、规模、迭代次数和预热次数。若要比较单项，两次都用相同的 `smoke <case-id>` 命令。
- **版本**。每种语言独立核对版本字符串和按包摘要定位的工具路径指纹，C# 同时检查 SDK 与运行时。切换候选版本时使用独立锁定条目，更新 smoke 配置后运行。跨版本只显示各次值和首尾差异，至少三次同版本且该项读数完整时另列中位数。
- **解读**。折线按运行顺序等距排列，同一语言使用共同百分比刻度。变化率为（末次值 ÷ 首次值 − 1）× 100%。正数表示消耗增加。旧版 CPU 低于 10 刻度时保留空值，不插值。基线缺失时无法画出相对曲线，首尾缺测时不生成变化率。单轮差异仅用于选择复测目标，不触发自动回归判定。
- **导出**。history.json 中的 runs 为经校验的逐次汇总，comparisons 按用例、语言、指标存储 values、percent 和 median。输出包含 CPU 型号、运行时间和匿名执行环境标识，分享前请核对。

## 提交报告与自动发布

站点首页按目标列出报告，原有 Linux x64 直链继续有效。构建命令及目录约定见[多平台报告](../../docs/platforms.md)。

工作流对分支推送、外部 PR、定时和手动运行生效。同仓库 PR 使用已有的推送检查，外部 PR 测试 GitHub 生成的合并提交。基准任务仅需读取仓库。CI 获取最新 nightly 并验证 GitHub 发布资产的 SHA-256，使用同一构建执行工具和全部轮次。运行 `prepare-ci` 时同步更新本地 nightly 快照。

每种配置在每个位置执行一次，有 JIT 时轮换四轮，无 JIT 时轮换三轮。所有归档必须通过完整性检查，环境、工作量和语言包必须一致。各指标独立取中位数（偶数轮取中间两项的均值），倍数是各语言中位数之比。旧归档中任一轮 CPU 少于 10 刻度，就不显示该语言对应的 CPU 时间及相关比值。轮换报告只适合发现值得复测的变化，不作自动回归判定。

工作流上传 report.html、history.html、history.json、stability.html、report.md 和 summary.json，不上传工具链、原始输入或完整日志。HTML 之间使用相对链接，请放在同一目录。运行 ci 前请确认工作区与要测量的提交一致，本地有未提交修改时 Git SHA 无法完整描述源码。

**首次启用**请在 [Settings → Pages](https://github.com/z42-lang/benchmarks/settings/pages) 将 Source 设为 GitHub Actions。无需创建仓库变量。若此时 main 已完成测试，在 [Benchmarks](https://github.com/z42-lang/benchmarks/actions/workflows/benchmarks.yml) 选择 Run workflow → main 即可补发。

main 每次推送、定时或手动运行成功后自动发布 [最新报告](https://z42-lang.github.io/benchmarks/report.html)。工作流先核对报告中的提交和轮数，部署前再确认提交仍为 main 最新版本。只有发布任务获得 Pages 写权限。PR 和其他分支只验证页面并提供下载。历史提交仍通过对应的 Actions 运行查看。

未开启 Pages 时，main 检查提示设置入口并保留下载包。需要暂停定时测试和发布可将仓库 Actions 变量 `BENCHMARK_PAGES` 设为 `false`，现有页面会保留。删除变量后恢复自动发布。

### 定时发布

- 每 3 小时最多自动完成一次新版测试（UTC 00:00、03:00 等时段）。[调度检查](../../.github/workflows/schedule.yml) 每小时第 8、23、38、53 分钟尝试检查一次。GitHub 可能延迟或丢弃定时事件，时段内后续检查可补跑，不追补已过时段。
- 调度检查仅用 Actions 写权限在 main 触发 `Benchmarks`（显示为 `workflow_dispatch`），不签出代码。主分支已有排队或运行中的测试、本时段已有成功测试，或本时段已尝试两次时跳过。推送和手动运行同样计入，仍可随时手动触发。
- 当前 main 提交的推送或手动派发测试失败后，`workflow_run` 立即请求一次常规检查，复用相同的版本、并发和时段限制。仅在失败记录仍属于当前时段且还有重试额度时，才用最新 nightly 重新派发完整测试。取消、过期提交及 PR 不触发自动恢复。
- 调度前对比同一份 nightly 发布清单和两个平台已发布的 `summary.json`。Linux SDK 和 Browser Wasm 运行时的 SHA-256 均未变化时跳过，不占用重试次数。任一包变化才触发双平台测试。读取失败或摘要无效时检查失败，等待后续检查重试。

**手动复测**：在 **Check benchmark schedule** 的运行记录里选择 **Re-run jobs** 重跑 `check`，或在 **Run workflow → main** 勾选「强制复测当前 main」。两种方式都会跳过时段和版本去重，触发一次新的 `Benchmarks`，在当前 main 上使用最新 nightly 重测两个平台。暂停发布时调度检查仍停用。也可以直接运行 **Benchmarks → Run workflow → main**。

默认不勾选强制复测，供独立定时器补做调度检查。以下命令仍遵守时段和版本去重规则，手动强制复测时追加 `-f force=true`。

```sh
gh workflow run schedule.yml --repo z42-lang/benchmarks --ref main
```

独立定时器需要已有的 GitHub CLI 登录或仅限该仓库的 Actions 写权限。建议在 UTC 每个 3 小时时段的第 30 分钟检查。GitHub 仍负责分配运行器，实际发布时间会受排队和测量时长影响。

### Z42 版本历史

- 定时任务仅在 nightly 包变化后重测。代码推送和直接手动运行 `Benchmarks` 仍使用最新 nightly 完整测试。两次运行之间被覆盖的构建不会补测。
- 主分支发布前读取 Pages 的 `summary.json` 和 `history.json`，校验最后一次记录的提交及 SDK 摘要。读取或校验失败会停止发布。浏览器旧版摘要没有主机和时间信息，从新格式首次发布开始累计。主分支从读取到部署串行执行，只有最新提交可发布。
- 每个平台独立归档。相同 SDK SHA-256 重新测量后替换旧记录，新 SDK 追加。只绘制 Z42 解释执行和可用 JIT 的趋势，保留同轮 Python、C# 的中位数和运行时版本作为基准。默认以 Python 为 1，浏览器还可选择 C# 解释或默认模式。相对值在基准版本变化时断线，绝对值跨 CPU 型号断线。输入摘要、用例版本或工作量变化显示缺测。相同型号也不能保证同机，重要回归需固定机器复测。
- 在 Linux 从刻度切换到进程时钟时，CPU 趋势断线且不计算跨时钟的变化率，墙钟和内存沿用原有可比性判断。旧版任一轮 CPU 读数少于 10 刻度时，该配置的 CPU 趋势留空。点选版本可区分 Z42、基准或双方精度不足。仅基准精度不足时，Z42 原值仍可查看。缺口两侧不连线、不跨版本计算变化率，墙钟时间和内存独立显示。
- 点击或用方向键选择图中版本，查看原值、倍数、主机和较上一版本的变化。无同轮基准或基准为零时只展示原值，比例图留空。归一化能减少部分环境影响，无法消除不同处理器、Chromium 或运行时带来的差异。
- [历史基准](../../src/assets/history/linux-x64-baselines.json) 来自 24 份 Linux 发布归档的 `summary.json`，每项附 Actions artifact ID。键为原始 Z42 记录经 `NightlyPoint` 投影和 `JsonValue.Stringify` 序列化后的 SHA-256。仅在整条记录匹配时补齐，后续发布直接保存同轮基准。
- [首次归档](../../src/assets/history/linux-x64.json) 取自 [a5b1765](https://github.com/z42-lang/benchmarks/actions/runs/50034427561) 与 [0af972b](https://github.com/z42-lang/benchmarks/actions/runs/50200556123) 的 summary.json 和原轮次页。前者缺少 Z42 提交记录，后者通过 SDK SHA-256 对应到 88f5baa。
- 本地 Linux 默认从首次归档生成。将对应平台的 history.json 放到 `artifacts/previous-<target>.json` 后运行 `ci` 或 `browser` 可使用完整历史。手动指定原始运行 ID 的 `history` 命令仍用于本地同机诊断，数据不进入 Pages。
