# 仓库结构与提交前检查

> 开发记录署名：Shen Hanyang

日期：2026-10-01。范围：seed房图、赐福首片和材料归档；分支 `feat/unify-playable-san-flow`。按CONTRIBUTING与工程现有约定检查；本项目没有技能模板所列CODING_STANDARDS、NAMING_CONVENTIONS、GameDebug或GDD Gherkin文件，因此以现行开发规范、Must条目和实际测试用例为依据。

## Code Review — 房图与赐福首片

### Rules [Pass]

Inspector使用私有序列化字段，新输入系统、主线程Unity调用；新数据服务与房图为纯C#。新增Unity资源meta与资源配对提交，既有meta未改写。

### Naming [Pass]

新类型与文件名对应，沿用现有项目命名和格式。对外API与RunStarted/OfferChanged等事件和接口说明一致。

### Code Quality [Pass]

房间节点与模板分离，奖励按节点去重；神明和候选生成使用局部seed随机；取消保持原候选；确认与主动成本独立，拒绝重入。重开创建新服务，UI通过RunStarted重新绑定。现有OnGUI为联调首片，正式UI仍按分工交给6号。

### Performance [Pass]

新服务仅在开奖、确认和切房时执行抽样与集合处理，未新增Update/FixedUpdate随机生成工作。现有OnGUI的绘制分配保留到正式UI接入时处理，本次不据此声称完成发布性能验收。

### Test Coverage [80 EditMode / 14 PlayMode]

EditMode覆盖24种子房图、18配置、同神三候选、持有加权、三神共存和成本边界；当前实现源码与此前80项通过时一致。材料迁移后复跑实际Playable相关PlayMode14项，全部通过；Unity状态ready，无编译或导入进行中。原始结果见本目录两个week3 JSON。

### Game Feel [Existing presentation reused]

保留角色连击、冲刺、受击与现有反馈；赐福选择使用临时界面和领取提示。18条战斗效果、互斥叠加与正式UI仍是后续范围，没有宣称完成完整M-07或Windows发布。

Issues to fix before commit: None.

## 文档与归档

主企划、02赐福设计、Must清单与ADR-0015同步入口/战后领奖、同神三选一、三神共存和1.5倍权重。README、开发规范与架构说明更新实际工程状态，现行及既有开发文档统一署名Shen Hanyang。

目录检查同时验证提交文件中的本地链接、旧根路径、生成目录、Windows大小写冲突、meta配对、署名、现行入口和旧企划原件哈希。原件在archive中保留，分享PDF在exports中保留，额外本地工具副本由Git忽略，实际Vendor依赖未移动。

运行命令：`python tools/check_project_layout.py --tracked-only`。通过自动检查不能保证所有文案语义不会被人为修改；设计变更仍按ADR与非作者评审流程执行。GitHub工作流执行情况在推送后单独核对，不将本地通过伪装成远端CI通过。
