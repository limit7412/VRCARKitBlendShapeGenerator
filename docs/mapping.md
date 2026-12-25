# マッピングの詳細

日本語 | [English](mapping.en.md)

READMEと[使い方の詳細](usage.md)から一歩踏み込んだ、マッピングの挙動をまとめる。
前半でカスタムマッピングの照合と適用のしくみを、後半で自動マッピングの補足を扱う。

## カスタムマッピングの照合と適用

ソースBlendShapeの名前はシェイプキー名との完全一致で照合する（大文字小文字や前後の空白も区別される）。
Sideは適用する頂点の範囲を表し、「左のみ」はアバターから見て左半分（メッシュローカル座標のX < 0）、「右のみ」は右半分（X > 0）に適用される。

`Enable Left Right Split` は生成全体で頂点のX座標による左右分割を行うかどうかのスイッチである。
OFFのときはカスタムマッピングのSideも無視され、ソースが両側に適用される。
無視されていることが分かるよう、OFFのあいだSideのドロップダウンは非活性で表示される（設定値そのものは保持され、ONに戻すとまた効く）。

## 生成させたくないBlendShapeの止め方

生成させたくないBlendShapeがある場合は、マッピングの有効チェックを外す。
外して止まるのはこのカスタム定義だけで、そのARKit名が自動マッピングで対応できる場合は引き続き自動マッピングで生成される。
自動マッピングや手続き的生成にも生成させたくないときは、マッピングを有効にしたままソースのシェイプキー名を未指定にする（ソースを1件以上持つ有効な定義のARKit名は、生成の成否にかかわらず自動マッピングと手続き的生成の対象から外れる）。

Weightはソースごとの変形に掛ける係数のため、0を指定しても無効化にはならない。
そのソースの変形が乗らないBlendShapeが生成される（`Overwrite Existing` 有効時は同名の既存シェイプキーがその生成結果に置き換えられる）。

## 重複の判定

同じARKit名の有効なマッピングが複数あると重複と判定され、生成全体が中止される。
無効なマッピングは重複の対象外なので、定義を差し替えるあいだ、元の定義を無効にしたまま取り置きできる。

## 対応シェイプキー名の一覧

インスペクタの「自動マッピング一覧（参照用）」に、ARKit名ごとの対応シェイプキー名が表示される。
この一覧はマッピング定義から生成しているため、定義を変更すれば表示も追随する。

## 自動マッピングの版（v1 と v2）

対応表は `Mapping Version`（インスペクタの「生成マッピング」）で切り替える。
フィールドの初期値は v1 で、コンポーネントを追加したとき（`Reset`）だけ v2 を入れる。
こうしておくと、このフィールドを持たない既存のプレハブやシーンは v1 として読み込まれ、更新しても生成結果が変わらない。

### v1 で起きていたこと

v1 は1つのシェイプキーを複数のARKit名に使う。
「笑い」は `eyeSquint` と `cheekSquint` の両方に、「い」は `mouthUpperUp` と `mouthStretch` の両方に、「あ」は `jawOpen` と `mouthLowerDown` の両方に入る。
トラッカーはこれらの値を同時に出すので、変形が足し合わされる。
7体のアバターで測ると、満面の笑みで目が 0.83〜0.97（1.0 でまばたきと同じ）まで閉じ、口まわりのキーをすべて最大にすると口の開きが「あ」の 1.9〜2.8 倍になった。
`browInnerUp` には「困る」を使うが、「困る」は眉の外側を下げるアバターが多く、笑顔に重なると八の字に傾く。
`mouthClose` は「ん」から作るため、`jawOpen` と同時に入っても口が閉じない。

### v2 の対応

v2 は1つのARKit名に1つの動きだけを割り当てる。定義は `Editor/Domain/ARKitMappingTableV2.cs` にある。

| ARKit名 | 元にするシェイプキー | 重み |
|---|---|---|
| eyeBlinkLeft / Right | vrc.blink、まばたき、blink | 1.0 |
| eyeSquintLeft / Right | lower_eyelid_up、eye_under_up、underlid_up、eye_cheek_up（無ければ「笑い」を 0.3） | 1.0 |
| eyeWideLeft / Right | びっくり、見開き、驚き | 1.0 |
| browDownLeft / Right | 怒り、真面目 | 1.0 |
| browInnerUp | にこり、eyebrow_smile、eyebrow_happy、brow_happy、brow_joy、eyebrow_joy | 0.7 |
| browOuterUpLeft / Right | 上、eyebrow_up、brow_up | 1.0 |
| jawOpen | vrc.v_aa、あ | 1.0 |
| mouthClose | 実際に使われる jawOpen の逆向き（カスタムマッピングや既存の jawOpen にも従う） | -1.0 |
| mouthFunnel | vrc.v_ou、う | 0.6 |
| mouthPucker | mouth_narrow | 1.0 |
| mouthSmileLeft / Right | 口角上げ、mouth_corner_up、mouth_smile | 1.0 |
| mouthFrownLeft / Right | 口角下げ、mouth_corner_down | 1.0 |
| mouthStretchLeft / Right | 口角広げ、口横広げ、mouth_wide | 1.0 |
| mouthUpperUpLeft / Right | vrc.v_ih、い | 0.75 |
| mouthLowerDownLeft / Right | vrc.v_aa、あ | 0.45 |
| cheekSquintLeft / Right | face_cheek_up、cheek_up | 1.0 |
| cheekPuff | cheek_puku、face_cheek_puku、cheek_inflate、face_cheek_inflate、option_pout | 1.0 |
| tongueOut | mouth_tongue、tongue_front、tongue_out、ぺろっ | 1.0 |

このほか、視線と、ARKit名に近い名前のシェイプキー（`Smile_L`、`BrowInnerUp`、`JawForward`、`MouthPress` など）は v1 の定義をそのまま引き継ぎ、v2 の規則より先に試す。

v1 にあって v2 に無いものは次のとおり。該当するシェイプキーを持たないアバターでは生成されなくなる。

- `noseSneerLeft / Right`（v1 は「怒り」から生成）
- `mouthShrugUpper / Lower`（v1 は「え」「お」から生成。v2 では口の手続き的生成をONにすると生成される）
- `mouthSmile` の「にやり」「∧」「にっこり」、`mouthFrown` の「への字」「悲しみ」、`cheekPuff` の「ぷく」「膨らみ」、`tongueOut` の「べー」「舌」

唇の上下（`mouthUpperUp`、`mouthLowerDown`）だけは母音を弱めて残している。
母音を外して手続き的生成に任せる案と、母音から「あ」の成分を引いた残りを使う案も撮り比べたが、どちらも動きが小さく、発話で口が開かなかった。
残したぶん、口まわりのキーをすべて最大にしたときの開きは「あ」の 2.0〜2.4 倍になる。
すべてのキーが同時に最大になる入力はまず無いので、すべて半分の入力で 1.02〜1.18 倍に収まることを基準にした。

`mouthPucker` は v2 では `mouth_narrow` から生成する。
後述の「自動生成しない理由」は「う」から作る場合の話で、口をすぼめる専用のシェイプキーには当てはまらない。

### v2 の照合

v1 は名前の完全一致で探すが、v2 は次のように探す。
対象は対応表の候補名だけで、カスタムマッピングの照合は v2 でも完全一致のまま変わらない。

- 大文字小文字と、区切りに使われる `.` `_` `-` 空白を無視する。
- 末尾の `1` を除いた名前でも探す（`mouth_tongue1` を `mouth_tongue` として拾う）。
- 左右のあるARKit名は、まず左右別のシェイプキーの対を探す。接尾辞は `L` / `R` と `Left` / `Right` に対応し、連番の前後どちらに付いていてもよい（`mouth_smile_L`、`mouth_smile1_L`、`mouth_smile_L1`）。
- 対が見つかったら、シェイプキーが動かす頂点の重心を比べる。名前と実際の側が逆なら入れ替える。
- 対が無ければ、両側用のシェイプキーを頂点のX座標で左右に分ける。
- `browOuterUp` だけは順序が逆で、両側用の「上」を先に使う。左右別の眉上げが「上」の 1.3〜2 倍の大きさで作られているアバターがあり、対を優先すると眉が上がりすぎるため。

## Unified Expressions名への対応表

`Output Naming` をUnified Expressionsか両方にすると、ARKit名で計画した生成物を次の対応で出力する。
対応表の実体は `Editor/Domain/OutputBlendShapeNameTable.cs` にある。

表にない名前は、先頭を大文字にするだけで対応する（`jawOpen` → `JawOpen`、`eyeWideLeft` → `EyeWideLeft` など）。
ARKit名として知らない名前（カスタムマッピングで自由に付けた名前）は変換しない。

| ARKit名 | Unified Expressions名 | 分け方 |
|---|---|---|
| eyeBlinkLeft / Right | EyeClosedLeft / Right | 名前のみ |
| mouthClose | MouthClosed | 名前のみ |
| mouthShrugUpper / Lower | MouthRaiserUpper / Lower | 名前のみ |
| mouthRollUpper / Lower | LipSuckUpper / Lower | 名前のみ |
| mouthPucker | LipPucker | 名前のみ |
| browInnerUp | BrowInnerUpLeft + BrowInnerUpRight | 左右分割 |
| cheekPuff | CheekPuffLeft + CheekPuffRight | 左右分割 |
| mouthPress | MouthPressLeft + MouthPressRight | 左右分割 |
| mouthFunnel | LipFunnelUpper + LipFunnelLower | 上下分割 |
| mouthLeft | MouthUpperLeft + MouthLowerLeft | 上下分割 |
| mouthRight | MouthUpperRight + MouthLowerRight | 上下分割 |

`browDownLeft/Right` と `mouthSmileLeft/Right` は、Unified Expressionsでは複数の基底キー（BrowLowerer + BrowPinch、MouthCornerPull + MouthCornerSlant）に分かれているが、同名の統合キー `BrowDownLeft/Right`、`MouthSmileLeft/Right` が定義されているため、先頭の大文字化だけで対応する。
基底キーに分けるには形の情報が足りず、同じ形を両方に出すと同時に動いたときに二重になる。

左右分割は左右分割の設定（`Enable Left Right Split`）に従い、OFFのときは両側に元の形を出す。
上下分割は口の手続き的生成と同じ口領域の検出で唇の境界線を求め、境界線より上を上側、下を下側に分ける。
境界付近はブレンド帯で滑らかに遷移し、上側と下側を足すと元の形に戻る。
口のシェイプキーが無く境界線を求められないメッシュでは、上下どちらにも元の形を半分の強度で出す。

## ネイティブフェイストラッキングのBlendshapes Setの対応表

`Write Native FT Blendshapes Set` を有効にすると、ビルド時にAvatar Descriptorへ書き込むBlendshapes Setの割り当てを、生成後のメッシュにあるシェイプキー名から決める。
対応表の実体は `Editor/Domain/FaceTrackingBlendshapesSetTable.cs` にあり、Descriptorへの書き込みは `Editor/Infra/FaceTrackingDescriptorWriter.cs` が行う。

VRChatのネイティブフェイストラッキングは、Unified Expressionsの基底キー102個を受け取る。
Setはキーごとにシェイプキー名を1つ持ち、空欄のキーは何もしない。
キーと同名のシェイプキーを実行時に自動で結び付ける挙動は無い。
SDKのエディタにある自動入力（Auto Fill）はキー名の完全一致を最優先し、次に候補名を大文字小文字を無視して探す。
本ツールの対応表は、その候補のうち本ツールの出力名に当たるものだけを持ち、同じ優先順位で選ぶ。
本ツールが書くSetでは候補を完全一致で探す。候補は本ツールの出力名そのものだからである。

同じ対応表は `FaceTrackingSetMapping`（`Editor/Handler/FaceTrackingSetMapping.cs`）から他のパッケージへ公開している。
Kx VRC NativeFT Managerが、本ツールのコンポーネントを付けていないアバターで、元からあるARKit名のシェイプキーからSetを作るときに使う。
この入口では、どの候補も完全一致しなかったキーに限り、候補を大文字小文字を無視して探し直す（`EyeBlinkLeft` なども拾う）。
本ツールが生成していないシェイプキーは、ARKitの綴りどおりとは限らないためである。

既存のARKit名のシェイプキーをUnified Expressions名へ変換する処理も、`UnifiedExpressionsConversion`（`Editor/Handler/UnifiedExpressionsConversion.cs`）から公開している。
Kx VRC NativeFT Managerが、本ツールのコンポーネントを付けていないアバターで「ARKitをUEに変換」を有効にしたとき、ビルド用の複製のメッシュに対して呼ぶ。
変換は出力名をUnified Expressionsにしたときの既存シェイプキーの変換と同じで、左右・上下の分割も同じ規則で行う。
VRChat/MMDのシェイプキーからの自動マッピング、カスタムマッピング、口の手続き的生成、打ち消しは使わない。
元のシェイプキーは名前を変えずに残し、UE名のシェイプキーを書き足す。同名のUE名が既にあれば上書きしない。
ARKit名の照合は完全一致で、`EyeBlinkLeft` のように綴りの違うシェイプキーは変換しない（Setの対応表では拾われる）。

ARKitに対応する形が無いキーのシェイプキーを書き足す処理は、同じ型の `GenerateUnifiedExpressionsOnlyShapes` から公開している。
Kx VRC NativeFT Managerが、本ツールのコンポーネントを付けていないアバターでUE専用シェイプキーの追加生成を有効にしたとき、上の変換に続けて呼ぶ。
行うのは下の「ARKitに対応する形が無いキー」の自動マッピングと手続き的生成で、ARKit名からの変換とARKit名の手続き的生成は含まない。
コンポーネントの設定が無いので、手続き的生成は強度1.0で必ず行う。同名のシェイプキーが既にあれば上書きせず、大文字小文字だけが違う名前で既にあるキーも生成しない。

キーごとの候補は、キー名そのもの、本ツールのUnified Expressions名、ARKit名の順である。
大半のキーは「キー名 = 本ツールのUnified Expressions名」で、その次がARKit名（`JawOpen` → `jawOpen` など）になる。
次の表は、キー名と本ツールの出力名が異なるものだけを挙げる。

| トラッキングキー | 候補（優先順） | 備考 |
|---|---|---|
| EyeClosedLeft / Right | eyeBlinkLeft / Right | 名前の違い |
| BrowPinchLeft / Right、BrowLowererLeft / Right | BrowDownLeft / Right → browDownLeft / Right | 統合名を分かれた基底キーの両方へ |
| BrowInnerUpLeft / Right | browInnerUp | ARKitは左右に分かれていない |
| CheekPuffLeft / Right | cheekPuff | 同上 |
| MouthClosed | mouthClose | 名前の違い |
| LipSuckUpperLeft / Right | LipSuckUpper → mouthRollUpper | 本ツールは左右に分けずに出す |
| LipSuckLowerLeft / Right | LipSuckLower → mouthRollLower | 同上 |
| LipFunnelUpperLeft / Right | LipFunnelUpper → mouthFunnel | 同上 |
| LipFunnelLowerLeft / Right | LipFunnelLower → mouthFunnel | 同上 |
| LipPuckerUpperLeft / Right、LipPuckerLowerLeft / Right | LipPucker → mouthPucker | 本ツールは上下左右に分けずに出す |
| MouthUpperLeft、MouthLowerLeft | mouthLeft | ARKitは上下に分かれていない |
| MouthUpperRight、MouthLowerRight | mouthRight | 同上 |
| MouthCornerPullLeft / Right、MouthCornerSlantLeft / Right | MouthSmileLeft / Right → mouthSmileLeft / Right | 統合名を分かれた基底キーの両方へ |
| MouthRaiserUpper / Lower | mouthShrugUpper / Lower | 名前の違い |
| MouthPressLeft / Right | mouthPress | ARKitは左右に分かれていない |

### ARKitに対応する形が無いキー

102個のキーのうち34個は、ARKit名の候補を持たない。名前は `UnifiedExpressionsOnlyBlendShapeNames`（`Runtime/ARKitBlendShapeGeneratorComponent.cs`）に定義している。
これらのキーは、メッシュにキー名そのもののシェイプキーがあればそれを割り当て、無ければ空欄にする。

コンポーネントの `Also Generate UE-Only Blend Shapes` を有効にし、出力名をUnified Expressionsか両方にすると、次のキーを生成する。
正準名はキー名そのもので、ARKit名ではないため出力名の変換を受けない。

| キー | 生成方法 | 内容 |
|---|---|---|
| EyeConstrictLeft / Right | 自動マッピング | `Use Pupil-Only Shape Keys If Present` がオンなら、指定した縮小のシェイプキー、`eye_pupil_small`、`pupil_small`、`doukou_small`、`eye_pupil_size_small`、`EYEO_A_SMALL`、`EYEO_CENTER_SMALL`、`pupul_small` の順に黒目のシェイプキーを探し、`Pupil-Only Constrict Intensity` を掛ける。見つからないときとオフのときは、`瞳小`、`瞳孔小`、`瞳縮小`、`pupil_small`、`Pupil_Small`、`PupilSmall` のうち最初に見つかったものを使い、`Pupil Constrict Intensity` を掛ける。どちらも左右に分割する |
| EyeDilationLeft / Right | 自動マッピング | `Use Pupil-Only Shape Keys If Present` がオンなら、指定した拡大のシェイプキー、`eye_pupil_big`、`pupil_big`、`doukou_big`、`eye_pupil_size_big`、`EYEO_A_LARGE`、`EYEO_CENTER_LARGE`、`pupil_large` の順に黒目のシェイプキーを探し、`Pupil-Only Dilation Intensity` を掛ける。見つからないときとオフのときは、`瞳大`、`瞳孔大`、`瞳拡大`、`pupil_big`、`pupil_large`、`Pupil_Big`、`PupilBig` のうち最初に見つかったものを使い、`Pupil Dilation Intensity` を掛ける。どちらも左右に分割する |
| JawBackward | 手続き的生成 | 下唇側を後方へ動かす（`jawForward` の逆向き） |
| LipSuckCornerLeft / Right | 手続き的生成 | 口角を口の中心へ寄せ、奥へ引く |
| MouthUpperDeepenLeft / Right | 手続き的生成 | 上唇側を奥へ押し込む |
| MouthTightenerLeft / Right | 手続き的生成 | 口角を口の中心へ寄せる |
| TongueUp / Down / Left / Right | 手続き的生成（舌） | 舌先を上下左右へ曲げる。移動量は舌先で曲げる範囲の長さの50%、付け根へ向けて位置の2乗で減る |
| TongueRoll | 手続き的生成（舌） | 左右の縁を持ち上げて中心へ寄せる |
| TongueBendDown / TongueCurlUp | 手続き的生成（舌） | 中ほどを持ち上げて舌先を下へ巻き込む（BendDown）。CurlUpはその上下を逆にする |
| TongueSquish / TongueFlat | 手続き的生成（舌） | 幅を25%狭めて厚みを40%増やす（Squish）。Flatはその逆 |
| TongueTwistLeft / Right | 手続き的生成（舌） | 舌の中心線を軸に、舌先を30度ひねる。Rightはアバターの後ろから見て時計回り |

手続き的生成は `Enable Procedural Mouth Shapes` が有効なときだけ行う。口角を動かす形は、口の中心から口領域の半幅の50%の位置で動き始め、口の端で最大になる。
舌の手続き的生成は、口領域ではなく舌を出すシェイプキーから舌を検出する（`Editor/Domain/ProceduralTongueShapeGenerator.cs`）。
検出に使う変形は、そのビルドで `TongueOut` へ実際に書き込む形（カスタムマッピング、自動マッピング、既存のARKitシェイプキーの変換の順で先に成立したもの）を優先し、書き込むものが無ければ既存の `TongueOut`、`tongueOut` の順に探す。既存の `TongueOut` を上書きせずに残す場合は、残る側の形を使う。どれも無いメッシュでは舌のキーを生成しない。
変形の前方（+Z）成分が最大値の15%を超える頂点から舌とみなし、40%以上で完全に舌として扱う。前方成分で測るのは、舌を出すシェイプキーが口も開ける場合に、下へ動くだけの顎を拾わないためである。前方成分の最大値が移動量の最大値の10%に満たない形は、前へ出る頂点を持たず顎や唇と区別できないので、舌のキーを生成しない。
舌の長さ、幅、中心線は舌を出した姿勢で測り、生成する形は `TongueOut` へ足して使う差分にする。トラッキングは舌を出す量と舌の向きを別々のキーで送るので、舌を口の中に収めた姿勢を基準にすると、舌を出したときの向きが合わない。
曲げる範囲は、舌を出したときに口から出る部分に限る。口の中に残る部分まで動かすと、舌が根元から振れて唇や歯を突き抜けるためである。静止姿勢の舌は口の中に収まっているので、静止姿勢の舌先の前後位置を口の位置とみなし、舌を出した姿勢でそれより前にある部分を曲げる。この部分が舌の長さの25%に満たないメッシュ（舌を出す量が小さいか、元から舌が出ている）では口の位置を決められないので、舌先側の半分を曲げる。
強度は口の手続き的生成と同じ `Procedural Mouth Intensity` に従う。

同じ設定のとき、Setの対応表はこの34個のキーに限り、キー名と大文字小文字だけが違うシェイプキーも割り当てる。生成側は、そのシェイプキーがあるキーを重ねて生成しない。
残りのキー（NasalDilation、CheekSuck、JawClench、喉と首など）は自動では生成しない。カスタムマッピングの生成先にキー名を指定すれば、設定と出力名に関係なく生成する。

1つのシェイプキーを複数のキーへ割り当てた場合、それらのキーが同時に動くと変形が重なる。
SDKの自動入力も同じ割り当てを行うため、本ツールの対応表もそれに合わせている。

キーの並びはSDKの列挙体（`VRCAvatarDescriptor.FaceTrackingKey`）に合わせている。
Setはキーの番号を添字にした配列のため、並びがずれると全部の割り当てが別のキーへ行く。
書き込みの直前にSDKの列挙体と突き合わせ、食い違えば書き込まずにエラーを出す。

## mouthPucker を自動生成しない理由

`mouthPucker` は「う」から生成すると口元が破綻しやすいため、自動マッピングとプリセット（「VRChat標準表情のみで設定」）のどちらにも含めていない。
ARKit名としては残してあるので、必要なアバターではカスタムマッピングで手動指定できる。

以前のバージョンでプリセットを適用したアバターでは、`mouthPucker` の定義がカスタムマッピングとして保存されたまま残る。
カスタムマッピングは手動設定として扱うため、更新しても書き換えない。
生成を止めるには、その行を削除するか、プリセットを適用し直す（プリセットは適用前にカスタムマッピングを全て削除する）。
