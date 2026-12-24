# 生成するBlendShapeの名前と版

日本語 | [English](blendshapes.en.md)

生成するBlendShapeの一覧は[README](../README.md#対応blendshape)にあります。
ここでは、自動マッピングの版と、生成する名前の体系をまとめます。

## 自動マッピングの版

自動マッピングの対応表には v1 と v2 があり、インスペクタの「生成マッピング」で選びます。

- **v1（従来）**: これまでの対応表です。「笑い」や母音を複数のARKit名に使うため、トラッカーの値が同時に入ると、笑顔で目が閉じる、口が開きすぎるといった動きになることがあります。
- **v2（推奨）**: 1つのARKit名に1つの動きだけを割り当てた対応表です。下まぶた上げや口角上げなど専用のシェイプキーがあればそれを使います。

新しく追加したコンポーネントは v2 で始まります。
更新前から置いてあるコンポーネントは、生成結果が変わらないよう v1 のままです。
v2 に切り替えると生成結果が変わるので、プレビューで確認してください。
[READMEの一覧](../README.md#対応blendshape)は v1 のもので、v2 で生成される名前と対応シェイプキーは [mapping.md](mapping.md) にまとめています。

## 出力名の種別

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
対応表の全体は [mapping.md](mapping.md) にまとめています。

「両方」では使われない側のBlendShapeがメッシュに残ります。
AAO: Avatar Optimizer の Trace and Optimize など、未使用のBlendShapeを取り除くツールと併用してください。
ネイティブフェイストラッキングのBlendshapes Setが参照する側は、AAO 1.9.21以降ならAAO自身が使用中と判定して残します（[AAO: Avatar Optimizer との併用](native-face-tracking.md#aao-avatar-optimizer-との併用)を参照）。

## UE専用シェイプキー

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

### 瞳孔の強さ

瞳の縮小・拡大のシェイプキーは、アバターの作者が見た目で決めた最大の形です。
自動マッピングはこの形をそのまま `EyeConstrict` と `EyeDilation` にするので、トラッカーの値が最大になると、瞳孔が元のシェイプキーと同じところまで動きます。
フェイストラッキングで動かすと、この動きが大きすぎるように見えることがあります。

`Pupil Constrict Intensity`（瞳孔の縮小の強さ）と `Pupil Dilation Intensity`（瞳孔の拡大の強さ）は、この2方向の動きを別々に弱めます。
値は元のシェイプキーに対する割合で、0.5なら半分の変形量で生成します。`Intensity Multiplier` とは掛け合わせになります。
デフォルトは縮小が1、拡大が0.7です。この値は、3体のアバターをUnityで描画して、シェイプキーが最大のときの瞳の大きさを測って決めました。
拡大は、基準にした2体がどちらも平常の1.10倍で、残る1体が1.15倍でした。0.7は、1.15倍のアバターを1.10倍に揃える割合です。
縮小は3体で0.15倍、0.45倍、0.68倍とばらつき、揃える先を決められなかったので弱めていません。縮小が大きすぎるアバターでは、値を下げてください。
0にすると変形の無いBlendShapeを生成し、キーは残したまま動きだけを止めます。

掛かるのは自動マッピングで作る4つのキーだけです。
カスタムマッピングで `EyeConstrictLeft` などを生成先にしたものは利用者が重みを決めた形なので、強さを掛けません。メッシュに元からあるBlendShapeも変更しません。

値はプレビューの「テスト用の表情」にある「瞳孔縮小」「瞳孔拡大」「明るい場所」「暗い場所」で確かめながら決められます（[使い方](usage.md)を参照）。
