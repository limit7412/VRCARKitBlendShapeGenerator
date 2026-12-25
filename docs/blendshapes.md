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

### 瞳孔のシェイプキー

瞳を縮小・拡大するシェイプキーには2種類あります。
`瞳小` と `瞳大` は、虹彩ごと拡大縮小します。27体のアバターを調べたところ、この名前を持つアバターのすべてでそうでした。
`eye_pupil_small` や `pupil_big` は、黒目（瞳孔）だけを拡大縮小します。27体のうち18体が、この種類のシェイプキーを持っていました。

人の瞳孔は虹彩の中で大きさが変わるので、見た目が近いのは黒目だけを動かすほうです。
虹彩ごと縮めると白目の面積が増え、顔全体が写る距離でも表情が変わって見えます。黒目だけなら虹彩の輪郭が残るので、目の印象は変わりません。

`Use Pupil-Only Shape Keys If Present`（黒目のシェイプキーがあれば使う）がオンなら、黒目のシェイプキーを先に探します。探す名前は次のとおりで、左から順に最初に見つかったものを使います。

| 生成先 | 探す名前 |
|---|---|
| `EyeConstrict` | `eye_pupil_small`、`pupil_small`、`doukou_small`、`eye_pupil_size_small`、`EYEO_A_SMALL`、`EYEO_CENTER_SMALL`、`pupul_small`、`Pupil_Small`、`PupilSmall` |
| `EyeDilation` | `eye_pupil_big`、`pupil_big`、`doukou_big`、`eye_pupil_size_big`、`EYEO_A_LARGE`、`EYEO_CENTER_LARGE`、`pupil_large`、`Pupil_Big`、`PupilBig` |

どれも無いアバターでは、`瞳小` と `瞳大` から作ります。瞳孔がテクスチャに描かれているアバターや、虹彩と一体のメッシュになっているアバターがこれに当たります。

探した結果は、`Constrict Shape Key`（縮小のシェイプキー）と `Dilation Shape Key`（拡大のシェイプキー）の欄に出ます。黒目のシェイプキーが見つかれば「自動: eye_pupil_small」のように名前が、見つからず `瞳小` などを使うときは「自動: 黒目のキーなし（瞳小 を使用）」が表示されます。
名前が一覧に無いアバターでは、この2つの欄で指定します。指定したシェイプキーは一覧より先に使われます。
名前に pupil を含んでいても、虹彩ごと動かすシェイプキーや、猫目のように縦長にするシェイプキーがあります。プレビューの「瞳孔縮小」「瞳孔拡大」で形を確かめてください。

この設定は既定でオンです。更新前からあるコンポーネントも、瞳孔の設定を保存していなければオンになり、瞳孔のキーの生成結果が変わります。これまでの形に戻すには、オフにして保存してください。

### 瞳孔の強さ

瞳の縮小・拡大のシェイプキーは、アバターの作者が見た目で決めた最大の形です。
自動マッピングがこの形をそのまま `EyeConstrict` と `EyeDilation` にすると、トラッカーの値が最大のときに、瞳が元のシェイプキーと同じところまで動きます。
フェイストラッキングで動かすと、この動きが大きすぎるように見えることがあります。

強さの設定は、元にするシェイプキーの種類ごとに分かれています。同じ割合でも、虹彩ごと動く場合と黒目だけが動く場合とで、見た目の変化の大きさが違うからです。

| 設定 | 掛かる対象 | デフォルト |
|---|---|---|
| `Pupil-Only Constrict Intensity` / `Pupil-Only Dilation Intensity` | 黒目のシェイプキーから作るとき | 0.5 |
| `Pupil Constrict Intensity` / `Pupil Dilation Intensity` | 虹彩ごと動かすシェイプキー（`瞳小`、`瞳大`）から作るとき | 0.3 |

値は元のシェイプキーに対する割合で、0.5なら半分の変形量で生成します。`Intensity Multiplier` とは掛け合わせになります。
0.3は、瞳の大きさがわずかにしか変わらないアバターの見え方に合わせた値です。`瞳小` が虹彩を0.45倍にするアバターでは、0.3で0.84倍になり、顔全体が写る距離では平常とほぼ同じに見えます。
黒目のシェイプキーの動き幅は、アバターによって大きく違います。調べたアバターでは、縮小が0.06倍から0.59倍、拡大が1.3倍から3.1倍でした。この幅をそのまま使うと黒目が点になったり虹彩からはみ出したりするので、既定では半分の0.5にしています。それでもはみ出すアバターでは、黒目の拡大の強さをさらに下げてください。
0にすると変形の無いBlendShapeを生成し、キーは残したまま動きだけを止めます。

掛かるのは自動マッピングで作る4つのキーだけです。
カスタムマッピングで `EyeConstrictLeft` などを生成先にしたものは利用者が重みを決めた形なので、強さを掛けません。メッシュに元からあるBlendShapeも変更しません。

値はプレビューの「テスト用の表情」にある「瞳孔縮小」「瞳孔拡大」「明るい場所」「暗い場所」で確かめながら決められます（[使い方](usage.md)を参照）。
