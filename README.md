# Bannerlord-PortraitFix (`PortraitPoseFix`)

独立 Bannerlord 角色预览/立绘姿态修复 Mod。

## 变更记录

### 2026-12-26 — 退出卸载崩溃修复与反射缓存/签名校验
- `src/SubModule.cs`：移除 `OnSubModuleUnloaded` 中的 `harmony?.UnpatchAll(Owner)`，消除游戏退出时的 `0xC0000005` 崩溃。
- 缓存 `MBGlobals.GetActionSetWithSuffix`、`SelectPreviewSet` 反射 `MethodInfo` 与日志路径，并在打补丁前校验 `(Monster, bool, string) -> MBActionSet` 方法签名。
- 已通过 `Build.ps1` 重新编译 `PortraitPoseFix.dll` 验证无报错。
