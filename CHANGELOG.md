# Changelog

## 1.9.2

- 首页自定义分组标题显示条目数量，点击可折叠或展开，重启后恢复状态。
- 搜索支持服务、账号及分组名称的组合关键词；搜索、类型筛选和收藏/私密视图会显示匹配的折叠分组成员。
- 从托盘或再次启动程序唤回首页时，自动聚焦搜索框。

Collapse or expand named groups from their headings, with counts and locally
saved state. Search by group, service or account keywords; filtered views show
matching cards. Restoring the existing window focuses its search box.

## 1.9.1

- TXT 卡片新增「打开」入口，选中卡片也可按 F2 打开。单击卡片可一键复制全文。
- 长文本编辑器支持 Ctrl+F 查找正文，Enter 或 F3 跳到下一处匹配。

Open TXT entries directly from their cards or with F2. Press Ctrl+F to search
inside a note and Enter or F3 to find the next match.

## 1.9.0

- 「添加条目」新增纯文本 TXT。编辑窗口可拉大或最大化，支持多行、缩进和 Ctrl+S 保存。
- 首页点一下 TXT 卡片即可复制全文。文本条目可筛选、收藏、分组、配色或设为私密。
- 每条正文支持最多约 26 万字符。保存和复制保留换行及首尾空格。
- 含纯文本的加密数据可用 1.9.0 或更新版本打开。保存前检查加密文件大小，避免覆盖为无法读取的文件。

Add resizable plain-text entries with multiline editing and full-content copy.
Text entries work with the same grouping, colors, favorites and private unlocking
as other entries. Version 1.9.0 opens existing vaults and adds support for encrypted
vaults and backups containing text.

## 1.8.0

- 拖动卡片右上角的六点把手，可调整顺序或把条目移到另一组。
- 卡片菜单新增「分组和颜色」，支持自定义分组名称和每张卡片的颜色。
- 排列、分组和颜色保存在本机，重启后恢复。锁定中的私密条目也可以整理。

Drag a card by its six-dot handle to reorder or move it to another group. Use
**Group and color** in the card menu to organize entries. Layout preferences are
stored locally for the current Windows user.

## 1.7.0

- 搜索支持同时输入服务名和账号中的关键词，也能匹配大小写、重音和全角差异。
- 首页可筛选验证码或密码，搜索会在当前筛选范围内匹配。
- 搜索只有一条结果时按 Enter 即可复制。有多个结果时先用 ↑↓ 选中卡片，再按 Enter。按 Esc 可清空搜索。
- 私密结果通过同一个解锁流程复制。输入法选词时的按键留给输入法处理。

Home search accepts multiple keywords across service and account names. Filter
the results by type, select a card with the arrow keys, and press Enter to copy.
Enter in the search box copies a single match. Private entries still require
unlocking.

## 1.6.0

- 再次双击程序会直接唤回已有窗口，包括托盘和最小化状态；首次提醒也能唤回。
- 托盘新增“快速复制收藏”：普通条目直接复制，私密条目先解锁；最多显示 12 个快捷入口，并提供全部收藏入口。
- 托盘复制后短暂显示“已复制”提示；始终按当前时间生成验证码。
- 窗口隐藏或最小化时停止卡片刷新，显示时每秒更新并立即校准验证码。
- 唤回窗口时保留正在编辑的对话框；托盘菜单重新检查条目状态，防止使用已删除、取消收藏或已锁定的旧条目。
- 所有界面语言覆盖新增操作，账户名称保持原文。
- 发布流程从项目读取版本号，并使用上一份已发布安装包验证覆盖升级。
- 保留一键复制、剪贴板不自动清空、五种语言和跟随系统的主题设置。

Reopening the executable restores the existing window. Favorite entries can be
copied from the tray; private entries still require unlocking. Card refreshes stop
while hidden. Regression tests include cross-process activation and upgrading
from a previously published installer before release publication.

## 1.5.0

- Publish AuthLocal for Windows as an MIT-licensed project.
- Fix copied passwords disappearing when the app is minimized or closed to tray.
- Remove all automatic clipboard erasure, including timeouts, locks and exit.
- Add Light / Dark / System appearance; System is the default and follows live changes.
- Add Simplified Chinese, Traditional Chinese, English, French and Japanese; language is adjustable.
- Require acknowledgement of the first-launch warning: do not store important passwords.
- Add a per-user Windows installer with a stable application ID, version and uninstall registration.
- Keep existing LocalAuth portable data and encrypted backup compatibility.
- Keep the compact unified home, one-click copy, private entries and tray operation.

The clipboard defect was reproduced against 1.3.0: `123@1` was copied correctly,
but minimizing the window cleared it before paste. It was not a symbol restriction.
