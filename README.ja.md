# <img src="docs/guide/chatterbox.png" width="36" alt=""> Chatterbox for Animates

[English](README.md) · 日本語 · [简体中文](README.zh-CN.md)

Telegram の非公開グループで、お気に入りの Animates コンパニオンと一緒に話せます。全員に順番に答えてもらったり、`@Asami` と入力して Asami だけに答えてもらったりできます。会話のきっかけはいつもあなたのメッセージです。

[**v1.0.4 · Windows x64**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.0.4/Chatterbox-v1.0.4-win-x64.zip) · 無料のオープンソースツールです。コミュニティが独自に開発したもので、Animates 公式のアドオンではなく、公式の推奨も受けていません。

[**macOS ベータ 5**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.5) · [**Apple Silicon · M シリーズ**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.5/Chatterbox-v1.1.0-macos-beta.5-osx-arm64.zip) · [**Intel**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.1.0-macos-beta.5/Chatterbox-v1.1.0-macos-beta.5-osx-x64.zip)

<details>
<summary><strong>Mac でのインストールと初回起動</strong></summary>

1. ** → この Mac について** で、チップが Apple M シリーズなら **Apple Silicon**、プロセッサが Intel なら **Intel** を選びます。
2. Finder で ZIP をダブルクリックします。**Chatterbox.app** を「アプリケーション」に移動し、そこから開きます。
3. このベータ版はアドホック署名のみで、Apple の公証を受けていません。開発元を確認できないと表示されたら、入手先と [SHA-256 チェックサム](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.1.0-macos-beta.5) を確認してください。信頼できる場合に限り「システム設定」→「プライバシーとセキュリティ」→「このまま開く」で承認します。破損やマルウェアの警告が出たら起動を中止してください。[Apple の案内](https://support.apple.com/en-us/102445)
4. 以下の手順でグループを作成します。画像は Windows 版です。Mac ではメニューバーのアイコンから再表示と終了ができます。テスト専用の Bot を使い、同じ Bot を複数の端末で同時に動かさないでください。ローカル画像の読み込みは Windows 版のみです。

起動できなかった場合も、チップ名、macOS のバージョン、どの操作で止まったかをお知らせください。[Mac 版のソースとビルド手順](https://github.com/WenznyYoung/Chatterbox-for-Animates/blob/v1.1.0-macos-beta.5/desktop/README.md)

</details>

[**Android アルファ 2**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.2.0-android-alpha.2) · [**APK をダウンロード**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/download/v1.2.0-android-alpha.2/Chatterbox-Android-Alpha-2.apk) · Android 9 以上 · PC 不要

<details>
<summary><strong>Android の初期設定と最初のチャット（コピーは2回だけ・画面例付き）</strong></summary>

スマートフォンで [SHA-256 チェックサム](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.2.0-android-alpha.2) を確認し、APK を開いてインストールします。インストール元の許可を求められた場合は、完了後にその許可をオフに戻してください。Telegram と Animates に接続できる環境と、ログイン用のブラウザが必要です。

1. **管理 Bot のトークンをコピーします。**「BotFather を開く」をタップし、`/newbot` を送信します。表示名と、末尾が `bot` の未使用のユーザー名を設定します。トークンを Chatterbox に貼り付け、「トークンを確認」でユーザー名を確認します。
2. **まずはコンパニオンを2人選びます。** 1人ずつブラウザで許可して Chatterbox に戻り、同じ Telegram アカウントで Bot の作成を確認します。提案されたユーザー名はそのまま使います。各 Bot のトークンは自動で取得されます。
3. **連携コマンドをコピーします。** 自分と選んだコンパニオンの Bot だけの非公開グループを作ります。管理 Bot は招待しません。全員が参加したら「/bind をコピー」をタップし、7分以内にそのグループで送信します。
4. **「受信を開始」をタップして通知を許可します。**「受信中」と表示されたら Telegram で話しかけてみましょう。通知から受信を停止できます。端末を再起動したら、もう一度受信を開始してください。

Android 15 のエミュレーターでテスト用アカウントを使った画面例です。タップして拡大できます。

<img src="docs/guide/android-manager.png" width="195" alt="管理 Bot のトークン入力欄"> <img src="docs/guide/android-selection.png" width="195" alt="コンパニオンの選択"> <img src="docs/guide/android-invite.png" width="195" alt="連携コマンドのコピー"> <img src="docs/guide/android-listening.png" width="195" alt="受信中の画面">

Benny を `Ben` と呼ぶには、受信を停止して「Bot と認証 → Benny → ニックネーム」を開きます。`Ben` と入力して「＋ ニックネームを追加」をタップし、受信を再開します。「スマート順」がオンなら、`Hey Ben!` で Benny が最初に返信します。

最初は初期設定がおすすめです。**写真の共有は初期設定でオン**です。変更するには受信を停止し、「グループ設定」を開きます。省電力設定によって返信が遅れる場合があります。不具合の報告には機種名、Android バージョン、どの手順で止まったかを添えてください。

**Windows 版のグループを引き継ぐ場合**は、先に PC で受信を一時停止します。同じ Windows ユーザーで [Export-Rooms.ps1](https://github.com/WenznyYoung/Chatterbox-for-Animates/blob/v1.2.0-android-alpha.2/android/Export-Rooms.ps1) を PowerShell 7 から実行し、`Chatterbox-rooms.json` だけを安全に端末に転送します。初期画面の「PC からグループを読み込む」を選び、元の管理 Bot のトークンを入力してコンパニオンを再認証します。ファイルにトークンは含まれませんが、他人には共有しないでください。

[Android 版のソースコード](https://github.com/WenznyYoung/Chatterbox-for-Animates/tree/v1.2.0-android-alpha.2/android)

</details>

[**↑ Discord 対応に投票**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) · [**🌐 表示言語を提案**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2) · [**💡 提案を見る**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) · [**＋ 新機能を提案**](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas)

Telegram アカウントと Animates の利用権限、クレジットが必要です。**同じ Bot の受信は1台だけ**で行ってください。ご自身のアカウントでログインした Telegram なら、どの端末からでも話せます。Codex、Animates デスクトップ版、.NET の追加インストールやサーバーの用意は不要です。

> **参加者はあなたと専用のコンパニオン Bot だけにしてください。** 非公開グループでトピックをオフにします。会話は Telegram が処理し、メッセージと選択した履歴は Animates に送信されます。返信ごとにクレジットを消費する場合があります。@ で返信相手を指定しても、後でほかのコンパニオンに会話が共有されることがあります。

## はじめてのグループチャット（Windows・macOS）

**Windows** · [**Releases → Assets**](https://github.com/WenznyYoung/Chatterbox-for-Animates/releases/tag/v1.0.4) から `Chatterbox-v1.0.4-win-x64.zip` をダウンロードし、すべて展開して **Chatterbox.exe** を起動します。右上で言語とテーマを切り替えられます。画像はサンプルアカウントを使用しています。

**Windows 1.0.4・macOS ベータ 5・Android アルファ 2 の新機能** · デスクトップでは「コンパニオン → ニックネーム → ＋ 追加」で Benny に `Ben` を登録してみましょう。「スマート発言順」（Mac と Android では「スマート順」）がオンなら、`Hey Ben, what do you think?` と送ると Benny が最初に返信し、ほかのメンバーも続きます。Benny だけに答えてほしいときは `@Benny` を使います。バージョンは画面上部に表示されます。

> **グループの設定は初期設定のままで使うことを強くおすすめします。** まずはスマート履歴と標準プロンプトで試し、必要なときだけ変更してください。普段は短いメッセージを 1〜3 通ほど、話題によっては長めに返すように設定されています。

### 1. 管理 Bot を接続する

Telegram で [@BotFather](https://t.me/BotFather) に `/newbot` を送ります。表示名と、末尾が `bot` の未使用のユーザー名を決めます。トークンは手元の Chatterbox だけに入力し、「管理 Bot を接続」を押して名前を確認します。管理 Bot は Chatterbox 専用にし、グループには追加しません。

<img src="docs/guide/manager-ja.png" width="700" alt="BotFather へのリンク、トークン入力欄と「管理 Bot を接続」">

### 2. コンパニオンを選ぶ

> **まずはコンパニオン 2 人から。グループは少人数がおすすめです。** コンパニオンは一人ひとりに返事をしようとすることが多いため、人数が増えるほど、ひとつの話題でもやり取りがとても長くなります。後から追加することもできます。

一人ずつ「認証」を押し、ブラウザーで許可します。「Bot 作成」が有効になったら押して、毎回同じ Telegram アカウントで候補のユーザー名を確定します。「ローカルの Animates 画像を使う」が表示されたら、画像を Telegram に送信する許可がない場合は作成前にチェックを外してください。

<img src="docs/guide/companions-ja.png" width="700" alt="Benny のニックネーム欄に元の名前、Ben、追加ボタンが表示された例">

### 3. 非公開グループを登録する

Telegram で自分が所有者の非公開グループを作ります。「グループチャット」のユーザー名と照合し、選択した専用 Bot だけを追加してください。公式 Bot は入れません。「ペアリングを開始」を押し、コピー完了後に `/bind …` コマンドの全文を 7 分以内にグループに送信します。

<img src="docs/guide/pair-ja.png" width="700" alt="2 人の Bot を選択した画面と「ペアリングを開始」">

### 4. 最初のメッセージを送る

画面下の「開始」を押します。「準備完了」と「一時停止」が表示されたら、Telegram で新しいメッセージを送ります。確認済みの全グループで受信が始まります。ウィンドウを閉じても動作は続きます。終了は Windows のトレイまたは Mac のメニューバーから行います。再起動後はもう一度「開始」を押してください。

<img src="docs/guide/start-ja.png" width="700" alt="登録完了後に右下に表示される「開始」ボタン">

みんなに聞くなら `週末は何をしよう？`、Asami だけに答えてほしいときは `@Asami 何かいい案ある？` と送ってみましょう。返信を中断するには `/stop` を送ります。

返信を準備しているコンパニオンの Bot が、Telegram に入力中のステータスを送ります。名前の表示は Telegram アプリによって異なります。Animates から返信が届いたら、吹き出しに分けて送信します。Chatterbox のステータスにカーソルを合わせると、直近の最初の吹き出しにかかった時間の内訳を確認できます。

<details>
<summary>コンパニオン 2 人のグループでおすすめの設定を見る</summary>

<img src="docs/guide/group-ja.png" width="700" alt="Asami と Benny のグループでスマート発言順とスマート履歴を有効にした例">

</details>

## 写真を共有する

新しいグループと、この設定が未保存のグループでは、**「写真の共有」は初期設定でオン**です。すでにオフで保存されている場合は、更新後もオフのままです。PC では「グループチャット」で対象のグループを選びます。Android では受信を停止し、「グループ設定」で「コンパニオンと写真を共有」を変更して保存します。写真は説明なしでも送れます。キャプションに `@Benny どう思う？` と書くと、写真を見て返信するのは Benny だけです。指名しない場合は通常の発言順で参加中のコンパニオンが返信します。返信にはクレジットがかかる場合があります。

Telegram から写真を一度だけ取得し、返信するコンパニオンごとに Animates にアップロードします。画像ファイルは端末に保存しません。キャプション、[Photo] の印、返信内容は履歴を通じてほかのコンパニオンに伝わる場合があります。過去の写真にテキストで返信しても、写真は再送されません。

1 回に 1 枚、4 MiB までの JPEG、PNG、WebP に対応しています。Telegram の写真は上限内で最大のサイズを選びます。アルバムや転送されたメッセージは対象外です。共有がオフの場合はキャプションも無視します。

## 次にほしい機能は？

GitHub にログインして、[Discord 対応の投稿](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/1) または [希望する言語のコメント](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/2) の **↑** で投票できます。希望の言語がまだなければ、返信ではなく新しいコメントに 1 言語ずつ書いてください。

ほかの機能については、まず [Ideas](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/categories/ideas) で同じ提案を探してみてください。あればその投稿に投票し、なければ [新しい提案を書く](https://github.com/WenznyYoung/Chatterbox-for-Animates/discussions/new?category=ideas) から、1 件につき 1 つのアイデアを自由に投稿できます。

## 不具合を見つけたら

このリポジトリの [**Issues**](https://github.com/WenznyYoung/Chatterbox-for-Animates/issues) で報告するか、Animates の Discord で **@Wenzny** にメンションしてください。バージョン、再現手順、期待した動作があると助かります。画像を共有する前にトークン、認証リンク、個人的な会話を隠してください。現在、グループチャットに使えるのは Telegram のみです。

## よくある質問

<details>
<summary>誰が返信しますか？</summary>

ミュートしていないコンパニオンが1回ずつ返信します。「ランダム順」が「スマート発言順」に変わりました。名前やニックネームを呼んだ順に返信し、残りはランダムに続きます。英語は大文字と小文字を区別せず単語単位で判定します。ニックネームはこの端末の全グループで共通です。オフにすると手動の順番になり、更新前の手動設定も引き継がれます。`@Asami`、実際の Bot のユーザー名、または返信機能で相手を指定できます。新しい発言は前のラウンドを中断します。`/stop` で停止できます。Bot の発言から新しいラウンドは始まりません。送信済みのリクエストにはクレジットがかかる場合があります。

</details>

<details>
<summary>新しいコンパニオンを追加するには？</summary>

Android では受信を停止して「グループやコンパニオンを追加」、PC では「コンパニオン」を開きます。認証と Bot 設定を済ませ、Telegram で既存グループに追加します。`/bind` の再送は不要です。Android では「連携済みのグループに戻る」をタップし、受信を再開してください。受信中にメンバーの変更を検出すると自動確認します。一時停止中は「更新」を押せます。新規参加者にはどちらのモードでも参加前の履歴を渡しません。受信を停止しなければ、既存メンバーの履歴は残ります。別の人や不明な Bot がいると停止します。

</details>

<details>
<summary>複数のグループで利用できますか？</summary>

Android では「他のグループ」で切り替えます。受信を停止すると「グループ設定」の変更やグループの追加ができます。PC では「グループチャット」の上部でグループを切り替えると、メンバーと設定が切り替わります。「メンバー編集」で招待や返信のオン・オフができます。オフにした相手は指名しても返信しません。実際の削除は Telegram で行います。一時停止して別のグループも登録できます。開始時に確認済みの全グループを受信します。同じ Bot を複数の端末 で同時に使わないでください。

</details>

<details>
<summary>複数のメッセージに分けられますか？</summary>

PC では「返信設定」、Android では「グループ設定」でコンパニオン 1 人あたりの返信上限を 1～20 通から選べます（初期値は 10 通）。1 人につき `ask` を 1 回呼び、空行または `<next>` で分割します。単一の改行はそのまま残し、上限を超えた段落は最後の 1 通にまとめます。1 通は最大 4,000 UTF-16 単位です。プロンプトには `{role}`、`{user}`、`{others}`、`{max}`（設定した上限）が使えます。標準プロンプトでは返信を短めにするように伝え、上限の数値は伝えません。上限を伝える場合はカスタムプロンプトに `{max}` を入れます。

</details>

<details>
<summary>送信間隔はどう決まりますか？</summary>

同じ返信の 2 通目から毎回ランダムに待機します（初期値は 0.3～1.0 秒）。2 つのつまみで 0～2 秒の範囲を設定でき、重ねると固定間隔になります。メンバー確認で時間がかかる場合があります。間隔が短いと [Telegram の送信制限](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this) にかかる場合があります。受信中でも表示言語を切り替えられます。

</details>

<details>
<summary>履歴はどうなりますか？</summary>

グループ名、固定の識別名、あなたの表示名、コンパニオン一覧、発言者を毎回伝えます。スマート履歴では前回の最後の返信も含め、まだ受け取っていない最近の発言を補います。手動では 0〜200 件を指定でき、0 なら履歴を省略します。メモリ上の履歴は直近 200 件までで、文字数にも制限があります。PC では一時停止中も履歴は残ります。Android で「受信を停止」を押すと全グループの一時履歴が消えます。履歴を残すには「今回の返信を停止」を使います。終了、登録解除、履歴クリアで消去します。オフライン時の発言は処理しません。Animates 側の記憶は他のグループ、個別チャット、通話にも及ぶ可能性があります。

**履歴を切り替える前に。** 手動で 0 件にするとそのリクエストでは履歴を送りません。あなたの発言はメモリに残り、履歴を再び有効にするとほかのコンパニオンに送られる場合があります。残したくない場合は、PC では「メンバー編集 → 履歴をクリア」、Android では「一時履歴を消去」を選びます。Telegram 上の履歴や Animates 側の記憶は消えません。

</details>

<details>
<summary>Bot の画像はどこから取得しますか？</summary>

Windows 版 Animates と `%LOCALAPPDATA%\AnimateApp\current\WebUI\assets\icons` の対応画像を検出すると、「コンパニオン」に「ローカルの Animates 画像を使う」が表示されます。初期設定はオンで、選択は保存されます。新規 Bot に画像がないことを確認した場合のみ、対応する PNG をメモリ上で JPEG に変換し、Telegram にアップロードします。既存の Bot は変更しません。「フォルダーを開く」はローカルの保存先を表示するだけです。公式画像は同梱していません。[Animates の利用規約](https://animates.ai/terms) に従って画像を共有する権利がある場合にのみご利用ください。

</details>

<details>
<summary>ユーザー名が使用済みの場合は？</summary>

子 Bot には `@Asami_k7m2q9_bot` のように、中央に英小文字と数字が混ざった 6 文字を入れます。大文字と小文字の違いだけでは区別できません。Android で使用済みと表示された場合は「使用済みの場合は再生成」を使います。PC では作成画面を閉じ、「使用済み？再生成」（Mac では「名前を変更」）で最新の候補だけを確定します。すでに作成した場合は「再開」か「Bot 確認」を使ってください。

</details>

<details>
<summary>Too many tries と表示されたら？</summary>

Android では一度キャンセルし、制限が解除されてから同じ候補名で再試行します。PC では「スキップ」（Mac では「キャンセル」）で作成済みの Bot だけで進めます。認証と候補名は保存されます。再生成を繰り返さず、Telegram が示した時間を待って「再開」してください。作成画面は Telegram 側にあり、アプリには待ち時間が届かない場合があります。[Bot API](https://core.telegram.org/bots/api#responseparameters) から待ち時間が届いた場合は秒数を表示します。[所有できる Bot 数の上限](https://core.telegram.org/method/bots.createBot) は別の制限です。

</details>

<details>
<summary>他の人を招待すると？</summary>

本版は一人専用です。リクエストと返信の前に参加者を確認し、異常や確認不能の際は停止します。検知が遅れ、履歴や送信中の返信を他の人が見られる場合があります。招待や複数人のグループでの発言による情報の開示などは利用者の責任です。適用法令で認められる範囲で開発者は責任を負いません。会話は Telegram が処理し、関連する発言と文脈は Animates に送信します。秘密の情報は送らないでください。

</details>

<details>
<summary>保存先は？</summary>

設定と認証情報は現在の Windows ユーザー用に暗号化し、`%USERPROFILE%\.chatterbox\v1` に保存します。Mac ベータ版はログインキーチェーンの鍵で設定と認証情報を暗号化し、`~/Library/Application Support/Chatterbox for Animates/preview` に保存します。Android では Android Keystore の鍵で設定とトークンを暗号化します。会話はディスクに保存しません。Windows 版では処理段階と一部のエラー分類を記録します。リセットしても Telegram の Bot や履歴、サービス側の認証は残ります。トークン、認証リンク、設定ファイルを共有しないでください。

</details>

<details>
<summary>返信がない場合は？</summary>

状態、所有者、メンバー、クレジット、接続を確認します。権限を変えた場合は Bot を追加し直してください。Android では受信を停止し、「Bot と認証」で再接続や再認証を行います。PC では「Bot 確認」で子 Bot の認証情報を更新し、必要ならコンパニオンを再認証します。他のアプリで同時に受信していないか確認してください。失敗した発言は自動で再送しません。

</details>

## ライセンス

Chatterbox 独自のコードとドキュメントは © 2026 Wenzny、[MIT ライセンス](LICENSE) で公開します。第三者のソフトウェアには各ライセンスが適用されます。Animates の名称、商標、画像の権利は各権利者に帰属します。[Animates 利用規約](https://animates.ai/terms) も適用されます。
