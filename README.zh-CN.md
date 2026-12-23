# <img src="docs/guide/chatterbox.png" width="36" alt=""> Chatterbox for Animates

[English](README.md) · [日本語](README.ja.md) · 简体中文

把喜欢的 Animates 角色放进同一个 Telegram 私人群。发一句话让大家轮流接话，也可以回复某个 Bot 或输入 `@Asami`，只让 Asami 回答。每轮对话都由你发起。

[**v1.0.3 · Windows x64**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.0.3/Chatterbox-v1.0.3-win-x64.zip) · 免费开源的社区工具，由社区独立开发，非 Animates 官方插件，也未获官方背书。

[**macOS 测试版 4**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.4) · [**Apple Silicon · M 系列**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.4/Chatterbox-v1.1.0-macos-beta.4-osx-arm64.zip) · [**Intel**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.4/Chatterbox-v1.1.0-macos-beta.4-osx-x64.zip)

<details>
<summary><strong>Mac 安装和首次打开指南</strong></summary>

1. 打开「 → 关于本机」。芯片为 Apple M 系列就选 **Apple Silicon**，处理器为 Intel 就选 **Intel**。
2. 在「访达」中双击 ZIP 解压，把 **Chatterbox.app** 拖到「应用程序」，从那里打开。
3. 这个社区测试版使用临时签名，尚未经过 Apple 公证。若系统提示无法验证开发者，请先核对来源和 [SHA-256 校验值](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.4)。仅在确认可信后，进入「系统设置 → 隐私与安全性 → 仍要打开」并确认。若系统提示文件损坏或发现恶意软件，请停止安装。[Apple 指南](https://support.apple.com/en-us/102445)
4. 按下方「第一次群聊」继续。截图来自 Windows 版。Mac 版通过菜单栏图标重新显示或退出。建议使用专门的测试 Bot，同一个 Bot 只运行一个客户端。本地头像导入仅限 Windows。

即使没能启动，也欢迎反馈芯片型号、macOS 版本和卡在哪一步。[Mac 源码与构建说明](https://github.com/WenznyYoung/Chatterbox-for-Animates/blob/v1.1.0-macos-beta.4/desktop/README.md)

</details>

[**↑ 为 Discord 投票**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) · [**🌐 提名界面语言**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2) · [**💡 浏览已有建议**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) · [**＋ 提出新功能**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas)

你需要 Telegram 账号、自己的 Animates 访问权限和额度。聊天时请保持电脑上的 Chatterbox 运行。使用发布包无需安装 Codex、Animates 桌面端或 .NET，也不用自建服务器。

> **群里只能有你和自己的角色 Bot。** 请使用关闭话题模式的私人群。Telegram 处理群消息，Chatterbox 会将消息和选定的上下文发给 Animates。每位角色回复都可能消耗额度。@ 只决定谁回复，其他角色之后也可能看到这段对话。

## 第一次群聊

**Windows** · 在 [**Releases → Assets**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.0.3) 下载 `Chatterbox-v1.0.3-win-x64.zip`，完整解压后打开 **Chatterbox.exe**。右上角可以切换语言和日夜模式。下图均使用模拟账号。

> **强烈推荐群聊保留默认配置，只在需要时调整。** 先试试随机回复顺序、智能历史和默认提示词。默认提示词鼓励角色用 1～3 条短消息接话，遇到值得展开的话题也可以多说几句。

### 1. 连接管理 Bot

在 Telegram 向 [@BotFather](https://t.me/BotFather) 发送 `/newbot`。取一个显示名，再选一个未被占用且以 `bot` 结尾的用户名。只在本机 Chatterbox 中填写 Token，点「连接管理 Bot」，核对名称后确认。这个 Bot 专门用来管理角色 Bot，留在群外即可。

<img src="docs/guide/manager-zh.png" width="700" alt="BotFather 入口、Token 输入框和连接管理 Bot 按钮">

### 2. 选择角色

> **建议先选两位，尽量别把太多角色放进同一个群。** 角色常常想给每个人都回上一句。群里人一多，你只问一句，大家轮流接话就可能聊上很长一轮。想邀请新角色，随时可以再加。

逐个点「授权」，在浏览器批准后，「创建 Bot」就会亮起。点击后，始终使用同一个 Telegram 账号确认预填的用户名。如果出现「使用本地 Animates 头像」，请先确认有权把图片上传到 Telegram，否则在创建前取消勾选。

<img src="docs/guide/companions-zh.png" width="700" alt="Asami 等待授权，Benny 已授权并可创建 Bot">

### 3. 绑定私人群

在 Telegram 新建由你担任群主的私人群。对照「群聊」页的完整用户名，只邀请选中的角色 Bot，别拉入官方 Bot。成员到齐后，点「复制指令并等待配对」，等提示复制成功，再于 7 分钟内把完整的 `/bind …` 指令发到群里。

<img src="docs/guide/pair-zh.png" width="700" alt="勾选两位角色、核对用户名，然后复制指令并等待配对">

### 4. 发出第一条群消息

点击底栏的「开始聊天」。看到「就绪」且右下角显示「暂停」后，再去 Telegram 群里发新消息。所有通过核验的群都会开始监听。关闭窗口后程序继续运行，从 Windows 托盘或 Mac 菜单栏图标可以退出。重启后要再次点「开始聊天」。

<img src="docs/guide/start-zh.png" width="700" alt="群组核验通过后，点击右下角的开始聊天按钮">

试试在群里发 `周末我们去哪里玩？`，让大家一起出主意。想只让 Asami 回答，就发 `@Asami 你想去哪儿？`。发送 `/stop` 可以中断本轮回复。

轮到谁回复，就由谁的 Bot 向 Telegram 发送「正在输入」状态。是否显示名字取决于 Telegram 客户端。Chatterbox 收到 Animates 的完整回复后再分段发送。把鼠标悬停在 Chatterbox 底部状态上，可以查看最近一轮首条气泡的耗时明细。

<details>
<summary>查看两位角色一起聊天时的推荐设置</summary>

<img src="docs/guide/group-zh.png" width="700" alt="周末计划群中有 Asami 和 Benny，随机回复顺序和智能历史都已开启">

</details>

## 分享图片

新建群和未保存过这项设置的旧群**默认开启「分享图片」**。升级会保留已保存的开关状态，原来存为关闭的群仍会关闭。要调整时，在「群聊」页选择对应的群即可。可以直接发一张图，也可以配上说明。在图片说明里写 `@Benny 你觉得怎么样？`，就只把图片发给 Benny。没有点名时，按原有顺序让参与本轮的角色看图回复。回复可能消耗额度。

Chatterbox 只从 Telegram 下载一次图片，再为每个实际发言的角色分别上传至 Animates。程序不在本地保存图片文件。历史里可以包含图片说明、[Photo] 标记和回复，其他角色之后可能看到这些文字。用文字回复旧图片不会重新上传原图。

一次发一张。支持不超过 4 MiB 的 JPEG、PNG、WebP 文件。按 Telegram 照片发送时，自动选择大小限制内分辨率最高的版本。暂不处理相册或转发消息。关闭分享后，图片和附带说明都会被忽略。

## 你希望接下来做什么？

登录 GitHub 后，点 [Discord 主帖](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) 或 [语言提名评论](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2) 上的 **↑** 就能投票。没看到你想要的语言？直接发一条一级评论，每条提名一种语言。

有其他想法，先到 [Ideas](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) 找找有没有人提过。有的话给原帖投票，没有就 [用自己的话写下新需求](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas)。每帖只提一个功能，让大家可以分别投票。

## 遇到 Bug？

欢迎在本仓库的 [**Issues**](https://github.com/WenznyYoung/Chatterbox-for-Animates/issues) 提交问题，或在 Animates 的 Discord 群里 **@Wenzny**。请附上版本号、复现步骤和你期待的结果。分享截图前请遮住 Token、授权链接和私人聊天内容。目前群聊功能仅支持 Telegram。

## 常见问题与排查

<details>
<summary>怎样控制谁回复？</summary>

默认随机，每个角色一轮一次。关闭随机后点击角色名可前移。发 `@Asami`、真实 Bot 用户名或引用回复，可指定角色。每条新的本人消息都会中断上一轮。发送 `/stop` 停止本轮。Bot 不能触发新一轮。已发起的请求可能仍会扣除额度。

</details>

<details>
<summary>已有群怎么加新角色？</summary>

在「角色」完成授权和 Bot 配置，直接把这个 Bot 拉入原来的 Telegram 群。无需重新 `/bind`。监听时收到成员变化会自动核验，暂停时可点「刷新」。新加入的角色在智能和手动模式下都不会收到加入前的本地历史，老成员保留原有上下文。其他真人或未知 Bot 仍会触发暂停。

</details>

<details>
<summary>多个群怎么用？</summary>

在「群聊」顶部切群，成员名单、称呼、发言顺序和提示词随群切换。点「编辑成员」可邀请新角色或关闭某个角色的发言开关。关闭后它在本群不再回复，包括被点名时。若要真正移出 Bot，请在 Telegram 中操作。暂停后可绑定另一个群。启动时监听所有通过核验的群。同一批 Bot 不要在两台电脑同时运行。

</details>

<details>
<summary>怎么让角色分段说话？</summary>

展开本群的「回复设置」，调整每位角色每轮的气泡上限（1～20 条，默认 10 条）。每位回复的角色只调用一次 `ask`。空行或 `<next>` 分隔气泡，单次换行保留。超出的段落合并到最后一条，每条最多 4,000 个 UTF-16 单位。自定义提示词支持 `{role}`、`{user}`、`{others}` 和 `{max}`（当前上限）。默认提示词鼓励简短回复，不会把上限数字告诉角色。需要传入上限时，可以在自定义提示词中加入 `{max}`。

</details>

<details>
<summary>气泡间隔怎么算？</summary>

同一角色从第二条起，每条随机等待 0.3～1.0 秒。拖动两个滑块在 0～2 秒内调整，重合就是固定间隔。发送前还要核验群成员，实际间隔可能更长。间隔太短可能触发 [Telegram 限流](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this)。监听期间也可以切换界面语言。

</details>

<details>
<summary>能看到多少历史？</summary>

每次都带上群名、固定群标识、你的称呼、角色名单和当前发言者。Smart 补发该角色没收到的最近消息，包括上一轮最后的回复。手动模式可设 0–200，0 不带历史段落。历史仅在内存保留最近 200 条，还受提示词长度限制。暂停再启动仍保留上下文。退出程序、解绑或点「清空上下文」后清除，不补发离线消息。Animates 的服务端记忆可能跨群、私聊或通话。

**切换历史模式前请注意。** 手动设为 0 条时，当次请求不附带历史。你的发言仍可能保存在内存里，重新开启历史后可能发给其他角色。若不想保留，请先点「编辑成员 → 清空上下文」。此操作不清除 Telegram 记录或 Animates 的服务端记忆。

</details>

<details>
<summary>Bot 头像从哪里来？</summary>

检测到 Windows 版 Animates 和 `%LOCALAPPDATA%\AnimateApp\current\WebUI\assets\icons` 中的对应 PNG 后，「角色」页会显示「使用本地 Animates 头像」，默认勾选并记住选择。仅在创建新 Bot 且确认没有头像时，程序才会将对应图片在内存中转成 JPEG 并上传到 Telegram 作为 Bot 头像。已有 Bot 保持原样。「打开头像目录」只打开本地文件夹。安装包不含官方图片。请在有权按 [Animates 条款](https://animates.ai/terms) 分享图片时使用此选项。

</details>

<details>
<summary>子 Bot 重名怎么办？</summary>

系统会推荐类似 `@Asami_k7m2q9_bot` 的用户名，中间为六位随机小写字母与数字。只改大小写仍算重名。Telegram 若提示已占用，关闭创建页面，点「重名？换一个」再确认最新候选。若已经创建过，先点「继续创建」或「检查 Bot」，避免重复创建。

</details>

<details>
<summary>出现 Too many tries？</summary>

点「先跳过」（Mac 版点「取消」），用已经创建的角色继续。授权和待创建的用户名会保留。等 Telegram 提示的时间过后，再点「继续创建」。不要反复换名。创建页面由 Telegram 控制，程序可能收不到倒计时。若 [Bot API](https://core.telegram.org/bots/api#responseparameters) 返回了等待秒数，程序会显示。另有一种[账号持有 Bot 数量达到上限](https://core.telegram.org/method/bots.createBot)的情况，单靠等待可能不会解决。

</details>

<details>
<summary>如果我拉了其他真人？</summary>

本版只支持你一人的私人群。程序在请求和发出回复前核验人数及成员，发现异常或不能核实会暂停该群。检测可能延迟，其他人可能看到过往记录或已在发送的消息。邀请他人或在多人群中发言造成的披露和其他后果由使用者自行承担，在适用法律允许的范围内维护者不承担责任。群聊由 Telegram 处理，相关消息和上下文会发给 Animates，请勿发送敏感信息。

</details>

<details>
<summary>数据在哪里？</summary>

Windows 按当前用户加密保存配置与授权，目录为 `%USERPROFILE%\.chatterbox\v1`。Mac 测试版通过登录钥匙串管理密钥，将配置和授权加密保存在 `~/Library/Application Support/Chatterbox for Animates/preview`。程序不把聊天记录写入磁盘，Windows 版会记录阶段和部分错误类别。本机重置不会删除 Telegram 的 Bot、聊天记录或撤销服务器端授权。不要分享 Token、授权链接或配置文件。

</details>

<details>
<summary>没有回复？</summary>

检查窗口状态、群主和成员。调整群权限后可移除再添加角色 Bot。点「检查 Bot」刷新子 Bot 凭证，授权过期则重新授权。检查额度和网络，关闭其他实例。程序不会自动重试失败的角色请求或发言。

</details>

## 许可

Chatterbox 的原创代码和文档由 Wenzny 于 2026 年按 [MIT 许可证](LICENSE) 开放。第三方软件保留各自的许可。Animates 相关名称、商标及图片归各自权利人所有。使用时仍需遵守 [Animates 使用条款](https://animates.ai/terms)。
