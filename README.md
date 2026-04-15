# Battery Discharge Monitor

Battery Discharge Monitor 是一个基于 Windows 托盘的电池功率监控工具，用于持续记录笔记本电池的充放电功率，并以图表方式查看最近 30 分钟或最近 4 小时的历史变化。

## Features

- 托盘常驻运行
- 记录电池充电 / 放电功率到 CSV 日志
- 图表查看最近 30 分钟 / 最近 4 小时历史数据
- 支持开机静默启动
- 固定日志目录，便于跨版本保留历史记录

## Requirements

- Windows 10 / 11
- .NET 8 运行环境（若使用 self-contained 发布版则无需单独安装）

## Usage

### 手动启动

直接运行发布目录中的：

`BatteryPowerLogger.exe`

### 开机静默启动

在托盘菜单中勾选“开机自启动”。
程序会以静默托盘模式随 Windows 登录自动启动。

### 图表查看

在托盘菜单中点击“打开图表”，可查看：

- 最近30分钟
- 最近4小时

图表打开时会从日志目录重新读取历史数据。

## Log Directory

程序默认将日志写入：

`%LOCALAPPDATA%\BatteryPowerLogger\logs`

## Build

在项目目录执行：

```bash
dotnet build BatteryPowerLogger.csproj
dotnet publish BatteryPowerLogger.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Credits & Third-Party Libraries

This project uses **LibreHardwareMonitor** for hardware and battery telemetry access.

- Original project: LibreHardwareMonitor
- Source: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor.git
- License: MPL-2.0

All copyright and license notices belonging to the original LibreHardwareMonitor project remain the property of their respective authors.

## License

This project is licensed under the MIT License. See the `LICENSE` file for details.
