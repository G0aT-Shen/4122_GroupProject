# 项目工具与本地参考

> 开发记录署名：Shen Hanyang

`local-reference/unity-csharpconsole/` 是2026-10-01从 `E:\4122Game\unity-csharpconsole` 收进来的额外源码，完整保留268个文件，由Git忽略规则排除重复提交。

Unity实际依赖仍为 `Vendor/com.zh1zh1.csharpconsole/`，由 `Packages/manifest.json` 的本地包路径引用。本地参考目录不加载为Unity包；需要维护当前依赖时修改Vendor中实际引用的版本。

项目材料分类见 [目录与归档规范](../docs/目录与归档规范.md)。

`python tools/check_project_layout.py` 检查工作区；提交前暂存后用 `--tracked-only` 检查实际进入仓库的文件。检查包括材料目录、相对链接、Unity资产与meta配对、开发文档署名、现行规则入口，以及旧企划原件SHA-256。GitHub的 `Project layout and document authority` 工作流在push和PR时运行同样检查；归档原件由.gitattributes禁用文本换行转换，避免不同系统误改字节。
