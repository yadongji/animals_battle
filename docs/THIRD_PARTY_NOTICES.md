# 第三方依赖

- xLua：Tencent/xLua，MIT；本机源码缓存提交 `161a6757af2ac30049e9c863534086430a12cb53`。源代码位于 `Assets/ThirdParty/XLua`，Windows x64 原生库位于 `Assets/Plugins/x86_64`，许可证在源码目录 `LICENSE.TXT`。官方仓库：https://github.com/Tencent/xLua 。示例移至 `Tools/XLuaReference`。
- Unity Input System：官方包 `1.17.0`，随项目嵌入于 `Packages/com.unity.inputsystem`。下载自 Unity 官方包仓库；上游：https://github.com/Unity-Technologies/InputSystem/releases/tag/1.17.0 。
- Unity UGUI：官方包 `2.0.0`，随项目嵌入于 `Packages/com.unity.ugui`，来源为本机 Unity 已解析的官方包缓存。
- 两个 Unity 包的上游测试目录移到 `Tools/PackageReference`，避免原型项目为依赖的测试套件额外安装 NUnit；各自许可证及版权文件保留在包中。
- 字体通过 Windows 已安装的 Microsoft YaHei / SimHei / Arial 动态选择，没有复制或重新分发系统字体。

本地缓存和原始策划骨架只读取／复制，原目录与 `E:/9queen` 未修改。
