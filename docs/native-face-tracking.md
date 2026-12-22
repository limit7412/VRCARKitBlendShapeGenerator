# ネイティブフェイストラッキングのBlendshapes Set（実験的）

日本語 | [English](native-face-tracking.en.md)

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
キーごとの対応表は [mapping.md](mapping.md) にまとめています。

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

### AAO: Avatar Optimizer との併用

AAO: Avatar Optimizer と併用する場合は、AAO 1.9.21以降を使ってください。
1.9.21以降のAAOは、Avatar DescriptorのBlendshapes SetとParameter Behaviorsが動かすBlendShapeを使用中と判定し、名前を変えたときはSetも書き直します。

1.9.20以前のAAOは、Blendshapes Setからの参照を見ません。
Trace and Optimizeがネイティブフェイストラッキング用のBlendShapeを未使用として固定・統合し、Setの対応が解決できなくなります。
本ツールの以前の版はこれを防ぐ仮対応を持っていましたが、AAO本体が対応したため取り除きました。
