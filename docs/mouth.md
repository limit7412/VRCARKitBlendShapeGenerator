# 口の手続き的生成と打ち消し

日本語 | [English](mouth.en.md)

## 口の手続き的生成

`Enable Procedural Mouth Shapes` を有効にすると、対応するシェイプキーがアバターに存在しない場合でも、以下の口周りBlendShapeが頂点の移動により自動生成されます（既存シェイプキーは口領域の検出にのみ使用されます）：

- mouthLeft / mouthRight（口の左右移動）
- jawLeft / jawRight / jawForward（顎の左右・前方移動）
- mouthShrugUpper / mouthShrugLower
- mouthUpperUpLeft/Right, mouthLowerDownLeft/Right

口領域の検出には `vrc.v_aa`、`あ`、`vrc.v_nn`、`ん` などの口のシェイプキーが必要です。
いずれも見つからないアバターでは、有効にしても何も生成されません。

シェイプキーから生成できた場合はそちらが優先され、手続き的生成はフォールバックとして動作します。デフォルトでは無効です。変形量は `Procedural Mouth Intensity` で調整できます。変形は口の前面（唇側）が最も大きく、奥の頂点ほど減衰するため、単純な平行移動よりも自然な動きになります。

## 口の打ち消し

`Enable Mouth Cancellation` を有効にすると、生成した口関連BlendShapeに、指定したBlendShapeの変形を打ち消す成分（逆方向のデルタ）を焼き込みます。
口角調整などのBlendShapeを常時適用しているアバターで、その変形とフェイストラッキングによる口の動きが二重に適用されるのを防ぐ用途を想定しています。

**生成元のBlendShapeの側で既に修正済み（打ち消したい変形を含まない形で作られている）の場合、この設定は不要です。**

設定手順:

1. `Enable Mouth Cancellation` を有効化
2. 「打ち消すBlendShape」に対象のBlendShapeを追加し、重みにアバター側での適用量を指定（1.0 = ウェイト100）
    - Sideはアバター側での適用範囲を表すため、`Enable Left Right Split` がOFFでも指定どおりに適用されます（カスタムマッピングのSideとは扱いが異なります）
3. 「焼き込み先のARKit BlendShape」で、打ち消しを入れるARKit名を選択（デフォルト: `jawOpen`）

BlendShapeは線形合成されるため、焼き込み先を複数選ぶと、それらが同時に適用されたときに打ち消しが重なって対象の変形を通り越し、逆向きに変形します。焼き込み先は必要最小限（多くの場合は `jawOpen` のみ）に絞ってください。打ち消し量は `Mouth Cancellation Strength` で弱めることもできます。
