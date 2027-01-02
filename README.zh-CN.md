# 轻帧 · QingFrame

[English](README.md) | 简体中文

轻量、便携的 Windows 屏幕工具：截图、录屏、图片编辑与本地文字识别。

**v1.2.2 主程序仅 130 KiB（133,120 字节），无需安装，也不需要额外打包第三方运行库。** 轻帧复用 Windows 自带的 .NET Framework、Media Foundation 和 OCR 组件，而不是把这些运行时重复放入程序。

## 下载

**[下载推荐版本 v1.2.2（EXE）](https://github.com/7575521/QingFrame/releases/download/v1.2.2/QingFrame-1.2.2.exe)** · [完整 ZIP（程序、源码、测试及说明）](https://github.com/7575521/QingFrame/releases/download/v1.2.2/QingFrame-1.2.2.zip) · [所有发布版本](https://github.com/7575521/QingFrame/releases)

| 版本 | 定位 |
| --- | --- |
| [v1.2.2](https://github.com/7575521/QingFrame/releases/tag/v1.2.2) | 推荐主线版本：45° 磁吸旋转、完整图片编辑 |
| [v1.2.1](https://github.com/7575521/QingFrame/releases/tag/v1.2.1) | 缩放、平移、鸟瞰图、可编辑文字、箭头修复 |
| [v1.2](https://github.com/7575521/QingFrame/releases/tag/v1.2) | 首个图片编辑器主线版本 |
| [v1.2beta](https://github.com/7575521/QingFrame/releases/tag/v1.2beta) | DeepSeek 独立实验版 |
| [v1.1beta](https://github.com/7575521/QingFrame/releases/tag/v1.1beta) | DeepSeek 早期独立编辑器实验版 |
| [v1.1](https://github.com/7575521/QingFrame/releases/tag/v1.1) / [v1.0](https://github.com/7575521/QingFrame/releases/tag/v1.0) | 历史版本 |

Beta 版本用于比较不同技术方案，并非必须安装的升级版本。普通用户推荐 v1.2.2；试用 Beta 时请留意功能和交互差异。

> **源码提示：** 当前仓库 main 已同步本机测试过的 v1.3.2 源码；新版 Release 附件尚待上传，已发布下载仍为 v1.2.2。原有 v1.2.1、v1.2.2 和 Beta 标签仍指向早期 v1.2 快照，保留历史不改写。若要获取任一已发布版本的精确源码和测试，请下载对应 Release 中手动上传的版本 ZIP，而不是 GitHub 自动生成的 Source code 压缩包。

## v1.3 系列源码快照

以下三版本已在本机编译测试并同步源码，EXE 与 ZIP 的 Release 附件尚待上传；当前已发布下载仍为 v1.2.2。

| 源码快照 | 更新 | 本机测试 |
| --- | --- | --- |
| [v1.3](https://github.com/7575521/QingFrame/commit/0efb98c0df5a5b00082a54db06053990824c624b) | 选区内常驻图标编辑、可选准星和 7 倍放大镜、像素尺寸 | 127 编辑器 + 39 回归 |
| [v1.3.1](https://github.com/7575521/QingFrame/commit/3714893c60e578add8d27af352608a43da595288) | 41 像素局部十字准星 | 133 编辑器 + 39 回归 |
| [v1.3.2](https://github.com/7575521/QingFrame/commit/d202a17c83af9365778aae47bd2a1273a845fe15) | 61 像素 Windows 原生准星，降低重绘耦合 | 140 编辑器 + 39 回归 |

v1.3.2 主程序 150 KiB（153,600 字节），尚未签名。仅开准星且选区稳定时，300 次合成鼠标移动产生 0 次截图画面重绘请求；不是实机延迟测量。全局快捷键注册、多屏及高 DPI 仍待验证。v1.3 起框选后直接进入原选区编辑状态。

## 主要功能（已发布主线 v1.2.2）

- **截图**：自由选区、窗口吸附、透明圆角、复制与 PNG 保存。
- **录屏**：选区录制为 MP4，支持暂停、恢复及帧率/分辨率设置。目前只录画面，不录制系统或麦克风声音。
- **本地 OCR**：依赖 Windows 已安装的识别语言组件；无需在线识别服务。
- **图片编辑**：支持截图及本地 PNG、JPEG、BMP；画笔、直线、箭头、矩形、椭圆、裁切、撤销与重做。
- **视图操作**：以鼠标为中心滚轮缩放，移动画布，按需开启鸟瞰图。
- **可编辑文字**：画布原位输入、再次编辑、移动、缩放、旋转、选字体和颜色；导出时合并到图片。
- **磁吸旋转**：实时预览，相对角度自动提交。每 45° 设置磁吸点，按住 Shift 临时绕过，数值输入保留 0.1° 精度。
- **托盘常驻与快捷键**：可配置全局快捷键、保存位置和其他偏好。

## 快速使用

1. 下载 EXE 并启动；首次运行会打开设置。
2. 默认截图快捷键 Ctrl+]；录屏 Ctrl+[；OCR Ctrl+Alt+T。
3. 框选截图后按 E 或点击“编辑”；也可以从托盘右键菜单打开本地图片。
4. 退出旧版本（托盘菜单）后再启动新版，以免单实例机制唤醒旧程序。

需要 Windows 10/11 x64 和 .NET Framework 4.8；录屏需要 Media Foundation，OCR 需要可用的系统 OCR 语言组件。当前程序尚未签名。轻帧自身不上传捕捉内容；系统云剪贴板及同步文件夹行为由用户的系统设置决定。

更详细的操作请阅读所下载 ZIP 内的版本对应使用说明。仓库中的[使用说明](使用说明.txt)对应当前 v1.3.2 源码。

## 开发与测试

可克隆 main 分支构建 v1.3.2，也可解压版本对应的完整 ZIP。在兼容的 Windows 系统运行 `src\build.cmd`。主线 v1.2.2 使用 `src\build.cmd editor-test`，再从 checks 目录运行 EditorTest.exe。Beta 使用其包内对应测试命令。主线 v1.2.2 本机 109 项编辑器检查通过，v1.2beta 独立测试报告为 147 项通过；测试覆盖范围不同，不能用数量直接比较质量。多屏、高 DPI、大图内存和实际交互仍需更多验证。

## 计划

- GIF 录制和本地视频转 GIF
- OCR 文字翻译（研究离线和在线方案）
- 性能优化、代码审查及多显示器/高 DPI 兼容
- 多语言支持与跨平台可行性评估

以上为规划，不代表已实现。

欢迎在 [Issues](https://github.com/7575521/QingFrame/issues) 提交问题、建议与使用反馈。详细变化见 [CHANGELOG.md](CHANGELOG.md)。

## 许可证与贡献

[MIT License](LICENSE)。本项目由项目作者主导，GPT 与 DeepSeek 辅助开发和测试；两种实现独立迭代，经反馈决定后续合并方向。

**小小的起点，远大的目标。**
