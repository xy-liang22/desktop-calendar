# 阶段验证记录

## 2026-12-13  待办、补记与显隐（0.8.8）

使用项目内隔离数据和测试模式。Release 离线构建及发布 **PASS**，0 警告、0 错误，无新依赖，业务 schema 仍为 5。没有读取或修改实际用户的待办、图片和窗口偏好。

| 场景 | 结果与证据 |
|---|---|
| 数据服务 | **435 PASS / 0 FAIL / 1 NOT VERIFIED**。补记、更正、日期上下界、DST、显式顺延记录、父子快照、撤销重做和重新读取，既有批量事务、DDL、层级及存储回归。Windows 时区库对 Samoa 2011 历史跳日仍未验证。见 `artifacts/checks/data/carry-088/checks.txt`。 |
| WPF 全量 | **513 PASS / 0 FAIL**（主流程 494、独立重启 12、损坏保护 5、较新 schema 2）。见 `artifacts/checks/wpf/run-6f7d318f87484fe398c51a8e05d838f8`。首次主流程在 418 项后达到 120 秒限制，未完成，记为 **FAIL（测试超时）**。仅对主流程放宽至 240 秒，保留所有断言，再跑全部通过。 |
| 拖动与层级 | **PASS**。捕获列表后将已处理的轮事件发往其他控件，并对实际 HWND 发送正负 WM_MOUSEWHEEL，检查偏移每次只有一步、重算落点、边缘滚动和取消不写盘。普通窗口 `--ui-check` 用定向测试生成的 28 条隔离任务做实机操作。将 14 拖至 target 中央，保存确认后缩进且父任务显示进度。将 18 拖到 target 上沿，仅改变顺序。实际滚轮下滚、打开 ⋯ 和批量窗口、确认只预选 18、取消并从设置退出，均经电脑操作截图核对。 |
| 补记及快捷键 | **PASS**。控件检查覆盖中栏、所点月格与中栏日期不同、仅最新补记、已完成更正、非法日期保留草稿、撤销并重读。检查中英文渲染图。注册临时测试键并投递 WM_HOTKEY，验证普通与折叠窗口往返、保持置顶偏好、弹窗不被隐藏及注销。 |
| 桌面和更新 | **374 PASS / 0 FAIL**（`artifacts/p1-checks.txt`）。当前用户安装更新至 `v4ff88d56803748d5`，原进程未被强退。开始菜单、图标、7 文件哈希、隔离启动与退出 **11 PASS / 0 FAIL**（`artifacts/entry-checks-c1ac481101a34f9c8957afcbe0f82614`）。 |

**NOT VERIFIED**。电脑操作接口的拖动与滚轮为分开的动作，无法保持鼠标按下同时注入滚轮。可在长列表拖住一行，向下再向上滚动，确认指示跟随新目标，按 Esc 取消。热键测试覆盖注册和消息分派，未用物理键盘触发系统全局组合键。普通 GUI 检查窗口不证明桌面 owner 的 Win+D 行为，本次未改该技术方案。

## 2026-11-13：0.8.7 批量编辑入口位置

仅将中栏独占一行的批量按钮移至右上角工具栏，加号左侧使用28 DIP列表图标；本地化悬停/无障碍名称及原批量命令保留，可写状态同步禁用。

- **PASS**：Release构建及离线发布0警告/0错误；已有工作流定向检查17/0，从工具栏按钮的路由点击进入批量窗口，继续验证选中项保存、范围确认、层级撤销、DDL及拖动捕获。证据：`artifacts/checks/wpf/toolbar-087-final/checks-workflow.txt`。
- **PASS（离屏渲染）**：查看中英文`workflow-toolbar-zh/en.png`，中栏200 DIP下按钮同排、加号及批量入口完整且无重叠，标题在极窄宽度正常省略；独占一行的大按钮已移除。最初单独Panel抓图因布局坐标偏移得到空图，改为完整窗口渲染后核对，不将空图当作界面通过。
- **PASS**：实际安装更新0.8.7（`v94586e22090d55a3`）；开始菜单/7文件哈希/隔离启动退出11/0，证据`artifacts/entry-checks-bf281810c04b4bad9b6d0154f0406142`。个人数据未读取或改动。
- **NOT VERIFIED**：电脑控制再次返回native pipe不存在（os error 2），本轮没有实际桌面鼠标或屏幕截图证据；不要求用户重复检查业务功能。数据schema5和桌面owner未改，不重复运行无关的完整数据/窗口回归，原结果见下节。

## 2026-11-13：0.8.6 待办工作流

dev/todo-workflow 基于 f89db0b；本轮只新增待办拖动滚动、批量日期/类型、层级移动和 DDL，schema4→5。没有读取/修改真实用户planner、安装依赖或变更桌面owner。

| 检查 | 结果及证据 |
|---|---|
| 数据、迁移、事务、关系、历史保护与既有回归 | **420 PASS / 0 FAIL / 1 NOT VERIFIED**；`artifacts/checks/data/workflow-final/checks.txt`。NOT VERIFIED仍为Windows时区库的Samoa 2011资料边界。 |
| 新增WPF工作流定向检查 | **17 PASS / 0 FAIL**；`artifacts/checks/wpf/workflow-geometry-fixed/checks-workflow.txt` |
| 完整WPF、独立进程重启、损坏与更新schema保护 | **494 PASS / 0 FAIL**（475+12+5+2）；`artifacts/checks/wpf/run-a89aad085b1f481ea6621e2b6159b50f`。包含捕获重入/预览几何修复后的完整回归。 |
| 窗口/owner/托盘/恢复/缩放回归 | **374 PASS / 0 FAIL**；`artifacts/p1-checks.txt`。属于程序化检查，不替代Win+D实机视觉。 |
| 隔离安装、更新、卸载保护 | **20 PASS / 0 FAIL**；`artifacts/checks/install/run-1eb5b5bb915047029dc6a25ac1f8bce9`；仅项目隔离目录。 |
| 实际安装版、开发输出与开始菜单一致性 | **11 PASS / 0 FAIL**；`artifacts/entry-checks-7f90fbb07a1b45f1a0b20cb1fed3671c`；7文件哈希一致，开始菜单目标及图标正确，实际安装EXE使用隔离数据启动并正常退出。 |
| Release构建与最终发布包 | **PASS，0警告/0错误**；离线发布至`artifacts/package`，0.8.6，包ID `198c3f1ff0109a80`；7文件哈希均与清单、最终开发输出一致。 |

数据新增覆盖：子树移动保留ID/Activity链接、循环拒绝、提升/跨级插入一次撤销、完成快照失效；批量只改选择项、缺失引用及写入中断时原文件不变；时间/日期DDL格式、跨时区换日、DST缺口/歧义/23小时日、计划日变更、重启；真实schema4去除deadline字段并重算校验和后迁移；周期仅本次/后续层级、已完成后代历史保护、单次脱离后的ID/链接/墓碑不重复生成；未选后代拒绝隐式转换，显式整树批量改型可保存。

WPF新增覆盖：编辑器中文冒号规范化、DDL保存和非法时间保留输入；批量选择及范围确认；层级窗口保存与撤销；真实ScrollViewer捕获中路由滚轮改变偏移但不写盘、Esc释放、切日取消；中心/边缘命中与提示、预览前后行高和视口几何不变；共享DDL前缀及中英文资源。已查看`workflow-deadline-editor.png`、`workflow-todos.png`的WPF渲染输出，标题、DDL、列表缩进、暗色边界可读；这是离屏渲染，不是屏幕抓图。

修正过程保留：初次编译匿名对象重复Text属性，已修复。首轮WPF发现测试语言未还原、资源值与key相同被误判、历史内联测试未确保主窗口激活；修正测试前置状态后通过。拖动Esc和目标提示进一步暴露CaptureMouse同步重入清空来源，修复重入与取消检查后通过；DPI下改变边框厚度仍会舍入改变行高，改为固定几何、仅着色标记，新增断言通过。没有删除这些失败检查或将其算作通过。

**NOT VERIFIED**：computer-use技能与备用cua均返回“Computer Use native pipe is unavailable … file specified (os error 2)”，未执行真实鼠标按住＋滚轮或桌面截图。不可把自动控件操作写成肉眼GUI验收。必要人工仅一组：打开长待办列表，按住任务滚轮滚动，分别放到另一行中心与边缘核对提示/层级，按Esc试取消；不重复要求已通过的Win+D/任务栏/Alt+Tab。Windows10、混合DPI实机、Explorer重启/休眠仍沿用历史限制。

用户确认“已从托盘退出，可以更新”后，核对无旧进程并执行现有用户级更新脚本。实际安装已更新到0.8.6（`v198c3f1ff0109a80`），开始菜单及已启用的自启动入口随之指向新版；没有新增启动项、桌面快捷方式或系统设置。安装和一致性测试没有访问真实planner、图片或偏好；首次用户使用0.8.6保存数据时才写schema5，旧文件按存储机制保留备份。可从开始菜单启动新版，不需再次执行安装命令。

## 2026-11-06：0.8.5 子任务类型选择与继承

从main 66a7d5b在dev/subtask-types增量修订。只改新增子任务草稿、编辑入口及原子新增命令；数据schema4、桌面owner、安装机制和既有用户数据不变。普通/持续三类可混合；周期父子仍共用规则，不引入独立子系列。

| 检查 | 结果 | 隔离证据 |
|---|---|---|
| 数据、保存与回读、完成快照、范围取消、Undo/Redo及既有回归 | **387 PASS / 0 FAIL / 1 NOT VERIFIED** | artifacts/checks/data/run-130ff544f6824f39a535418e6b58e47b |
| WPF控件、编辑保存、独立进程重启、损坏/未来schema保护 | **478 PASS / 0 FAIL**（459+12+5+2） | artifacts/checks/wpf/run-36e329bbec364abaabca0edf8082ea3b |
| 窗口、owner、托盘、位置/折叠恢复与缩放回归 | **374 PASS / 0 FAIL** | artifacts/p1-checks.txt；正常Windows桌面会话 |
| 实际安装版、开发输出和开始菜单一致性 | **11 PASS / 0 FAIL** | artifacts/entry-checks-04e8924ca0ce4730a51e705aff04fc5a |
| Release构建与离线框架依赖发布 | **PASS，0警告/0错误** | artifacts/package，0.8.5，7文件清单 |

新增数据检查覆盖普通/持续历史/持续最新父子九种组合；本地子任务原子物化虚拟周期父发生；稳定ID与持续范围；跟随子任务的共享间隔/不同发生身份；不合法父引用或持续模板拒绝且磁盘不变；父任务完成前快照保存重启恢复；取消父发生保留已完成后代，撤销恢复未完成持续子任务。控件检查覆盖三种默认类型、独立覆盖、周期默认跟随及范围确认、本地类型隐藏系列范围、已完成父发生不静默添加模板、混合类型重新读取。历史P4仅本次子任务检查改为明确选择普通类型，继续检查仅本次和历史保护，没有删除失败断言。

**PASS（实际电脑操作范围）**：通过computer-use连接正常桌面会话，在`--ui-check`隔离数据目录打开主窗口和新增编辑器，看到真实深色表单和四类顶层下拉选项；实际输入测试标题、Enter快速新增后，月历与中栏出现同一任务；打开设置、鼠标滚动/拖动滚动条并正常退出，进程/窗口消失。测试数据仅在artifacts/ui-check-preferences。初次在沙箱启动的隔离进程无法被桌面工具选择，已只清理该自建测试进程，再在正常桌面启动；没有结束用户程序。

**PASS（控件渲染，非桌面鼠标证据）**：逐张查看subtask-type-follow.png和subtask-type-override.png，类型、范围、解释文字与保存/取消清晰，无重叠；跟随类型使用父规则且锁定发生日期，独立类型无系列范围。图像位于上述测试目录，不提交。

**NOT VERIFIED**：电脑工具仅返回主窗口，跨调用时把输入焦点切回主窗口，既有点击外部保存行为随之触发；顶层下拉的连续选择/编辑输入及子任务弹窗内全程鼠标选择未可靠闭环，未把原生可见或程序赋值记成鼠标验收通过。类型保存及范围行为已经由WPF驱动检查，不要求重复功能测试；仅需日常使用时在父任务“新增子任务”检查一次默认类型并切换后保存的手感。历史Samoa2011时区资料仍1项NOT VERIFIED；Win10、混合DPI、Explorer重启/休眠及长期运行未在本次重测。没有新已知产品FAIL。

首次新增测试编译出现局部变量命名冲突CS0136，修正测试变量后完整重跑通过；没有更改产品语义来规避测试。用户已从托盘退出原Release程序，构建没有结束该程序。现有当前用户安装更新到0.8.5（v816a4c7a3e973c13），开始菜单指向此版本，7文件哈希与开发版/发布包一致；安装版通过隔离生命周期启动/正常退出检查。未读取或写入真实planner-data、图片或偏好，既有自启动选择保持不变。从开始菜单启动即可使用。

## 2026-11-05：0.8.4 时区、日程关联/排版、分类连续编辑与离线黄历

基于main a3b3092，在dev/activity-timezone增量实现；用户明确批准旧Todo浮动时间兼容规则、lunar-csharp 1.6.8 MIT离线依赖，以及验收后同步main。没有修改桌面owner方案、启动项配置或真实planner/图片，未启用多电脑同步。详细语义见PRD/DECISIONS/DATA_MODEL/CALENDAR_DATA。

| 检查 | 最终结果 | 隔离证据 |
|---|---|---|
| 数据/原子JSON/迁移/关联/DST/备份恢复 | **367 PASS / 0 FAIL / 1 NOT VERIFIED** | artifacts/checks/data/run-5e2508438cdb47e6848b674eca17efdc |
| WPF控件与独立进程恢复/损坏/未来schema | **451 PASS / 0 FAIL**（432+12+5+2） | artifacts/checks/wpf/run-f80f74da7ce64b219d237c9760195f38 |
| 窗口/owner/托盘/恢复/缩放回归 | **374 PASS / 0 FAIL** | artifacts/p1-checks.txt；正常Windows桌面会话执行 |
| 隔离安装/更新/卸载/数据保护 | **20 PASS / 0 FAIL** | artifacts/install-checks.txt；含新增缺库/许可证拒绝 |
| 实际安装/开发包/开始菜单一致性 | **11 PASS / 0 FAIL** | artifacts/entry-checks-67e8fe0a6b8a4c169be7557bb8b8f885；7文件哈希相同，隔离启动实际安装EXE成功 |
| 构建与框架依赖发布 | **PASS，0警告/0错误** | artifacts/package，0.8.4，7文件清单 |

新增重点证据：跨时区换日与来源时间不变；旧浮动/日期任务不移日；周期邻日查询与发生ID；持续日期规则；手动/显示时间排序；DST空洞/歧义拒绝；旧schema3真实字段迁移后完成快照Guard和混合子任务恢复；显示偏好不写业务JSON。黄历1901–2100每年月末共2400样本及闰日/越界检查通过，不代表传统宜忌科学有效性。

控件检查覆盖两页真实Activity换算、标题心情与时间摘要同行、Todo展示无时区、编辑保留来源墙钟并选中换算日、按日期/层级筛关联及保留跨日已有链接、备注内外ScrollViewer实际偏移、草稿/取消不丢内容、分类连续保存/只读失败重试/关闭弃未保存内容、时区偏好保存与重新建Controller、UTC−12/UTC+14的折叠标题及恢复今天、无效时区拒绝不污染Pending。完整既有P3–P8检查也执行。

逐张查看实际WPF控件渲染输出：revision-activity-inline、revision-category-batch、revision-activity-notes-scroll、revision-timezone-settings、revision-almanac-zh-CN/en。确认摘要与时间同一文本流、心情在标题后、分类深色可读、保存后可继续编辑、中英黄历全文与来源可读。短日程块仍由实际时长约束，长摘要可能被裁剪，详情/悬停可读全文；设置中的平台时区名称随Windows语言。渲染图位于上述隔离目录，**不是电脑控制工具的实际桌面截图或真实鼠标操作证据**。

### 本轮发现的问题与修复

1. 新测试初次编译访问错误测试路径接口、返回ID误用Value，已修正；不计为产品回归。schema4第一次备份测试暴露读取上限硬编码3，已改为统一CurrentSchema并完整重跑367项。schema3迁移还显式保护手动0进度与原完成快照，不重复执行v2语义迁移。
2. 新增分类后，原重启测试的期望ID文件在新增前生成，造成一次顺序断言失败；期望改在全部操作结束后保存，保留排序断言。窗口旧“仅平台/Core”依赖断言失败，按用户批准扩大为唯一lunar 1.6.8.0白名单，同时检测应用/Core引用，未放开其他库。
3. 本地化遍历发现空s:String资源触发XAML构造异常；改为非空中文说明并为英文词表保留换行，全部上游宜忌术语英语覆盖通过。长黄历全文原会挤占中栏，改为明确的日期详情入口和悬停。编辑当前分类草稿后清除之前的“已保存”提示，避免误导。
4. 跨日测试曾使用不存在的Windows ID UTC-12，改为本机Dateline Standard Time；同时修复无效时区调用先拒绝再设置Pending，避免退出时重抛失败请求。折叠进入/恢复原有两处系统日期改为显示时区日期，UTC−12/+14验证通过。
5. 跨日Todo编辑测试误将保存前的旧实体作为original，正确触发陈旧编辑保护；改取保存后的实体，保留保护逻辑，验证成功保存/关闭并选中显示日期。没有通过删断言或跳过失败来通过。

### NOT VERIFIED 与最少人工体验

computer-use原生管道返回unavailable/os error2，不能选择窗口或获取真实桌面像素；未反复请求审批、未自造输入工具绕过限制。备注的真实鼠标滚轮手感、原生时区/关联下拉点击仍 **NOT VERIFIED**；仅需更新后在日程编辑器试一次选日期关联与备注滚动，日常查看简洁时间即可，不必重新验收Win+D/任务栏/Alt+Tab。Win10、混合DPI、Explorer真实重启、休眠、隔夜运行及历史Samoa2011时区资料缺口保持原限制。

现有用户级安装入口已更新到0.8.4（v591230526448c787），运行中的旧实例未结束；用户从旧版托盘退出再从开始菜单启动即可。安装脚本不读写真实个人JSON和图片；安装版测试继续注入隔离目录。

## 2026-11-05：main 合并核验

**PASS**：合并前工作区干净；fetch后确认远程无分叉（origin/main...dev/p7-p8=0/32），本地/远程main均为d0e76d5。已执行git switch main及git merge --ff-only dev/p7-p8，main到达3817716；git diff --exit-code dev/p7-p8 HEAD为空，功能代码与已测版本完全一致。随后仅追加README/PRD/DECISIONS/TESTING的基线说明，无产品代码改动，不重复运行功能测试。下节自动/渲染结果及NOT VERIFIED仍适用；合并不等于新的GUI验收，不创建正式Release。

## 2026-11-05：0.8.3 表情网格、分类标签/排序与待办说明

### 已实现与实际验证

- 日程emoji/心情沿用可编辑ComboBox，Popup为八组、650+离线Unicode候选的多列方格，带分组、常用中英搜索、清除及自定义输入。筛选不覆盖已输入的自定义表情；Esc关闭面板而非保存整个编辑器。分类字段共用同一多列标签Popup（快速新增、完整待办、日程、周目标），保留单选、颜色覆盖及旧归档/优先级分类引用。
- 分类管理拖动以绿色线标记插入位置，支持上下移动按钮。复用SortKey及原事务/撤销，完整活动ID序列严格校验；不改ID、归档项、分类色或既有Todo/Activity关联。列表刷新保留同一选中分类的未保存名称；保存名称不能复原旧排序键。原同键分类编辑保留数组位置，补齐缺失预置只追加。
- 中栏标题下方的小字将说明与分类/类型合并为一行，长文省略、悬停显示原文；多行正文仅在展示时折成一行，不写回或截断数据，兼容旧空值。

| 执行 | 结果 | 当前证据（忽略产物） |
|---|---|---|
| 数据/JSON/关联/排序/Undo/Redo/保存失败 | **343 PASS / 0 FAIL / 1 NOT VERIFIED** | artifacts/checks/data/run-3be98c9516c1443aa40aa7c3a15b43ab/checks.txt；新增13项分类排序检查 |
| WPF控件、真实Window、独立进程恢复 | **419 PASS / 0 FAIL** | artifacts/checks/wpf/run-70337bb1dde04e9fb95a14b734d66c4c；新增网格列坐标、Popup归属/键盘、双语筛选、草稿、说明行、插入目标及重启分类顺序 |
| 窗口/owner/托盘/缩放/恢复回归 | **374 PASS / 0 FAIL** | artifacts/p1-checks.txt，正常Windows桌面会话 |
| 隔离安装/更新/卸载/数据保护 | **18 PASS / 0 FAIL** | artifacts/install-checks.txt |
| 实际安装/开发包/开始菜单一致性 | **9 PASS / 0 FAIL** | artifacts/entry-checks-c92d61738333465ebbde5a196624d0cd |
| Release构建与发布 | **PASS，0警告/0错误** | 0.8.3；当前bin只保留Release，未新增依赖 |

代理已逐张查看控件渲染图：picker-emoji-zh/en、picker-mood-zh/en（多列彩色表情）、picker-categories-zh/en（标签换行）、picker-category-management（深色列表/选中态）及picker-todo-description（主界面说明行及省略）。图位于上述最新WPF目录；这是实际WPF控件渲染输出，**不是电脑控制工具的桌面截图或物理点击证据**。保存、撤销、只读失败、归档保护及JSON/独立WPF重启检查均已执行。

### 失败、修正和未验边界

1. 首次Release构建因用户运行的旧EXE锁住Core DLL而复制失败，未结束进程；用户正常退出后重新构建通过，未保留额外配置或旧版副本。
2. 首次控件回归在P5展开周目标后立即查找CheckBox失败，并导致保存/后续读取的依赖失败；保留原断言，增加实际布局更新/可见等待及p5-goal-selection-diagnostic.json。随后记录到周上下文一致且目标已呈现，整套通过；没有通过删断言、假关联或修改业务数据规避。
3. 图像核对发现派生ListBox未自动取得应用隐式主题，分类管理仍有系统白色框线；新增局部深色列表模板，重新生成图并确认。第一次单卡说明截图因父滚动区域裁剪为空，改为BringIntoView后截主界面，不用空图宣称通过。
4. 本轮computer-use按技能初始化成功，但list_windows返回native pipe unavailable / os error2；不重复审批、不自造屏幕输入工具。**NOT VERIFIED**：真实鼠标的原生DragDrop插入线/滚动手感、实际下拉点击与搜索输入法手感。WPF路由事件、坐标和事务验证不能替代这些。历史Samoa2011时区资料不足、Win10/混合DPI/Explorer重启/休眠/隔夜等限制不变。

最少人工体验只需一组：从开始菜单启动0.8.3，设置→管理分类，拖一项核对绿色插入线与插入手感；上下移按钮可作为稳定替代。不要求重复已自动验证的保存/重启、关联或已验收桌面行为。

已更新当前用户稳定安装至versions/v7cd324d00b680882，五个运行文件与Release/包SHA256一致；不改个人JSON、图片、设置或启动偏好，安装烟测使用隔离数据。继续dev/p7-p8，不合并main、不创建Release。旧原始报告按获批最新轮保留策略清理，失败和修正事实在本节记录。

## 2026-11-04：仓库整理与 main 基线准备

### 变更与安全范围

本轮不改业务逻辑、schema或桌面owner。根目录辅助C#文件原样归到App，同程序集检查原样归到tests/WpfChecks，XAML/项目入口仍在根目录；停止的DesktopHostProbe实验源码由Git 310a87b保留。旧研究和P1–P9过程移到history；README只列当前入口。所有默认构建/测试/发布配置统一Release，启动脚本改名Start-DesktopCalendar.ps1，生成的开发快捷方式改为Desktop Calendar.lnk。

清理217处旧生成目标约318.46MiB，另清除实验残留约2.31MiB；后续测试生成物不计作原有清理量。重新生成后，bin/obj/artifacts及Core/测试输出合计约18.84MiB，其中仍有用户运行的bin/InteractionFix（PID45220），脚本主动保留、不结束进程。此目录不在Git中；正常退出后重跑清理即可移除。默认只保留Release、当前发布包、最新已知报告；未知artifacts内容保留，拒绝跟踪文件和重解析路径。个人数据和用户级安装中的历史版本未清理。

### 本轮实际执行

收尾补充：用户确认从托盘退出后，代理核实没有DesktopCalendar进程，执行同一清理脚本，移除原先保留的bin/InteractionFix。**PASS**：bin仅剩Release，Release EXE清理前后SHA256一致；未改个人数据或main，无需重跑功能回归。上文PID45220及目录保留描述为清理前状态。

| 验证 | 结果 | 当前证据（均为忽略产物） |
|---|---|---|
| 离线Release重建 | **PASS，0警告/0错误** | bin/Release/net10.0-windows |
| 窗口/owner/托盘/缩放/恢复 | **374 PASS / 0 FAIL** | artifacts/p1-checks.txt，正常Windows桌面会话 |
| 完整数据/可靠性/类型转换 | **330 PASS / 0 FAIL / 1 NOT VERIFIED** | artifacts/checks/data/run-f0f977b20f3c49b0b9c7121a951cd3ac/checks.txt |
| WPF控件/编辑器/独立重启/损坏保护 | **392 PASS / 0 FAIL** | artifacts/checks/wpf/run-85a65be7f5374b1783b45640fa92fb42 |
| 清理的预览/源文件/活动程序/未知内容保护 | **7 PASS / 0 FAIL** | artifacts/checks/workspace/checks.txt：实际创建可丢弃产物，WhatIf保留，执行后删除，未知文件/Release/包保留，源码及XAML SHA256不变 |
| 隔离安装/更新/卸载 | **18 PASS / 0 FAIL** | artifacts/install-checks.txt；checks/install/run-dd4162ed8bcf422faed664766252e218 |
| 开发/包/实际安装/开始菜单 | **9 PASS / 0 FAIL** | artifacts/entry-checks-d6e365747ad6400497f189a211cfd33b |

数据层和数据测试源码本轮没有改动；所有13项ConversionChecks均执行通过。前次文档343项汇总本轮未复现，以本轮完整程序和checks.txt的实际330项为准，不将旧汇总复制为新证据。历史Samoa2011时区资料不足仍为NOT VERIFIED，不修改系统时区资料。

### 失败与复验

- 首次重建出现9个重复程序集特性错误：主项目取消旧实验排除项后，未清掉的experiments/DesktopHostProbe/obj被默认源码扫描。确认该目录没有跟踪文件、运行进程及重解析点后删除残留，重新构建和全部回归通过；没有禁用程序集特性或跳过测试。
- 首次在受限执行会话跑隔离安装得到17 PASS/1 FAIL（已安装组件桌面HWND烟测）；改在正常桌面会话执行原测试为18/0。未修改或删除断言。失败与会话条件相关，不能当首次通过；失败当轮汇总已记录，原细分JSON在成功轮按最新报告策略清理，不能据此断言唯一系统原因。
- 本轮没有重跑3分钟监测或物理GUI交互，因为功能逻辑未改变；上一轮结果在下节，不能冒充本轮新执行。电脑控制管道不可用的限制、Win10/混合DPI/Explorer实际重启/休眠/隔夜未验状态继续保留，无需重复人工验收已确认的桌面行为。

发布包仍为0.8.2，已更新既有当前用户安装至versions/v48826e591d2499c2，开始菜单目标/图标与Release五个运行文件SHA256一致；安装版只以隔离生命周期数据烟测，不读真实planner数据，不新建启动项或结束旧实例。旧实例仍须正常退出后才会使用新入口版本。

整理前已fetch origin，main是开发分支祖先（0落后、29领先），可快进，无须强行合并；待整理提交后复核。没有发现本轮阻碍main基线准备的失败，兼容性限制不等于全平台发布认证。main实际合并/推送仍等待明确批准，不创建Release、不改仓库可见性。历史原始artifacts已按本次授权清理，下节及归档中的旧路径仅为当时记录，当前证据以本节为准。

## 2026-11-04：0.8.2 连续交互修订

用户在a821d46之后连续授权类型互转、时间标点、完成子任务折叠、可编辑显示快捷键、彩色emoji、临时置顶边缘把手、固定周区间、字号和月历增亮。仍在dev/p7-p8，不是正式Release。数据schema3/偏好schema2兼容，未使用私人数据、安装新依赖或改全局设置。

| 验证 | 结果 | 证据 |
|---|---|---|
| 数据/可靠性及新类型转换 | **343 PASS / 0 FAIL / 1 NOT VERIFIED** | artifacts/interaction-data-final2/checks.txt；未验仍为历史Samoa2011时区资料 |
| 最终控件/真实WPF Window/独立重启 | **392 PASS / 0 FAIL** | artifacts/p3-checks/run-3a6478769e314246ad40a81322d80f57 |
| 窗口/owner/托盘/缩放/恢复回归 | **374 PASS / 0 FAIL** | artifacts/p1-checks.txt；0.8.2，正常用户桌面会话 |
| 3分钟字体/语言/视图资源监测 | **4 PASS / 0 FAIL** | artifacts/quality-04e2165678ce43f38057925e5095cc36；182.31秒，空闲CPU0.82%单逻辑核心，私有内存增12.36MiB，句柄减少7 |
| 隔离安装/更新/卸载/保护 | **18 PASS / 0 FAIL** | artifacts/install-checks.txt，0.8.2候选包 |
| 开发/发布包/实际安装/开始菜单 | **9 PASS / 0 FAIL** | artifacts/entry-checks-428b358c5043458d80fdd2f13c09ce63 |
| 构建 | **PASS，0警告/0错误** | bin/InteractionFix；仅既有SDK、离线恢复 |

### 实际覆盖与图像证据

- 类型：普通/持续保留身份、关联、完成、子树和排序；完成后的冻结日；部分子树完成后转系列；完成历史逐记录保留；未来取消与Activity/Goal迁移；Undo/Redo和重新打开JSON。GUI包含根/普通子项的更改类型、禁止将系列子项直接打散、新系列有限次数及明确确认；旧日期转仅最新后选择实际顺延日，避免看似消失。只读存储保护仍执行。
- 时间：快速输入/完整编辑的中文冒号可见地变为英文，保留光标选区、标题内标点、无效输入；组合输入期间不改，提交后转换；高级新增等待期间的规范化不再导致快速草稿清除失败。
- 已完成子任务：父/未完成保留，完成组数量及展开顺序，进度不变；中栏、月历、今日折叠同步，历史上下文父节点也遵循过滤；全局偏好保存，父级临时覆盖不写业务数据。
- 快捷键：真实RegisterHotKey竞争/冲突保留旧绑定、竞争者退出后重新注册、通过WM_HOTKEY分发找回托盘隐藏窗口、禁用释放、偏好保存；只读偏好文件时保留编辑器/错误并释放新绑定。WM_HOTKEY用自有窗口消息测试，**不是物理键盘按下证据**。
- 彩色：Windows原生DWrite/D2D/WIC得到😀、😴、❤、肤色/ZWJ与家庭组合的真实RGB像素；渲染图已核对标题、说明、原生TextBox、Markdown预览中的色彩，深色输入主题保留。原Unicode/选择替换/Markdown复制不含对象替代符；字体预览与还原不累乘。长备注滚动后只为可见区域建立字形，原文本不变。图为interaction-color-emoji.png，**RenderTargetBitmap而非桌面像素截图**。
- 外观：贴边把手原生TOPMOST为真且用户偏好仍为假；完整/今日折叠恢复后原生TOPMOST清除，回到desktop owner；固定1/3/6/12周、周日起始不同、跨年、极端偏移与上下界；起止周/数量联动、非法行数保留草稿；135%字号时日期头与待办行高同步、月历文字增亮与分类原色分离。查看interaction-appearance-lower.png、interaction-large-font-calendar.png和880×520的interaction-small-large-font.png。最小窗口/大字号允许省略和+N，无重叠；多周请增大高度。

### 迭代失败与处理

1. 首次旧P9输出被现有进程占用，构建复制失败。未结束用户进程，改用独立InteractionFix输出；后续构建0警告/错误。
2. 初次默认执行会话有owner/焦点断言失败，不能算产品通过；改在正常用户桌面会话执行后通过。快速新增高级编辑清空有真实回归：等待期间冒号标准化改变原字符串，已改按标准化前缀比较，原断言复验通过（run-e89520bd7374401dae3a3bab1ace5baa保留）。
3. 原生字体适配初稿尝试覆盖TextBlock.OnRender，编译证实该方法sealed；现用附属DrawingVisual，编辑框保留原TextBox及非命中Adorner。原生绘图/数据测试初稿的构造参数、控件声明错误已修正，不把失败构建记为通过。
4. run-e15a0d1f64404877930d882106a0bbd6、run-6dcdbc83b5af42d9bb44f5069013b950偶发P6空编辑器在驱动填入前消失，随后依赖断言失败。增加实际可见等待、保存状态诊断（p6-before-editor.json）以及**仅测试初始化阶段**的HoldOpen；填入前释放，外部点击/IME原断言继续执行。后续多次整套通过。具体外部失活触发未被屏幕工具观察，不能断言唯一根因为COM或系统焦点；并非删除/跳过失败。

### NOT VERIFIED / 最少人工补充

computer-use重新按技能初始化，list_windows仍返回native pipe unavailable / os error2，未反复触发审批或自造屏幕自动化。未进行物理组合键、实际其他应用遮挡把手和悬停、真实IME候选窗；窗口状态/自有消息与控件图不冒充屏幕操作。Win10、混合DPI实机、Explorer实际重启、休眠及小时/隔夜仍未验；部分新emoji/旗帜受系统字体覆盖限制，保留原回退。历史偶发轻微缩放抖动限制不变。

最终安装后只补一组恢复交互：退出旧实例，从开始菜单启动候选；设置组合键后实际按一次找回，再检查把手在普通窗口上可见并能悬停展开。展开后按原偏好回桌面层，完整组件仍允许普通应用覆盖。不要求重复数据编辑/备份或整套已确认的Win+D/任务栏测试。

结论：上述已执行范围通过；暂不进行正式发布/合并main。代码bf6fc80后已发布构建0.8.2（artifacts/publish-8f35d260b24c4026aa84e5c0e8d1c059），隔离安装18/0后更新当前用户Programs/DesktopCalendar及开始菜单，保留旧实例/旧版本。开发/包/安装5个运行文件SHA256一致，实际安装版用隔离生命周期目录烟测9/0，不读私人planner数据、不新增启动项。仍需用户退出旧实例后从开始菜单启动，未创建正式Release、未合并main。



历史阶段记录见 [P1–P9验证归档](history/TESTING_P1_P9.md)，桌面路线调查见 [研究归档](history/DESKTOP_MODE_RESEARCH.md)。
