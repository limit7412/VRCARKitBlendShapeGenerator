# 使い方の詳細

日本語 | [English](usage.en.md)

[README](../README.md#使用方法)の基本的な使い方に続けて、設定項目と、カスタムマッピング、プレビュー、ほかのツールとの併用をまとめます。

## 設定項目

| 項目 | 説明 |
| ---- | ---- |
| **Target Renderer** | 対象のSkinnedMeshRenderer（空の場合はBody/Face/Headを自動検出。コンポーネントを付けたオブジェクトの配下に無ければ、アバタールートの配下から探す） |
| **Intensity Multiplier** | 生成時の強度係数（0.5〜1.5推奨） |
| **Enable Left Right Split** | 頂点のX座標による左右分割を行う（まばたき等を左右別々に生成）。OFFにするとカスタムマッピングのSide指定も無視され、両側に適用される |
| **Blend Width** | 左右分割時のグラデーション幅（中央付近で左右をブレンドする範囲、0.001〜0.1。メッシュローカル座標で中心から片側への幅を指定するため、グラデーション全体は指定値の2倍） |
| **Overwrite Existing** | 既存のARKit BlendShapeを上書きする |
| **Mapping Version** | 自動マッピングに使う対応表の版。新しく追加したコンポーネントは v2、更新前からあるコンポーネントは v1 のまま。違いは[自動マッピングの版](blendshapes.md#自動マッピングの版)を参照 |
| **Mouth Open Limit** | 口の開きの上限（0.1〜1）。自動マッピングで作る jawOpen を、元のシェイプキーに対するこの割合で生成する。トラッカーの値が最大になっても口が開きすぎない。v2 の mouthClose も同じ割合になる。カスタムマッピングと既存のシェイプキーには掛からない。新しく追加したコンポーネントは 0.8（80%）、更新前からあるコンポーネントは 1 のまま |
| **Output Naming** | 生成するBlendShapeの名前の体系（デフォルト: ARKit）。Unified Expressionsと両方はVRChatのネイティブフェイストラッキング向けの選択肢で、[出力名の種別](blendshapes.md#出力名の種別)を参照 |
| **Also Generate UE-Only Blend Shapes** | ARKitに対応する形が無いUnified ExpressionsのキーのBlendShape を追加で生成する（デフォルト: 無効）。Output NamingがUnified Expressionsまたは両方のときだけ働く。[UE専用シェイプキー](blendshapes.md#ue専用シェイプキー)を参照 |
| **Use Pupil-Only Shape Keys If Present** | 黒目（瞳孔）だけを動かすシェイプキーがメッシュにあれば、虹彩ごと動かすもの（`瞳小`、`瞳大`）より先に `EyeConstrict` と `EyeDilation` の元にする（新しく追加したコンポーネントはオン、更新前からあるコンポーネントはオフ）。Also Generate UE-Only Blend Shapes が働いているときだけ使われる。[瞳孔のシェイプキー](blendshapes.md#瞳孔のシェイプキー)を参照 |
| **Constrict Shape Key** / **Dilation Shape Key** | 黒目を縮めるシェイプキーと広げるシェイプキー。空のままなら `eye_pupil_small`、`pupil_big` などの名前から探す。名前が違うアバターで指定する |
| **Pupil-Only Constrict Intensity** / **Pupil-Only Dilation Intensity** | 黒目のシェイプキーから作るときの縮小と拡大の強さ（どちらも0〜1、デフォルト: 1）。元のシェイプキーに対するこの割合で生成する |
| **Pupil Constrict Intensity** / **Pupil Dilation Intensity** | 虹彩ごと動かすシェイプキー（`瞳小`、`瞳大`）から作るときの縮小と拡大の強さ（どちらも0〜1。新しく追加したコンポーネントは0.3、更新前からあるコンポーネントは1）。元のシェイプキーに対するこの割合で生成するので、トラッカーの値が最大になっても瞳が動きすぎない。カスタムマッピングと既存のシェイプキーには掛からない。[瞳孔の強さ](blendshapes.md#瞳孔の強さ)を参照 |
| **Write Native FT Blendshapes Set** | ビルド時に、VRChatのネイティブフェイストラッキング用のBlendshapes SetをAvatar Descriptorへ書き込む（デフォルト: 無効）。[ネイティブフェイストラッキングのBlendshapes Set（実験的）](native-face-tracking.md)を参照 |
| **Enable Procedural Mouth Shapes** | 既存シェイプキーから生成できない口周りのBlendShapeを頂点移動で自動生成する（デフォルト: 無効） |
| **Procedural Mouth Intensity** | 手続き的生成の変形量係数（0.1〜2.0） |
| **Enable Mouth Cancellation** | 生成した口関連BlendShapeに、指定したBlendShapeの打ち消し成分を焼き込む（デフォルト: 無効） |
| **Mouth Cancellation Strength** | 打ち消し量の全体係数（0.0〜1.0） |
| **Custom Mappings** | 自動マッピングできないBlendShapeを手動で指定 |
| **Debug Mode** | デバッグログを出力する |

Target Renderer が空のときは、コンポーネントの直下にある `Body` / `body` / `Face` / `face` / `Head` / `head` のいずれかの名前を持つSkinnedMeshRendererを優先し、見つからなければ自身を含む子孫の最初のSkinnedMeshRendererを対象にします。
どちらの検索も非アクティブなオブジェクトを含みます。
この探索順序はビルド、プレビュー、インスペクタ表示のすべてで共通です。

## カスタムマッピング

自動マッピングで対応できない場合は、カスタムマッピングを使用して手動でBlendShapeを指定できます。

1. Custom Mappingsセクションを展開
2. 「+」ボタンで新しいマッピングを追加
3. ARKit名（例: `eyeBlinkLeft`）とソースBlendShapeを指定
4. 必要に応じてWeight（重み）とSide（左右フィルタ）を調整

ソースBlendShapeの名前はシェイプキー名との完全一致で照合します（大文字小文字や前後の空白も区別されます）。
Sideの詳しい扱いや、特定のBlendShapeを生成させない設定、同名マッピングの重複判定は [mapping.md](mapping.md) にまとめています。

## NDMFプレビュー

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
「瞳孔縮小」と「瞳孔拡大」は瞳孔のキーだけを左右同時に最大まで動かす項目で、Pupil Constrict Intensity と Pupil Dilation Intensity の上限を決めるときに使います。
「明るい場所」と「暗い場所」は、瞳孔のキーにまぶたの動きを重ねた項目です。明るい場所では瞳孔を縮めて目を細め（`eyeSquint`）、暗い場所では瞳孔を開いてわずかに見開きます（`eyeWide`）。瞳孔はまぶたの開き具合で見える範囲が変わるので、決めた強さが普段の見え方として自然かをこちらで確かめます。
瞳孔のキーには Unified Expressions名しか無いので、「入れる先」がどちらでも同じシェイプキーに入ります。
「テスト用の表情」のスライダーは表情の強さで、ほかのスライダーと同じ一覧に並びます。最大にしたときに入る値は表情名のツールチップで確認できます。
複数の表情を同時に動かすと、同じキーの値は足し合わされます（1で頭打ち）。表情が触らないキーに個別のスライダーで入れた値は、そのまま残ります。
ARKit名と Unified Expressions名の両方があるときは「入れる先」でどちらに入れるかを選びます（両方へ入れると同じ形が二重に掛かるため）。
値はトラッカーの実測ではなく、表情ごとに同時に動くキーを想定して決めた目安です。

## 表情改変の修正ツールとの併用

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
