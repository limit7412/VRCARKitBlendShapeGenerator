# Kx VRC ARKit BlendShape Generator

日本語 | [English](README.en.md)

顔トラ機材を投入するのにBlendShapeが無いアバターをどうにかするために既存表情からARKit用BlendShapeを生成するやつをClaude Codeに作らせました
あくまで自分用の簡易的なもので100%生成したコードなのでメンテは期待しないでください

以下生成した説明文

VRChat/MMDのBlendShapeからARKit用BlendShapeを自動生成するNDMFプラグインです。
Jerry's Templatesと組み合わせて使用することで、フェイストラッキング非対応アバターを簡単に対応させることができます。

## 必要要件

- Unity 2022.3.6f1以降
- [NDMF](https://ndmf.nadena.dev/) 1.5.0以降（プレビュー機構がNDMF 1.5.0で追加されたため、1.4系ではコンパイルできません）
- VRChat SDK (Avatars)

## インストール

### VCC/ALCOM経由（推奨）

1. [VPMリポジトリ](https://limit7412.github.io/vcc-vpm/)をVCC/ALCOMに追加
2. プロジェクトに「Kx VRC ARKit BlendShape Generator」を追加

### 手動インストール

1. Releasesからzipファイルをダウンロード
2. VCCのプロジェクト管理画面で「Add Package」→「Add from Archive」を選択
3. ダウンロードしたzipファイルを選択

### booth版（unitypackage）

Releasesの `VRCARKitBlendShapeGenerator_<バージョン>.zip` に、unitypackageが1つ入っています。
展開してUnityへドラッグすると `Assets/AtelierKairox/VRCARKitBlendShapeGenerator/` へ取り込まれます。

**VPM版と同時に入れないでください。**
どちらもアセンブリ名が同じため、1つのプロジェクトへ両方を入れるとコンパイルが通りません。

更新は下の「更新の確認」の通知から行えます。
手で入れ直す場合の手順は [docs/update-check.md](docs/update-check.md) にまとめています。

### 更新の確認

新しいバージョンが出ているかを、エディタの読み込み時に自動で[Releases](https://github.com/limit7412/VRCARKitBlendShapeGenerator/releases/latest)へ問い合わせます。
エディタから外部へ通信しますが、送るのはリリース情報の取得要求だけで、1日1回までです。
通信を望まない場合は Preferences > ARKit BlendShape Generator から止められ、止めれば問い合わせを行わず更新の通知も出ません。

知らせるのは安定版が出たときだけです。

`Packages/` 配下（VCC/ALCOM経由）の場合は、新しいバージョンが出ていることをインスペクタで知らせるだけにとどめ、更新はVCC/ALCOMで行います。
`Assets/` 配下（unitypackageから導入）の場合は、通知のダイアログか、インスペクタの先頭に出る「更新する」ボタンからそのまま更新できます。

更新の仕組みと注意点（取り込み前の控え、フォルダを移動している場合の制限など）は [docs/update-check.md](docs/update-check.md) にまとめています。

## 使用方法

### 基本的な使い方

1. ヒエラルキーでアバターを右クリックし、**Kx VRC ARKit BlendShape Generator** > **Kx ARKit BlendShape Generator** を選ぶ
2. [Jerry's Templates (MA版)](https://github.com/Adjerry91/VRCFaceTracking-Templates) をアバターに追加
3. アップロード時に自動的にARKit BlendShapeが生成されます

1では、右クリックしたオブジェクトの子に、コンポーネントを付けたオブジェクトが作られます。
作ったオブジェクトはアバターの中であれば好きな場所へ移せます。
アバターにすでにコンポーネントがある場合は新しく作らず、既存のコンポーネントを選択します。

コンポーネントは、アバター内の既存のオブジェクトへ直接付けることもできます。
対象のオブジェクトを選び、Inspector > Add Component > **KxVRCARKitBlendShapeGenerator** > **Kx VRC ARKit BlendShape Generator** を追加してください。
付ける先はアバタールートでも、顔メッシュを持つオブジェクトでも、それ以外のオブジェクトでも構いません。
同一アバター内で使われるコンポーネントは1つだけです。
複数あるときは警告を表示し、ビルドではアバタールートに付いたもの（無ければヒエラルキーで最初に見つかるもの）だけを処理します。自動では削除しないので、不要なものを削除してください。

アバタールートに直接付けたコンポーネントは、設定を保ったまま専用のオブジェクトへ移せます。
ヒエラルキーでアバターを右クリックし、**Kx VRC ARKit BlendShape Generator** > **Move Generator from Avatar Root to Separate Object** を選んでください。
Inspectorでコンポーネントの歯車メニューから **Move to Separate Object** を選んでも同じです。
アバタールートの子に `Kx ARKit BlendShape Generator` オブジェクトができ、コンポーネントはそちらへ移ります。
移動はUndo 1回で元に戻せます。

設定項目、カスタムマッピング、プレビューの使い方は [docs/usage.md](docs/usage.md) にまとめています。

## 対応BlendShape

以下のARKit BlendShapeを自動生成します：

- **目**: eyeBlinkLeft/Right, eyeSquintLeft/Right, eyeWideLeft/Right
- **視線**: eyeLookUpLeft/Right, eyeLookDownLeft/Right, eyeLookInLeft/Right, eyeLookOutLeft/Right
- **眉**: browDownLeft/Right, browInnerUp, browOuterUpLeft/Right
- **口**: jawOpen, jawLeft/Right/Forward, mouthFunnel, mouthSmileLeft/Right, mouthFrownLeft/Right, mouthLeft/Right, mouthUpperUpLeft/Right, mouthLowerDownLeft/Right, mouthStretchLeft/Right, mouthClose, mouthShrugUpper/Lower, mouthPress
- **頬**: cheekPuff, cheekSquintLeft/Right
- **鼻**: noseSneerLeft/Right
- **舌**: tongueOut

VRChat/MMDの標準的なBlendShape名（vrc.blink, まばたき, あ, い, う等）から自動的にマッピングされます。
自動マッピングでは、対応するシェイプキーがアバターに無いものは生成されません（口の一部は[手続き的生成](docs/mouth.md)で補えます）。
視線（Eye Look）は `EyeUp_L` や `目上` といったシェイプキーを持つアバターが少ないため、多くの場合はカスタムマッピングでの手動設定が必要です。
ARKit名ごとの対応シェイプキー名は、インスペクタの「自動マッピング一覧（参照用）」で確認できます。
`mouthPucker` だけは口元が破綻しやすいため自動生成せず、理由と経緯は [docs/mapping.md](docs/mapping.md) にまとめています。

## ドキュメント

使い方の詳細は `docs/` にまとめています。

- [使い方の詳細](docs/usage.md)：設定項目、カスタムマッピング、NDMFプレビュー、表情改変の修正ツールとの併用
- [生成するBlendShapeの名前と版](docs/blendshapes.md)：自動マッピングの版、出力名の種別、UE専用シェイプキー
- [ネイティブフェイストラッキングのBlendshapes Set（実験的）](docs/native-face-tracking.md)：Avatar Descriptorへの書き込み、AAO: Avatar Optimizer との併用
- [口の手続き的生成と打ち消し](docs/mouth.md)：シェイプキーが無い口周りの生成、常時適用しているBlendShapeの打ち消し
- [マッピングの詳細](docs/mapping.md)：カスタムマッピングの照合、v2 の対応表、Unified Expressions名への対応表
- [更新の確認と入れ直し](docs/update-check.md)：更新の仕組みと、手で入れ直す手順
- [トラブルシューティング](docs/troubleshooting.md)：更新後にコンポーネントがMissing Scriptになった場合

## 開発

開発者向けの情報は `docs/` にまとめています。

- [コードリーディングガイド](docs/code-reading.md)：コード全体の構造と読み始めの入口
- [開発環境とテストの実行](docs/development.md)：テストの置き場所と手元での実行手順
- [配布パッケージ](docs/packaging.md)：リリースzipの構成とGUIDを固定している理由
- [CIでのテスト実行](docs/ci.md)：PRごとのテストと検証、Unityライセンスの設定

## ライセンス

MIT License

## 作者

kairox ([@limit7412](https://github.com/limit7412))
