# z42 Benchmarks

在 Linux x64 和 Browser Wasm 上对比 Z42、C# 和 Python。两端均报告 CPU、墙钟时间和内存。浏览器测量渲染主线程 CPU 和渲染进程采样峰值 RSS，Linux 还包括 Z42 JIT。

**[平台首页](https://z42-lang.github.io/benchmarks/)** · [Browser Wasm](https://z42-lang.github.io/benchmarks/platforms/browser-wasm/report.html) · **[Linux x64](https://z42-lang.github.io/benchmarks/report.html)** · [Z42 版本趋势](https://z42-lang.github.io/benchmarks/history.html) · [运行稳定性](https://z42-lang.github.io/benchmarks/stability.html) · [CI 记录](https://github.com/z42-lang/benchmarks/actions/workflows/benchmarks.yml)

报告默认以 Python 为 1，数值越小越好。可切换对比基准，按领域筛选并展开原始读数。浏览器区分 C# 解释和 C# 默认（Jiterpreter）两种模式。两个平台均可查看运行稳定性，在版本趋势图中点击查看各版原值和倍数。跨主机比较仍需复测。

## 本地运行

在 Linux x64 安装 [Z42 nightly SDK](https://github.com/z42-lang/z42/releases/tag/nightly)，然后在仓库根目录运行以下命令。

```sh
z42 run tools/bench --release -- cases
z42 run tools/bench --release -- prepare-ci
z42 run tools/bench --release -- smoke language.virtual_call
```

打开输出目录中的 `report.html`。省略用例 ID 可跑全部用例。要复现 CI 的多轮测试，运行 `z42 run tools/bench --release -- ci`。

## 开发

[新增用例](src/README.md#新增用例) · [工具与复测](tools/bench/README.md) · [测量协议](docs/architecture.md) · [覆盖计划](docs/coverage.md) · [平台接入](docs/platforms.md)
