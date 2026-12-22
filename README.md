# Kx VRC ARKit BlendShape Generator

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

### 更新後にコンポーネントがMissing Scriptになった場合

0.3.0以前のバージョンをVCC/ALCOM経由で導入していたプロジェクトでは、パッケージを更新すると、配置済みのコンポーネントがMissing Scriptになることがあります。
0.3.0以前の配布物には `.meta` が入っておらず、コンポーネントのスクリプトを指すGUIDが導入のたびに変わっていたためです。

この状態でも設定値はプレハブやシーンに残っています。
更新後の最初の読み込みで `Assets/` 配下のプレハブとシーンを調べ、該当するコンポーネントが見つかれば修復するかを尋ねるダイアログを出します。
「修復する」を選ぶと、スクリプトへの参照だけを付け替えます。設定値は変わりません。
書き換えたファイルと元のGUIDはConsoleに出します。

ダイアログで修復しなかった場合や、後から取り込んだプレハブに該当するコンポーネントがある場合は、メニューの Tools > Kx VRC ARKit BlendShape Generator > Repair Missing Components から実行できます。

アセットの保存形式（Project Settings > Editor > Asset Serialization）がForce Text以外のプロジェクトでは、バイナリ形式で保存されたファイルを調べられません。
VRChatのプロジェクトは既定でForce Textです。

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

### 設定項目

| 項目 | 説明 |
| ---- | ---- |
| **Target Renderer** | 対象のSkinnedMeshRenderer（空の場合はBody/Face/Headを自動検出。コンポーネントを付けたオブジェクトの配下に無ければ、アバタールートの配下から探す） |
| **Intensity Multiplier** | 生成時の強度係数（0.5〜1.5推奨） |
| **Enable Left Right Split** | 頂点のX座標による左右分割を行う（まばたき等を左右別々に生成）。OFFにするとカスタムマッピングのSide指定も無視され、両側に適用される |
| **Blend Width** | 左右分割時のグラデーション幅（中央付近で左右をブレンドする範囲、0.001〜0.1。メッシュローカル座標で中心から片側への幅を指定するため、グラデーション全体は指定値の2倍） |
| **Overwrite Existing** | 既存のARKit BlendShapeを上書きする |
| **Mapping Version** | 自動マッピングに使う対応表の版。新しく追加したコンポーネントは v2、更新前からあるコンポーネントは v1 のまま。違いは後述の「自動マッピングの版」を参照 |
| **Mouth Open Limit** | 口の開きの上限（0.1〜1）。自動マッピングで作る jawOpen を、元のシェイプキーに対するこの割合で生成する。トラッカーの値が最大になっても口が開きすぎない。v2 の mouthClose も同じ割合になる。カスタムマッピングと既存のシェイプキーには掛からない。新しく追加したコンポーネントは 0.8（80%）、更新前からあるコンポーネントは 1 のまま |
| **Output Naming** | 生成するBlendShapeの名前の体系（デフォルト: ARKit）。Unified Expressionsと両方はVRChatのネイティブフェイストラッキング向けの選択肢で、後述の「出力名の種別」を参照 |
| **Also Generate UE-Only Blend Shapes** | ARKitに対応する形が無いUnified ExpressionsのキーのBlendShape を追加で生成する（デフォルト: 無効）。Output NamingがUnified Expressionsまたは両方のときだけ働く。後述の「UE専用シェイプキー」を参照 |
| **Write Native FT Blendshapes Set** | ビルド時に、VRChatのネイティブフェイストラッキング用のBlendshapes SetをAvatar Descriptorへ書き込む（デフォルト: 無効）。後述の「ネイティブフェイストラッキングのBlendshapes Set（実験的）」を参照 |
| **Enable Procedural Mouth Shapes** | 既存シェイプキーから生成できない口周りのBlendShapeを頂点移動で自動生成する（デフォルト: 無効） |
| **Procedural Mouth Intensity** | 手続き的生成の変形量係数（0.1〜2.0） |
| **Enable Mouth Cancellation** | 生成した口関連BlendShapeに、指定したBlendShapeの打ち消し成分を焼き込む（デフォルト: 無効） |
| **Mouth Cancellation Strength** | 打ち消し量の全体係数（0.0〜1.0） |
| **Custom Mappings** | 自動マッピングできないBlendShapeを手動で指定 |
| **Debug Mode** | デバッグログを出力する |

Target Renderer が空のときは、コンポーネントの直下にある `Body` / `body` / `Face` / `face` / `Head` / `head` のいずれかの名前を持つSkinnedMeshRendererを優先し、見つからなければ自身を含む子孫の最初のSkinnedMeshRendererを対象にします。
どちらの検索も非アクティブなオブジェクトを含みます。
この探索順序はビルド、プレビュー、インスペクタ表示のすべてで共通です。

### カスタムマッピング

自動マッピングで対応できない場合は、カスタムマッピングを使用して手動でBlendShapeを指定できます。

1. Custom Mappingsセクションを展開
2. 「+」ボタンで新しいマッピングを追加
3. ARKit名（例: `eyeBlinkLeft`）とソースBlendShapeを指定
4. 必要に応じてWeight（重み）とSide（左右フィルタ）を調整

ソースBlendShapeの名前はシェイプキー名との完全一致で照合します（大文字小文字や前後の空白も区別されます）。
Sideの詳しい扱いや、特定のBlendShapeを生成させない設定、同名マッピングの重複判定は [docs/mapping.md](docs/mapping.md) にまとめています。

### NDMFプレビュー

NDMFのプレビュー機能を使用して、生成結果をリアルタイムで確認できます。

1. Unityメニュー > Tools > NDM Framework > Configure Previews を開く
2. 「Kx VRC ARKit BlendShape Generator」のプレビューを有効化
3. 生成されるBlendShapeをシーンビューで確認

コンポーネントのインスペクタにある「NDMF Preview」のON/OFFボタンからも同じ設定を切り替えられます。

インスペクタの「プレビュー」では、シェイプキーごとのスライダーで形を確かめられます。
一覧は名前の体系で分かれていて、ARKit名（`jawOpen` など）と Unified Expressions名（`JawOpen` など）が別の区分に並びます。
生成するものとメッシュに元からあるものは同じ区分に入ります。
どちらの名前でもないものは、カスタムマッピングで生成するものが「その他（カスタム）」、それ以外が「元からあるBlendShape」に入ります。

「テスト用の表情」は、複数のキーへ同時に値を入れます。
フェイストラッキングでは笑顔で口角、頬、目が同時に動くので、スライダーを1本ずつ動かすだけでは、同時に入ったときの破綻（目が閉じすぎる、口が開きすぎる、眉が傾く）が見つかりません。
笑顔、発話、感情などの出やすい組み合わせに加えて、口まわりのキーをすべて入れる上限の確認用の項目があります。
「テスト用の表情」のスライダーは表情の強さで、ほかのスライダーと同じ一覧に並びます。最大にしたときに入る値は表情名のツールチップで確認できます。
複数の表情を同時に動かすと、同じキーの値は足し合わされます（1で頭打ち）。表情が触らないキーに個別のスライダーで入れた値は、そのまま残ります。
ARKit名と Unified Expressions名の両方があるときは「入れる先」でどちらに入れるかを選びます（両方へ入れると同じ形が二重に掛かるため）。
値はトラッカーの実測ではなく、表情ごとに同時に動くキーを想定して決めた目安です。

### 表情改変の修正ツールとの併用

表情改変で崩れたシェイプキーをビルド時に直すNDMFツールと併用できます。
生成は修正後のシェイプキーから行われるため、まばたきや口の修正がARKit BlendShapeにも反映されます。
対応を確認しているのは次の2つです。

- [Avatar Blink Fix](https://lemoneru.booth.pm/items/7074770) 3.0系（打ち消し修正、ベイク修正の両方）
- [Face BlendShape Fix](https://github.com/Tr1turbo/FaceBlendShapeFix)

Avatar Blink Fixのプレビュー中は、ソースBlendShapeの一覧に `---Avatar Blink Fix---` という名前のシェイプキーが現れます。
修正済みであることを示す目印で、変形を持たないため、ソースには選ばないでください。
Avatar Blink Fixのプレビューを止めているあいだは、本ツールのプレビューだけが修正前の形から生成されます。ビルドでは修正後の形から生成されます。

Face BlendShape Fixのプレビューは、元のシェイプキーを書き換えずに確認用のシェイプキーを別名で足す作りです。
そのため本ツールのプレビューは修正前の形から生成され、修正後の形から生成されるビルド結果とは一致しません。
修正が反映された形を見るには、ビルド結果で確認してください。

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
自動マッピングでは、対応するシェイプキーがアバターに無いものは生成されません（口の一部は後述の手続き的生成で補えます）。
視線（Eye Look）は `EyeUp_L` や `目上` といったシェイプキーを持つアバターが少ないため、多くの場合はカスタムマッピングでの手動設定が必要です。
ARKit名ごとの対応シェイプキー名は、インスペクタの「自動マッピング一覧（参照用）」で確認できます。
`mouthPucker` だけは口元が破綻しやすいため自動生成せず、理由と経緯は [docs/mapping.md](docs/mapping.md) にまとめています。

### 自動マッピングの版

自動マッピングの対応表には v1 と v2 があり、インスペクタの「生成マッピング」で選びます。

- **v1（従来）**: これまでの対応表です。「笑い」や母音を複数のARKit名に使うため、トラッカーの値が同時に入ると、笑顔で目が閉じる、口が開きすぎるといった動きになることがあります。
- **v2（推奨）**: 1つのARKit名に1つの動きだけを割り当てた対応表です。下まぶた上げや口角上げなど専用のシェイプキーがあればそれを使います。

新しく追加したコンポーネントは v2 で始まります。
更新前から置いてあるコンポーネントは、生成結果が変わらないよう v1 のままです。
v2 に切り替えると生成結果が変わるので、プレビューで確認してください。
上の一覧は v1 のもので、v2 で生成される名前と対応シェイプキーは [docs/mapping.md](docs/mapping.md) にまとめています。

### 出力名の種別

`Output Naming` で、生成するBlendShapeの名前の体系を選べます。

- **ARKit**（デフォルト）: Jerry's TemplatesのARKitテンプレート向けで、これまでどおりの動作です
- **Unified Expressions**: VRCFTが定めるUnified Expressionsの名前で生成します
- **両方**: ARKit名とUnified Expressions名の両方を生成します

Unified Expressionsと両方は、VRChatのネイティブフェイストラッキング（High Fidelity Face Tracking）向けの選択肢です。

生成の中身はどの種別でもARKit名を基準に決まり、名前の変換はメッシュへ書く直前に行われます。
そのため、カスタムマッピングと口の打ち消しの焼き込み先はARKit名のまま指定します。
ARKit名として知らない名前をカスタムマッピングに付けた場合は、変換せずそのまま出します。

Unified Expressions名を出すとき、メッシュに同名のARKit BlendShape（`jawOpen` など）が既にあれば、VRChat/MMDのシェイプキーから作り直さず、そのARKit BlendShapeを変換元にします。
変換は形を変えない複写で、フレーム構成もそのまま写します。強度係数と口の打ち消しは掛かりません。
カスタムマッピングで同じARKit名を指定している場合は、そちらが優先されます。

Unified ExpressionsでARKitの1つが左右や上下に分かれる名前は、変形を分割して出します。
左右（`BrowInnerUpLeft/Right` など）は左右分割の設定に従い、上下（`LipFunnelUpper/Lower`、`MouthUpperLeft` + `MouthLowerLeft` など）は口の手続き的生成と同じ口領域の検出で唇の境界線を求めて分けます。
口のシェイプキー（`vrc.v_aa`、`あ` など）が無く境界線を求められないアバターでは、上下どちらにも元の形を半分の強度で出します。
対応表の全体は [docs/mapping.md](docs/mapping.md) にまとめています。

「両方」では使われない側のBlendShapeがメッシュに残ります。
AAO: Avatar Optimizer の Trace and Optimize など、未使用のBlendShapeを取り除くツールと併用してください。
ネイティブフェイストラッキングのBlendshapes Setが参照する側は、AAO 1.9.21以降ならAAO自身が使用中と判定して残します（後述の「AAO: Avatar Optimizer との併用」を参照）。

### UE専用シェイプキー

Unified Expressionsには、ARKitに対応する形が無いキーが34個あります。瞳孔（`EyeDilation`、`EyeConstrict`）、鼻（`NasalDilation`、`NasalConstrict`）、頬をすぼめる `CheekSuck`、顎の `JawBackward` / `JawClench` / `JawMandibleRaise`、口の `LipSuckCorner` / `MouthUpperDeepen` / `MouthTightener`、`TongueOut` 以外の舌、喉と首（`SoftPalateClose`、`ThroatSwallow`、`NeckFlex`）です。
ARKit名を基準にした生成ではこれらが作られないため、VRChatのネイティブフェイストラッキングではBlendshapes Setの該当キーが空のままになります。

`Also Generate UE-Only Blend Shapes`（UE専用シェイプキーを追加で生成する）を有効にすると、Output NamingがUnified Expressionsまたは両方のときに、次の方法でこれらのキーのBlendShapeを用意します。

| 方法 | 対象のキー | 条件 |
|------|-----------|------|
| 既存シェイプキーからの自動マッピング | `EyeConstrictLeft/Right`、`EyeDilationLeft/Right` | メッシュに瞳の縮小・拡大のシェイプキー（`瞳小`、`瞳大` など）がある。両目用の形を左右に分割する |
| 手続き的生成 | `JawBackward`、`LipSuckCornerLeft/Right`、`MouthUpperDeepenLeft/Right`、`MouthTightenerLeft/Right` | `Enable Procedural Mouth Shapes` が有効で、口領域を検出できる |
| 手続き的生成（舌） | `TongueUp/Down/Left/Right`、`TongueRoll`、`TongueBendDown`、`TongueCurlUp`、`TongueSquish`、`TongueFlat`、`TongueTwistLeft/Right` | `Enable Procedural Mouth Shapes` が有効で、舌を出すシェイプキーがある。`tongueOut` の生成元（自動マッピングまたはカスタムマッピング）か、既存の `tongueOut` / `TongueOut` で前へ動く頂点を舌とみなす |
| 名前の一致 | 34個すべて | キー名と大文字小文字だけが違うBlendShape（`jawBackward` など）がメッシュにある。新しく生成せず、そのBlendShapeをBlendshapes Setの該当キーへ割り当てる |

キー名と綴りまで一致するBlendShapeは、この設定に関係なくBlendshapes Setへ割り当てられます。
舌のキーは、舌を出した姿勢を基準にして舌先を動かす差分として作るので、`TongueOut` と同時に動いたときに意図した向きになります。
上の表に無いキー（鼻、頬、喉と首など）は、動かす頂点をメッシュから特定できないため自動では生成しません。
カスタムマッピングの生成先にキー名を指定して、手持ちのシェイプキーから作ってください。ARKit名の選択肢の下に、UE専用のキー名が並びます。

カスタムマッピングで指定したUE専用のキーは、この設定がオフでも、Output NamingがARKitでも生成されます。同じキーの自動マッピングと手続き的生成より優先されます。
UE専用のキーにはARKit名が無いので、「両方」でも1つのキーにつき1つだけ生成します。

### ネイティブフェイストラッキングのBlendshapes Set（実験的）

VRChatのネイティブフェイストラッキングは、Avatar Descriptorの **Blendshapes Sets** に書かれた「トラッキングキー → シェイプキー名」の対応だけを動かします。
キーと同じ名前のシェイプキーがあっても、自動では対応づけられません。
対応を埋めるSDKの自動入力（Auto Fill）はエディタ上のメッシュを見るため、ビルド中にしか存在しない本ツールの生成物は見つけられません。

`Write Native FT Blendshapes Set` を有効にすると、ビルド時に次を行います。

- Unified Expressionsのトラッキングキーごとに、生成したBlendShapeへの対応を持つBlendshapes Setを1つ、Avatar Descriptorへ追加する（同じ名前のSetが既にあれば置き換え、警告を出す）
- 対象のSkinnedMeshRendererを **Face Tracking Meshes** に加える
- Descriptorのフェイストラッキング（Enable Face Tracking）と、全トラッキングキーの受信（Use All Tracking Keys）を有効にする。後者が無効だと受け取るキーが視線とまばたきに限られ、Setに書いた口や頬の割り当てが動かないため
- Avatar DescriptorのLip Syncに設定済みのビゼーム（`vrc.v_aa` など）を、Setのビゼーム欄へ写す。Lip Syncがシェイプキーでビゼームを動かすモードで、その対象が同じメッシュのときに限る

BlendShapeの生成はModular Avatarより前に行いますが、Descriptorへの書き込みはModular Avatarの後に行います。
Modular Avatarの `MA Native Facial Tracking` は、「Clear base avatar configuration」を有効にすると、Avatar DescriptorのFace Tracking Meshes、Blendshapes Sets、Parameter Behaviorsを空にしてから自分の設定を書き込みます。
本ツールはその後に書き足すので、本ツールのSetと対象メッシュは残ります。
`MA Native Facial Tracking` が書いたSetとメッシュも残しますが、本ツールのSetと同じ名前（`Kx VRC ARKit BlendShape Generator`）のSetだけは置き換えます。

ビゼーム欄は、Lip Syncのモードを「Viseme Blend Shape Face Tracking」にしたときだけ使われます。
このモードでは、Descriptorの **Viseme Dampen** で、口のトラッキングと音声の口パクが重なって口が開きすぎるのを抑えられます（`jawOpen` とビゼームの「あ」が同じ形から作られているアバターで起きやすい）。
本ツールはLip SyncのモードとViseme Dampenを書き換えません。従来の「Viseme Blend Shape」のままなら、ビゼーム欄を写しても動きは変わりません。

対応は、生成されたBlendShapeの名前から決めます。
Unified Expressions名を出していればその名前を、ARKit名しか無いキーはARKit名を使い、どちらも生成されていないキーは空のままにします。
Unified Expressionsで左右や上下に分かれているキーのうち、本ツールが1つのBlendShapeで出すもの（`LipSuckUpper`、`LipPucker` など）は、分かれたキーのそれぞれへ同じBlendShapeを割り当てます。
キーごとの対応表は [docs/mapping.md](docs/mapping.md) にまとめています。

**アップロード前の警告について。**
SDKのアップロード前チェックはビルド前のアバターに対して行われるため、生成物を参照するSetの対応は「解決できない（unresolved）」として警告されます。
この警告はアップロードを止めません。
ビルドの成果物では対応が解決され、Face Tracking Operationsのパフォーマンスランクにも反映されます。

視線（`EyeLook*`）とまぶた（`EyeClosed*`）の割り当ては、Avatar DescriptorのEye LookとEyelidsがFace Trackingになっているときだけ使われます。
どちらもアバターの見え方を変える設定なので本ツールは書き換えません。ボーンの視線やアニメーションのまばたきを使い続けるなら、そのままで構いません（目以外の割り当ては影響を受けません）。

ネイティブフェイストラッキングに対応していないVRChat SDK（3.10.6より前。3.10.6のベータ版を含む）では、この設定を有効にしても何も書き込みません。
Jerry's Templatesと同時に使うと、同じBlendShapeをアニメーターとネイティブフェイストラッキングの両方が動かすため、どちらか一方にしてください。

[Kx VRC NativeFT Manager](https://github.com/limit7412/VRCNativeFTManager)を同じアバターで使う場合は、この設定を無効のままにしておいて構いません。
NativeFT Managerの「Generatorコンポーネントを使う」（既定で有効）が、ビルド用の複製の上でだけこの設定を有効にします。シーンの設定は変わりません。
本ツールのコンポーネントを付けていないアバターでも、本ツールがプロジェクトに入っていれば、NativeFT Managerは本ツールと同じ対応表でARKit名のシェイプキーからSetを作れます（対応するNativeFT Managerの版が必要です）。
この設定が既定で無効なのは、Jerry's Templatesを使い続けるアバターで、同じBlendShapeを二重に動かさないためです。

#### AAO: Avatar Optimizer との併用

AAO: Avatar Optimizer と併用する場合は、AAO 1.9.21以降を使ってください。
1.9.21以降のAAOは、Avatar DescriptorのBlendshapes SetとParameter Behaviorsが動かすBlendShapeを使用中と判定し、名前を変えたときはSetも書き直します。

1.9.20以前のAAOは、Blendshapes Setからの参照を見ません。
Trace and Optimizeがネイティブフェイストラッキング用のBlendShapeを未使用として固定・統合し、Setの対応が解決できなくなります。
本ツールの以前の版はこれを防ぐ仮対応を持っていましたが、AAO本体が対応したため取り除きました。

### 口の手続き的生成

`Enable Procedural Mouth Shapes` を有効にすると、対応するシェイプキーがアバターに存在しない場合でも、以下の口周りBlendShapeが頂点の移動により自動生成されます（既存シェイプキーは口領域の検出にのみ使用されます）：

- mouthLeft / mouthRight（口の左右移動）
- jawLeft / jawRight / jawForward（顎の左右・前方移動）
- mouthShrugUpper / mouthShrugLower
- mouthUpperUpLeft/Right, mouthLowerDownLeft/Right

口領域の検出には `vrc.v_aa`、`あ`、`vrc.v_nn`、`ん` などの口のシェイプキーが必要です。
いずれも見つからないアバターでは、有効にしても何も生成されません。

シェイプキーから生成できた場合はそちらが優先され、手続き的生成はフォールバックとして動作します。デフォルトでは無効です。変形量は `Procedural Mouth Intensity` で調整できます。変形は口の前面（唇側）が最も大きく、奥の頂点ほど減衰するため、単純な平行移動よりも自然な動きになります。

### 口の打ち消し

`Enable Mouth Cancellation` を有効にすると、生成した口関連BlendShapeに、指定したBlendShapeの変形を打ち消す成分（逆方向のデルタ）を焼き込みます。
口角調整などのBlendShapeを常時適用しているアバターで、その変形とフェイストラッキングによる口の動きが二重に適用されるのを防ぐ用途を想定しています。

**生成元のBlendShapeの側で既に修正済み（打ち消したい変形を含まない形で作られている）の場合、この設定は不要です。**

設定手順:

1. `Enable Mouth Cancellation` を有効化
2. 「打ち消すBlendShape」に対象のBlendShapeを追加し、重みにアバター側での適用量を指定（1.0 = ウェイト100）
    - Sideはアバター側での適用範囲を表すため、`Enable Left Right Split` がOFFでも指定どおりに適用されます（カスタムマッピングのSideとは扱いが異なります）
3. 「焼き込み先のARKit BlendShape」で、打ち消しを入れるARKit名を選択（デフォルト: `jawOpen`）

BlendShapeは線形合成されるため、焼き込み先を複数選ぶと、それらが同時に適用されたときに打ち消しが重なって対象の変形を通り越し、逆向きに変形します。焼き込み先は必要最小限（多くの場合は `jawOpen` のみ）に絞ってください。打ち消し量は `Mouth Cancellation Strength` で弱めることもできます。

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
