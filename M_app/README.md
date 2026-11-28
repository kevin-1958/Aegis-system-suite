# M_app — 可选第三方组件

这个目录用于放置「卸载残留」按钮要调用的第三方工具：

```
M_app\RogueCleaner*.exe
```

## 说明

- **该程序不随本仓库分发**，请自行获取并确认其来源与许可。
- 文件名需要匹配 `RogueCleaner*.exe`（例如 `RogueCleaner-v2.0.16-xxxx.exe`）。
- 构建时会自动把它作为资源 `rogue.bin` 内嵌进主程序；程序运行到「卸载残留」时释放到 `%LOCALAPPDATA%\AegisSystemSuite\` 并启动。
- 同目录下的 `RogueCleaner\*.exe` 也会被识别（优先使用主程序目录里的副本）。
- **没有这个文件也能正常编译**，只是该按钮会提示“没找到 RogueCleaner，请把它放到程序目录下”。

## 隐私

本目录内容（可执行文件与其数据目录）已被 `.gitignore` 排除，不会被提交。
