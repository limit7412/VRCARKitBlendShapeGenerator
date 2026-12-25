using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ARKitBlendShapeGenerator.Localization;

namespace ARKitBlendShapeGenerator.Domain
{
    internal sealed class BlendShapeGenerationOptions
    {
        public float IntensityMultiplier { get; set; } = 1.0f;
        public bool EnableLeftRightSplit { get; set; } = true;
        public float BlendWidth { get; set; } = 0.02f;
        public bool OverwriteExisting { get; set; }
        public bool EnableProceduralMouthShapes { get; set; }
        public float ProceduralMouthIntensity { get; set; } = 1.0f;
        public bool EnableMouthCancellation { get; set; }
        public List<BlendShapeSource> MouthCancellationSources { get; set; }
        public float MouthCancellationStrength { get; set; } = 1.0f;
        public HashSet<string> MouthCancellationTargets { get; set; }
        public BlendShapeNaming OutputNaming { get; set; } = BlendShapeNaming.ARKit;

        /// <summary>
        /// ARKitに対応する形が無いUnified Expressionsのキー（UE専用キー）を自動生成するか。
        /// 出力名がARKitのときは、オンでも生成しない（<see cref="GeneratesUnifiedExpressionsOnlyShapes"/>）
        /// </summary>
        public bool GenerateUnifiedExpressionsOnlyShapes { get; set; }

        /// <summary>
        /// UE専用キーの手続き的生成を行うか。ARKit名の手続き的生成（<see cref="EnableProceduralMouthShapes"/>）とは
        /// 別に持つのは、コンポーネントを介さずUE専用キーだけを書き足す経路で、ARKit名の側を生成しないため
        /// </summary>
        public bool EnableProceduralUnifiedExpressionsOnlyShapes { get; set; }

        /// <summary>
        /// ソースメッシュに既にあるARKitシェイプキーを、UE名への変換元にするか。
        /// UE専用キーだけを書き足す経路ではオフにする
        /// </summary>
        public bool ConvertExistingArkitShapes { get; set; } = true;

        public AutoMappingVersion MappingVersion { get; set; } = AutoMappingVersion.V1;

        /// <summary>
        /// 口の開きの上限（0〜1）。自動マッピングで作るjawOpenに掛ける。
        /// v2のmouthCloseはjawOpenを組み立てた結果の逆向きなので、同じ割合になる。
        /// カスタムマッピングは利用者が重みを決めた形、既存シェイプキーの変換は最終的な形なので掛けない
        /// </summary>
        public float MouthOpenLimit { get; set; } = 1.0f;

        /// <summary>口の開きの上限を掛けるARKit名</summary>
        internal const string MouthOpenLimitTargetName = "jawOpen";

        /// <summary>
        /// 瞳孔の縮小の強さ（0〜1）。自動マッピングで作るEyeConstrictLeft / Rightに掛ける。
        /// 元のシェイプキーは作者が見た目で決めた最大の形で、トラッカーの値が最大のときにそのまま出ると
        /// 動きが大きすぎることがある。掛けない対象は口の開きの上限と同じ
        /// </summary>
        public float PupilConstrictIntensity { get; set; } = 1.0f;

        /// <summary>瞳孔の拡大の強さ（0〜1）。自動マッピングで作るEyeDilationLeft / Rightに掛ける</summary>
        public float PupilDilationIntensity { get; set; } = 1.0f;

        /// <summary>
        /// 瞳孔のキーをどのシェイプキーから作るか。nullは黒目のシェイプキーを使わない設定と同じ
        /// </summary>
        public PupilSourceSettings PupilSources { get; set; }

        /// <summary>
        /// 黒目だけを動かすシェイプキーから作るときの、縮小の強さ（0〜1）。
        /// 虹彩ごと動かすシェイプキー用の <see cref="PupilConstrictIntensity"/> と分けているのは、
        /// 同じ割合でも見た目の変化が大きく違うため。虹彩ごと縮むと白目が増えて表情まで変わるが、
        /// 黒目だけなら虹彩の輪郭が残る
        /// </summary>
        public float PupilOnlyConstrictIntensity { get; set; } = 1.0f;

        /// <summary>黒目だけを動かすシェイプキーから作るときの、拡大の強さ（0〜1）</summary>
        public float PupilOnlyDilationIntensity { get; set; } = 1.0f;

        /// <summary>
        /// 自動マッピングで作るシェイプキーに、全体の強度とは別に掛ける倍率。
        /// 個別の設定を持たない名前は1を返す。
        /// 瞳孔のキーは、元のシェイプキーが黒目だけを動かすものかどうかで強さが変わるので、元の名前も受け取る
        /// </summary>
        internal float GetAutoMappingScale(string name, string sourceName = null)
        {
            if (name == MouthOpenLimitTargetName)
            {
                return MouthOpenLimit;
            }

            bool pupilOnly = UnifiedExpressionsOnlyTable.IsPupilOnlySourceName(sourceName, PupilSources);
            if (UnifiedExpressionsOnlyTable.IsPupilConstrictName(name))
            {
                return pupilOnly ? PupilOnlyConstrictIntensity : PupilConstrictIntensity;
            }

            if (UnifiedExpressionsOnlyTable.IsPupilDilationName(name))
            {
                return pupilOnly ? PupilOnlyDilationIntensity : PupilDilationIntensity;
            }

            return 1.0f;
        }

        public bool Debug { get; set; }

        /// <summary>
        /// UE専用キーの自動生成が実際に働くか
        /// </summary>
        public bool GeneratesUnifiedExpressionsOnlyShapes =>
            UnifiedExpressionsOnlyTable.IsGenerationEnabled(OutputNaming, GenerateUnifiedExpressionsOnlyShapes);

        public static BlendShapeGenerationOptions FromComponent(ARKitBlendShapeGeneratorComponent component)
        {
            return new BlendShapeGenerationOptions
            {
                IntensityMultiplier = component.intensityMultiplier,
                EnableLeftRightSplit = component.enableLeftRightSplit,
                BlendWidth = component.blendWidth,
                OverwriteExisting = component.overwriteExisting,
                EnableProceduralMouthShapes = component.enableProceduralMouthShapes,
                ProceduralMouthIntensity = component.proceduralMouthIntensity,
                EnableMouthCancellation = component.enableMouthCancellation,
                MouthCancellationSources = component.mouthCancellationSources,
                MouthCancellationStrength = component.mouthCancellationStrength,
                MouthCancellationTargets = BuildTargetSet(component.mouthCancellationTargets),
                OutputNaming = component.outputNaming,
                GenerateUnifiedExpressionsOnlyShapes = component.generateUnifiedExpressionsOnlyShapes,
                // UE専用キーの手続き的生成は、口の手続き的生成の設定に従う
                EnableProceduralUnifiedExpressionsOnlyShapes = component.enableProceduralMouthShapes,
                MappingVersion = component.mappingVersion,
                MouthOpenLimit = Mathf.Clamp01(component.mouthOpenLimit),
                PupilConstrictIntensity = Mathf.Clamp01(component.pupilConstrictIntensity),
                PupilDilationIntensity = Mathf.Clamp01(component.pupilDilationIntensity),
                PupilSources = new PupilSourceSettings
                {
                    UsePupilOnlyShapes = component.usePupilOnlyShapes,
                    ConstrictSource = component.pupilOnlyConstrictSource,
                    DilationSource = component.pupilOnlyDilationSource,
                },
                PupilOnlyConstrictIntensity = Mathf.Clamp01(component.pupilOnlyConstrictIntensity),
                PupilOnlyDilationIntensity = Mathf.Clamp01(component.pupilOnlyDilationIntensity),
                Debug = component.debugMode
            };
        }

        /// <summary>
        /// 打ち消し対象のARKit名の集合を作る。
        /// 名前は加工せず、AppliesToでの照合も完全一致で行う（ここでTrimすると
        /// インスペクタの選択状態と実際の打ち消し対象が食い違う）。空白のみは未設定として無視する。
        /// </summary>
        private static HashSet<string> BuildTargetSet(List<string> targets)
        {
            var result = new HashSet<string>();
            if (targets == null)
            {
                return result;
            }

            foreach (var target in targets)
            {
                if (!string.IsNullOrWhiteSpace(target))
                {
                    result.Add(target);
                }
            }

            return result;
        }
    }

    internal sealed class BlendShapeGenerationResult
    {
        public List<string> GeneratedShapes { get; }
        public Dictionary<string, int> ShapeIndices { get; }

        public BlendShapeGenerationResult(List<string> generatedShapes, Dictionary<string, int> shapeIndices)
        {
            GeneratedShapes = generatedShapes;
            ShapeIndices = shapeIndices;
        }
    }

    internal static class BlendShapeGenerationEngine
    {
        private sealed class BlendShapeFrameData
        {
            public readonly float Weight;
            public readonly Vector3[] DeltaVertices;
            public readonly Vector3[] DeltaNormals;
            public readonly Vector3[] DeltaTangents;

            public BlendShapeFrameData(
                float weight,
                Vector3[] deltaVertices,
                Vector3[] deltaNormals,
                Vector3[] deltaTangents)
            {
                Weight = weight;
                DeltaVertices = deltaVertices;
                DeltaNormals = deltaNormals;
                DeltaTangents = deltaTangents;
            }
        }

        private sealed class BlendShapeData
        {
            public readonly string Name;
            public readonly List<BlendShapeFrameData> Frames;

            public BlendShapeData(string name, List<BlendShapeFrameData> frames)
            {
                Name = name;
                Frames = frames;
            }
        }

        /// <summary>
        /// 正準名（ARKit名）ごとの合成計画。出力名の種別で複数の出力先へ展開される
        /// </summary>
        private sealed class PlannedBlendShape
        {
            public readonly string ArkitName;
            public readonly List<(int index, float weight, BlendShapeSide side)> Sources;

            /// <summary>
            /// ソースメッシュに既にあるARKitシェイプキーをそのまま変換元にする計画か。
            /// 変換は形を変えない複写なので、強度係数と打ち消しの焼き込みを適用しない
            /// （元のARKitシェイプキーが既に最終的な形で、打ち消しも焼き込み済みでありうる）
            /// </summary>
            public readonly bool IsConversion;

            /// <summary>カスタムマッピング由来か（利用者の明示的な指定として、変換より優先する）</summary>
            public readonly bool IsCustom;

            /// <summary>
            /// この計画の形を、別の計画が作る形の逆向きにする（v2のmouthClose）。
            /// 重みを逆にしたソースから作り直すのではなく、相手を組み立てた結果をそのまま反転する。
            /// 生成強度、打ち消しの焼き込み、既存シェイプキーの複写といった相手側の扱いがすべて揃うので、
            /// 両方が同時に最大になったときに必ず打ち消し合う
            /// </summary>
            public readonly PlannedBlendShape InverseOf;

            /// <summary>
            /// jawOpenの逆向きとして作る印（v2のmouthClose）。
            /// 逆にする相手は出力先ごとに違いうるので、計画の時点では決めず、出力先を確定するときに決める
            /// </summary>
            public readonly bool IsJawOpenInverse;

            public PlannedBlendShape(
                string arkitName,
                List<(int index, float weight, BlendShapeSide side)> sources,
                bool isConversion = false,
                bool isCustom = false,
                PlannedBlendShape inverseOf = null,
                bool isJawOpenInverse = false)
            {
                IsJawOpenInverse = isJawOpenInverse;
                ArkitName = arkitName;
                Sources = sources;
                IsConversion = isConversion;
                IsCustom = isCustom;
                InverseOf = inverseOf;
            }
        }

        /// <summary>
        /// 出力先ごとに正準名の変形から切り出す範囲（左右・上下）を頂点ごとの係数にしたもの。
        /// 上下はMouthRegionContextの唇の境界線に依るため、検出できないメッシュでは
        /// 上下どちらにも元の形を半分の強度で出す（両方が同時に動けば元の形に戻る）
        /// </summary>
        private sealed class OutputMask
        {
            private readonly Vector3[] _vertices;
            private readonly BlendShapeSide _side;
            private readonly BlendShapeLipMask _lipMask;
            private readonly float[] _lowerRatios;
            private readonly float _blendWidth;
            private readonly bool _splitSides;

            public OutputMask(
                Vector3[] vertices,
                OutputBlendShape output,
                float[] lowerRatios,
                BlendShapeGenerationOptions options)
            {
                _vertices = vertices;
                _side = output.Side;
                _lipMask = output.LipMask;
                _lowerRatios = lowerRatios;
                _blendWidth = Mathf.Max(0.0001f, options.BlendWidth);
                _splitSides = options.EnableLeftRightSplit;
            }

            public bool IsIdentity =>
                (_side == BlendShapeSide.Both || !_splitSides) && _lipMask == BlendShapeLipMask.All;

            public float Multiplier(int vertexIndex)
            {
                float multiplier = 1.0f;
                if (_splitSides && _side != BlendShapeSide.Both)
                {
                    multiplier *= CalculateSideMultiplier(_vertices[vertexIndex].x, _side, _blendWidth);
                }

                if (_lipMask == BlendShapeLipMask.Upper)
                {
                    multiplier *= _lowerRatios != null ? 1f - _lowerRatios[vertexIndex] : 0.5f;
                }
                else if (_lipMask == BlendShapeLipMask.Lower)
                {
                    multiplier *= _lowerRatios != null ? _lowerRatios[vertexIndex] : 0.5f;
                }

                return multiplier;
            }
        }

        /// <summary>
        /// メッシュへ書き込む直前にデルタを組み立てる生成単位。
        ///
        /// 生成物を全て作ってから書き込むと、生成シェイプ数 × 頂点数 × 3配列のメモリを
        /// 一度に確保することになる。書き込む位置が決まってから1件ずつ実体化することで、
        /// 書き終えたデルタをその場で解放できるようにしている。
        /// </summary>
        private sealed class BlendShapeBuildTask
        {
            /// <summary>メッシュへ書く出力名（出力名の種別で正準名から変換したもの）</summary>
            public readonly string OutputName;

            /// <summary>手続き的生成によるものか（ログの出し分けにのみ使う）</summary>
            public readonly bool IsProcedural;

            private readonly Func<BlendShapeData> _build;
            private BlendShapeData _materialized;
            private bool _isMaterialized;

            public BlendShapeBuildTask(string outputName, bool isProcedural, Func<BlendShapeData> build)
            {
                OutputName = outputName;
                IsProcedural = isProcedural;
                _build = build;
            }

            /// <summary>
            /// 先にデルタを組み立てて抱え込む。
            /// 組み立てにソースメッシュを読む必要があるため、ソースが書き換わる前に確定させたい場合に使う
            /// </summary>
            public void Materialize()
            {
                if (_isMaterialized)
                {
                    return;
                }

                _materialized = _build();
                _isMaterialized = true;
            }

            /// <summary>デルタを組み立てる。生成できなかった場合はnull</summary>
            public BlendShapeData Build()
            {
                return _isMaterialized ? _materialized : _build();
            }
        }

        /// <summary>
        /// 生成処理を通して使い回すデルタ読み出し用のバッファ。
        /// ソースを1件読むたびに配列を確保し直すと、頂点数 × 参照したソース数のGC圧がかかる。
        ///
        /// IMeshRepositoryはデルタの読み出しで配列全体を書き潰し、書き込みでは配列を複製するため、
        /// 読み出し→書き込みを終えるたびに同じバッファを次の用途へ回してよい。
        ///
        /// 各バッファは最初に使うときまで確保しない。生成対象が1件も無いプレビュー更新や、
        /// フレーム間補間が要らないメッシュで、使わないバッファ分の確保が毎回走るのを避ける。
        /// </summary>
        private sealed class DeltaScratch
        {
            private readonly int _vertexCount;

            private Vector3[] _sourceVertices;
            private Vector3[] _sourceNormals;
            private Vector3[] _sourceTangents;
            private Vector3[] _frameVertices;
            private Vector3[] _frameNormals;
            private Vector3[] _frameTangents;

            public DeltaScratch(int vertexCount)
            {
                _vertexCount = vertexCount;
            }

            /// <summary>ソースBlendShape1件分のデルタ</summary>
            public Vector3[] SourceVertices => _sourceVertices ?? (_sourceVertices = new Vector3[_vertexCount]);
            public Vector3[] SourceNormals => _sourceNormals ?? (_sourceNormals = new Vector3[_vertexCount]);
            public Vector3[] SourceTangents => _sourceTangents ?? (_sourceTangents = new Vector3[_vertexCount]);

            /// <summary>フレーム間補間で下側フレームを読むためのバッファ</summary>
            public Vector3[] FrameVertices => _frameVertices ?? (_frameVertices = new Vector3[_vertexCount]);
            public Vector3[] FrameNormals => _frameNormals ?? (_frameNormals = new Vector3[_vertexCount]);
            public Vector3[] FrameTangents => _frameTangents ?? (_frameTangents = new Vector3[_vertexCount]);
        }

        /// <summary>
        /// 生成した口関連BlendShapeに焼き込む打ち消し用のデルタ（対象BlendShapeの逆方向の変形）
        /// </summary>
        private sealed class MouthCancellationDelta
        {
            public readonly Vector3[] DeltaVertices;
            public readonly Vector3[] DeltaNormals;
            public readonly Vector3[] DeltaTangents;
            public readonly HashSet<string> TargetArkitNames;

            public MouthCancellationDelta(
                Vector3[] deltaVertices,
                Vector3[] deltaNormals,
                Vector3[] deltaTangents,
                HashSet<string> targetArkitNames)
            {
                DeltaVertices = deltaVertices;
                DeltaNormals = deltaNormals;
                DeltaTangents = deltaTangents;
                TargetArkitNames = targetArkitNames;
            }

            public bool AppliesTo(string arkitName)
            {
                return !string.IsNullOrEmpty(arkitName) && TargetArkitNames.Contains(arkitName);
            }
        }

        /// <summary>
        /// ClearBlendShapes後の再構築で読み直す、対象メッシュの元のBlendShapeデータ
        /// </summary>
        private interface IBlendShapeOrigin
        {
            int BlendShapeCount { get; }

            string GetBlendShapeName(int shapeIndex);

            int GetBlendShapeFrameCount(int shapeIndex);

            float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex);

            void GetBlendShapeFrameVertices(
                int shapeIndex,
                int frameIndex,
                Vector3[] deltaVertices,
                Vector3[] deltaNormals,
                Vector3[] deltaTangents);
        }

        /// <summary>
        /// 対象メッシュの複製元をそのまま読み直す再構築元。
        /// メモリを一切増やさずに済むため、複製元が使える場合はこちらを使う
        /// </summary>
        private sealed class MeshBlendShapeOrigin : IBlendShapeOrigin
        {
            private readonly IMeshRepository _mesh;

            public MeshBlendShapeOrigin(IMeshRepository mesh)
            {
                _mesh = mesh;
            }

            public int BlendShapeCount => _mesh.BlendShapeCount;

            public string GetBlendShapeName(int shapeIndex) => _mesh.GetBlendShapeName(shapeIndex);

            public int GetBlendShapeFrameCount(int shapeIndex) => _mesh.GetBlendShapeFrameCount(shapeIndex);

            public float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex) =>
                _mesh.GetBlendShapeFrameWeight(shapeIndex, frameIndex);

            public void GetBlendShapeFrameVertices(
                int shapeIndex,
                int frameIndex,
                Vector3[] deltaVertices,
                Vector3[] deltaNormals,
                Vector3[] deltaTangents)
            {
                _mesh.GetBlendShapeFrameVertices(shapeIndex, frameIndex, deltaVertices, deltaNormals, deltaTangents);
            }
        }

        /// <summary>
        /// メモリへ退避した再構築元。複製元が使えない場合のフォールバックで、
        /// 全シェイプ分のデルタ（シェイプ数 × フレーム数 × 頂点数 × 3配列）を保持する
        /// </summary>
        private sealed class BufferedBlendShapeOrigin : IBlendShapeOrigin
        {
            private readonly List<BlendShapeData> _shapes;

            public BufferedBlendShapeOrigin(List<BlendShapeData> shapes)
            {
                _shapes = shapes;
            }

            public int BlendShapeCount => _shapes.Count;

            public string GetBlendShapeName(int shapeIndex) => _shapes[shapeIndex].Name;

            public int GetBlendShapeFrameCount(int shapeIndex) => _shapes[shapeIndex].Frames.Count;

            public float GetBlendShapeFrameWeight(int shapeIndex, int frameIndex) =>
                _shapes[shapeIndex].Frames[frameIndex].Weight;

            public void GetBlendShapeFrameVertices(
                int shapeIndex,
                int frameIndex,
                Vector3[] deltaVertices,
                Vector3[] deltaNormals,
                Vector3[] deltaTangents)
            {
                var frame = _shapes[shapeIndex].Frames[frameIndex];
                frame.DeltaVertices.CopyTo(deltaVertices, 0);
                frame.DeltaNormals.CopyTo(deltaNormals, 0);
                frame.DeltaTangents.CopyTo(deltaTangents, 0);
            }
        }

        /// <summary>
        /// sourceMeshのBlendShapeとマッピング定義から、targetMeshへARKit BlendShapeを生成する。
        ///
        /// 生成内容はメッシュへ触れる前にすべて決め、書き込みは1回にまとめる。
        /// デルタの組み立ては書き込む直前に1シェイプずつ行うため、
        /// 一度に確保するデルタは生成するシェイプ数ではなく頂点数のオーダーに収まる
        /// </summary>
        /// <param name="targetIsSourceCopy">
        /// targetMeshがsourceMeshの複製（生成前の内容が完全に一致する）かどうか。
        /// trueの場合、上書き時の再構築で対象メッシュのデルタをメモリへ退避せず、
        /// sourceMeshから1シェイプずつ読み直して積み直す。
        /// 実際に並びが一致するかは内部でも確認し、食い違う場合は退避経路へ落とす
        /// </param>
        public static BlendShapeGenerationResult Generate(
            IMeshRepository sourceMesh,
            IMeshRepository targetMesh,
            List<CustomBlendShapeMapping> customMappings,
            List<ARKitMapping> autoMappings,
            BlendShapeGenerationOptions options,
            IGenerationLogger logger,
            bool targetIsSourceCopy = false)
        {
            if (sourceMesh == null || targetMesh == null)
            {
                return new BlendShapeGenerationResult(
                    new List<string>(),
                    new Dictionary<string, int>());
            }

            if (options == null)
            {
                options = new BlendShapeGenerationOptions();
            }

            if (customMappings == null)
            {
                customMappings = new List<CustomBlendShapeMapping>();
            }

            if (autoMappings == null)
            {
                autoMappings = new List<ARKitMapping>();
            }

            if (CustomMappingValidation.HasDuplicateArkitNames(customMappings, out var duplicateArkitNames))
            {
                logger?.Error(S("log.duplicate_abort", string.Join(", ", duplicateArkitNames)));
                return new BlendShapeGenerationResult(
                    new List<string>(),
                    new Dictionary<string, int>());
            }

            // 空名シェイプは生成対象にも照合キーにもしない（キー""での偶発的な一致を避ける）
            var existingShapes = new Dictionary<string, int>();
            for (int i = 0; i < sourceMesh.BlendShapeCount; i++)
            {
                var existingName = sourceMesh.GetBlendShapeName(i);
                if (!string.IsNullOrEmpty(existingName))
                {
                    existingShapes[existingName] = i;
                }
            }

            // UE専用キーと大文字小文字だけが違う名前のシェイプキーが元からあるキー。
            // そのシェイプキーがキーの形としてSetへ割り当てられるので、同じキーを重ねて生成しない
            var caseVariantKeys = FindUnifiedExpressionsOnlyCaseVariants(existingShapes, options);

            var customMappedNames = new HashSet<string>();
            var plannedBlendShapes = new List<PlannedBlendShape>();

            CollectCustomMappings(
                sourceMesh,
                customMappings,
                options,
                existingShapes,
                customMappedNames,
                plannedBlendShapes,
                logger);

            CollectAutoMappings(
                sourceMesh,
                autoMappings,
                options,
                existingShapes,
                customMappedNames,
                caseVariantKeys,
                plannedBlendShapes,
                logger);

            CollectExistingArkitConversions(
                sourceMesh,
                options,
                existingShapes,
                plannedBlendShapes,
                logger);

            // 既存のARKitシェイプキーの変換まで含めてjawOpenの出どころが決まってから合わせる
            AlignMouthCloseWithJawOpen(options, customMappedNames, plannedBlendShapes);

            var scratch = new DeltaScratch(sourceMesh.VertexCount);
            var cancellation = BuildMouthCancellationDelta(sourceMesh, existingShapes, options, scratch, logger);

            // メッシュへ書き込む前に、どのシェイプをどこへ書くかを全て確定させる。
            // 置き換えは削除+末尾追加ではなく元の位置への差し替えで行うため、
            // 差し替えと追加をまとめて1回の書き込みで済ませる
            var targetExistingNames = GetExistingBlendShapeNames(targetMesh);
            var adjacentDuplicateName = FindAdjacentDuplicateName(targetMesh);

            var replacements = new Dictionary<string, BlendShapeBuildTask>();
            var appended = new List<BlendShapeBuildTask>();
            var plannedTasks = new List<BlendShapeBuildTask>();

            // 正準名で成立した計画。手続き的生成の要否は出力名ではなく正準名で決める
            var plannedArkitNames = new HashSet<string>();

            // 上下分割の出力先があるときだけ、唇の境界線を求める。
            // 手続き的生成と同じ検出を使い、どちらか一方だけが要る場合も1回で済ませる
            ProceduralMouthShapeGenerator.MouthRegionContext mouthRegion = null;
            bool mouthRegionResolved = false;
            ProceduralMouthShapeGenerator.MouthRegionContext ResolveMouthRegion()
            {
                if (!mouthRegionResolved)
                {
                    mouthRegionResolved = true;
                    if (!ProceduralMouthShapeGenerator.TryCreateContext(sourceMesh, out mouthRegion))
                    {
                        mouthRegion = null;
                    }
                }

                return mouthRegion;
            }

            var vertices = sourceMesh.GetVertices();

            // 展開後の出力名の重なりを除く。計画はカスタム → 自動 → 変換の順なので先勝ちでカスタムが残る
            // （カスタムでUE名を直接付けた定義と、同じUE名へ変換される自動マッピングが共存しうる）
            var plannedOutputNames = new HashSet<string>();

            // 出力名ごとの、実際に書き込む計画。jawOpenの逆向きを作るときに相手を引く
            var plannedByOutputName = new Dictionary<string, PlannedBlendShape>();

            foreach (var plannedEntry in plannedBlendShapes)
            {
                var planned = plannedEntry;
                List<PlannedBlendShape> inverseByOutput = null;
                if (planned.IsJawOpenInverse)
                {
                    inverseByOutput = ResolveJawOpenInverses(
                        sourceMesh, planned, options, existingShapes, plannedByOutputName);
                    if (inverseByOutput == null)
                    {
                        Log(logger, options, $"Skip auto (no jawOpen to invert): {planned.ArkitName}");
                        continue;
                    }
                }
                else if (!HasBuildableSource(sourceMesh, planned.Sources))
                {
                    // 実体化して初めて失敗が分かると、手続き的生成の要否を書き込み前に決められない。
                    // 失敗する条件（有効なフレームを持つソースが1つも無い）はデルタを読まずに判定できる
                    continue;
                }

                plannedArkitNames.Add(planned.ArkitName);

                var outputs = OutputBlendShapeNameTable.Resolve(planned.ArkitName, options.OutputNaming);
                for (int outputIndex = 0; outputIndex < outputs.Count; outputIndex++)
                {
                    var output = outputs[outputIndex];
                    if (inverseByOutput != null)
                    {
                        // 出力先ごとに、対になるjawOpenの出力先の逆向きを作る。相手が無い出力先は作らない
                        planned = inverseByOutput[outputIndex];
                        if (planned == null)
                        {
                            Log(logger, options, $"Skip (no jawOpen to invert): {output.Name}");
                            continue;
                        }
                    }

                    // 既存のARKitシェイプキーからの変換では、対象に同名があればそれが元のシェイプキーそのもの。
                    // 対象がソースの複製でなく同名を持たない場合は、複写として書く
                    if (planned.IsConversion && output.Name == planned.ArkitName && targetExistingNames.Contains(output.Name))
                    {
                        continue;
                    }

                    // 収集時の既存判定は正準名で行っているため、変換後の出力名で改めて判定する
                    if (!options.OverwriteExisting && targetExistingNames.Contains(output.Name))
                    {
                        Log(logger, options, $"Skip (exists): {output.Name}");
                        continue;
                    }

                    if (!plannedOutputNames.Add(output.Name))
                    {
                        Log(logger, options, $"Skip (output name already planned): {output.Name}");
                        continue;
                    }

                    var lowerRatios = output.LipMask != BlendShapeLipMask.All
                        ? ResolveLowerRatios(ResolveMouthRegion(), output, options, logger)
                        : null;
                    var mask = new OutputMask(vertices, output, lowerRatios, options);
                    var capturedPlanned = planned;

                    var task = new BlendShapeBuildTask(
                        output.Name,
                        false,
                        () => BuildBlendShape(sourceMesh, capturedPlanned, output.Name, mask, options, cancellation, scratch, logger));

                    plannedTasks.Add(task);
                    plannedByOutputName[output.Name] = planned;
                    if (options.OverwriteExisting && targetExistingNames.Contains(output.Name))
                    {
                        replacements[output.Name] = task;
                    }
                    else
                    {
                        appended.Add(task);
                    }
                }
            }

            if (replacements.Count > 0 && adjacentDuplicateName != null)
            {
                // 元から同名シェイプが隣接しているメッシュは再構築でデータを失うため、
                // メッシュを変更しないまま生成全体を中止する
                logger?.Error(S("log.overwrite_merge_abort", adjacentDuplicateName));
                return new BlendShapeGenerationResult(
                    new List<string>(),
                    BuildShapeIndices(targetMesh));
            }

            var proceduralTargets = ResolveProceduralTargets(options, caseVariantKeys, logger);
            if (proceduralTargets.Count > 0)
            {
                CollectProceduralShapes(
                    sourceMesh,
                    targetMesh,
                    options,
                    proceduralTargets,
                    customMappedNames,
                    plannedArkitNames,
                    plannedOutputNames,
                    targetExistingNames,
                    adjacentDuplicateName,
                    cancellation,
                    () => ProceduralSource.FromMouthRegion(ResolveMouthRegion(), options),
                    "mouth region not found",
                    plannedTasks,
                    replacements,
                    appended,
                    logger);
            }

            // 舌は口領域からは特定できないので、舌を出すシェイプキーの変形から検出して別に集める
            var proceduralTongueTargets = ResolveProceduralTongueTargets(options, caseVariantKeys, logger);
            if (proceduralTongueTargets.Count > 0)
            {
                CollectProceduralShapes(
                    sourceMesh,
                    targetMesh,
                    options,
                    proceduralTongueTargets,
                    customMappedNames,
                    plannedArkitNames,
                    plannedOutputNames,
                    targetExistingNames,
                    adjacentDuplicateName,
                    cancellation,
                    () => ProceduralSource.FromTongue(
                        ResolveTongueContext(sourceMesh, plannedByOutputName, existingShapes, options),
                        options),
                    "tongue out shape not found",
                    plannedTasks,
                    replacements,
                    appended,
                    logger);
            }

            var writtenNames = WriteBlendShapes(
                targetMesh,
                sourceMesh,
                targetIsSourceCopy,
                replacements,
                appended,
                options,
                logger);

            // 書き込めたものだけを、計画した順（カスタム → 自動 → 変換 → 手続き的）で並べる
            var generatedShapes = new List<string>();
            foreach (var task in plannedTasks)
            {
                if (writtenNames.Contains(task.OutputName))
                {
                    generatedShapes.Add(task.OutputName);
                }
            }

            return new BlendShapeGenerationResult(generatedShapes, BuildShapeIndices(targetMesh));
        }

        /// <summary>
        /// 上下分割の出力先に使う頂点ごとの下唇側の割合。
        /// 唇の境界線を検出できないメッシュではnull（出力側で半分の強度に落とす）
        /// </summary>
        private static float[] ResolveLowerRatios(
            ProceduralMouthShapeGenerator.MouthRegionContext mouthRegion,
            OutputBlendShape output,
            BlendShapeGenerationOptions options,
            IGenerationLogger logger)
        {
            if (mouthRegion != null)
            {
                return mouthRegion.LowerRatios;
            }

            Log(logger, options, $"Lip line not found, emitting half strength: {output.Name}");
            return null;
        }

        /// <summary>
        /// ソースメッシュに既にあるARKitシェイプキーを、UE名への変換元として計画へ加える。
        ///
        /// 出力名の種別がARKit以外のときだけ働く。VRChat/MMDのシェイプキーから作り直すより、
        /// 既に用意されているARKitシェイプキー（手で作られたものを含む）のほうが形として信頼できるため、
        /// 自動マッピングで同じ名前が計画されていてもこちらを優先する。
        /// カスタムマッピングは利用者の明示的な指定なので、計画に乗っていればそちらを使う
        /// </summary>
        private static void CollectExistingArkitConversions(
            IMeshRepository sourceMesh,
            BlendShapeGenerationOptions options,
            Dictionary<string, int> existingShapes,
            List<PlannedBlendShape> plannedBlendShapes,
            IGenerationLogger logger)
        {
            if (options.OutputNaming == BlendShapeNaming.ARKit || !options.ConvertExistingArkitShapes)
            {
                return;
            }

            var plannedByName = new Dictionary<string, int>();
            for (int i = 0; i < plannedBlendShapes.Count; i++)
            {
                plannedByName[plannedBlendShapes[i].ArkitName] = i;
            }

            var customNames = new HashSet<string>();
            foreach (var planned in plannedBlendShapes)
            {
                if (planned.IsCustom)
                {
                    customNames.Add(planned.ArkitName);
                }
            }

            foreach (var arkitName in ARKitBlendShapeNames.GetAll())
            {
                if (!TryGetSourceIndex(existingShapes, sourceMesh, arkitName, out int srcIndex))
                {
                    continue;
                }

                if (customNames.Contains(arkitName))
                {
                    Log(logger, options, $"Skip conversion (custom defined): {arkitName}");
                    continue;
                }

                var conversion = new PlannedBlendShape(
                    arkitName,
                    new List<(int index, float weight, BlendShapeSide side)> { (srcIndex, 1.0f, BlendShapeSide.Both) },
                    isConversion: true);

                if (plannedByName.TryGetValue(arkitName, out int plannedIndex))
                {
                    Log(logger, options, $"Convert existing instead of auto mapping: {arkitName}");
                    plannedBlendShapes[plannedIndex] = conversion;
                }
                else
                {
                    Log(logger, options, $"Convert existing: {arkitName}");
                    plannedBlendShapes.Add(conversion);
                }
            }
        }

        /// <summary>
        /// 生成・削除後の最終状態からインデックス表を作る。
        /// 空名シェイプは名前で引けないためエントリを持たないが、iは実メッシュ上の位置のままなので
        /// 非空シェイプのインデックスは常に実体と一致する
        /// </summary>
        private static Dictionary<string, int> BuildShapeIndices(IMeshRepository targetMesh)
        {
            var shapeIndices = new Dictionary<string, int>();
            for (int i = 0; i < targetMesh.BlendShapeCount; i++)
            {
                var shapeName = targetMesh.GetBlendShapeName(i);
                if (!string.IsNullOrEmpty(shapeName))
                {
                    shapeIndices[shapeName] = i;
                }
            }

            return shapeIndices;
        }

        /// <summary>
        /// 打ち消し対象BlendShapeの逆方向デルタを合成する。
        /// 対象や強度が未設定の場合はnull（打ち消しなし）。
        /// </summary>
        private static MouthCancellationDelta BuildMouthCancellationDelta(
            IMeshRepository sourceMesh,
            Dictionary<string, int> existingShapes,
            BlendShapeGenerationOptions options,
            DeltaScratch scratch,
            IGenerationLogger logger)
        {
            if (!options.EnableMouthCancellation)
            {
                return null;
            }

            if (options.MouthCancellationSources == null || options.MouthCancellationSources.Count == 0)
            {
                return null;
            }

            var targets = options.MouthCancellationTargets;
            if (targets == null || targets.Count == 0)
            {
                Log(logger, options, "Skip cancellation (no target shape selected)");
                return null;
            }

            float strength = Mathf.Clamp01(options.MouthCancellationStrength);
            if (strength <= Mathf.Epsilon)
            {
                return null;
            }

            int vertexCount = sourceMesh.VertexCount;
            var deltaVertices = new Vector3[vertexCount];
            var deltaNormals = new Vector3[vertexCount];
            var deltaTangents = new Vector3[vertexCount];
            var vertices = sourceMesh.GetVertices();
            float blendWidth = Mathf.Max(0.0001f, options.BlendWidth);
            bool hasDelta = false;

            foreach (var source in options.MouthCancellationSources)
            {
                if (source == null || string.IsNullOrEmpty(source.blendShapeName))
                {
                    continue;
                }

                if (!TryGetSourceIndex(existingShapes, sourceMesh, source.blendShapeName, out int srcIndex))
                {
                    Log(logger, options, $"Warning: Cancellation source not found: {source.blendShapeName}");
                    continue;
                }

                // アバター側での適用ウェイト（1.0 = ウェイト100）時点の変形を打ち消す
                float targetWeight = source.weight * 100f;
                if (Mathf.Abs(targetWeight) <= Mathf.Epsilon)
                {
                    continue;
                }

                var srcDeltaV = scratch.SourceVertices;
                var srcDeltaN = scratch.SourceNormals;
                var srcDeltaT = scratch.SourceTangents;
                if (!TryEvaluateBlendShapeAtWeight(
                        sourceMesh,
                        srcIndex,
                        targetWeight,
                        srcDeltaV,
                        srcDeltaN,
                        srcDeltaT,
                        scratch))
                {
                    continue;
                }

                // 評価済みの変形をそのまま反転する（生成強度 IntensityMultiplier は掛けない）
                float adjustedWeight = -strength;

                for (int i = 0; i < vertexCount; i++)
                {
                    // 打ち消し元の左右指定はアバター側での適用範囲を表すため、生成側の左右分割設定とは独立に適用する
                    float sideMultiplier = source.side != BlendShapeSide.Both
                        ? CalculateSideMultiplier(vertices[i].x, source.side, blendWidth)
                        : 1.0f;

                    if (sideMultiplier <= 0.0f)
                    {
                        continue;
                    }

                    float finalWeight = adjustedWeight * sideMultiplier;
                    deltaVertices[i] += srcDeltaV[i] * finalWeight;
                    deltaNormals[i] += srcDeltaN[i] * finalWeight;
                    deltaTangents[i] += srcDeltaT[i] * finalWeight;
                }

                hasDelta = true;
            }

            if (!hasDelta)
            {
                Log(logger, options, "Skip cancellation (no valid source)");
                return null;
            }

            Log(logger, options, $"Cancellation targets: {string.Join(", ", targets.OrderBy(name => name))}");
            return new MouthCancellationDelta(
                deltaVertices,
                deltaNormals,
                deltaTangents,
                new HashSet<string>(targets));
        }

        /// <summary>
        /// 指定ウェイト（0-100基準）時点のBlendShapeの変形を、フレーム間を補間して取得する。
        /// フレームを持たない場合はfalse。
        /// </summary>
        private static bool TryEvaluateBlendShapeAtWeight(
            IMeshRepository sourceMesh,
            int shapeIndex,
            float targetWeight,
            Vector3[] deltaVertices,
            Vector3[] deltaNormals,
            Vector3[] deltaTangents,
            DeltaScratch scratch)
        {
            int frameCount = sourceMesh.GetBlendShapeFrameCount(shapeIndex);
            if (frameCount == 0)
            {
                return false;
            }

            // フレームウェイトは昇順のため、目標ウェイト以上になる最初のフレームが上側の境界になる
            int upperIndex = frameCount - 1;
            for (int i = 0; i < frameCount; i++)
            {
                if (sourceMesh.GetBlendShapeFrameWeight(shapeIndex, i) >= targetWeight)
                {
                    upperIndex = i;
                    break;
                }
            }

            float upperWeight = sourceMesh.GetBlendShapeFrameWeight(shapeIndex, upperIndex);
            sourceMesh.GetBlendShapeFrameVertices(shapeIndex, upperIndex, deltaVertices, deltaNormals, deltaTangents);

            int vertexCount = sourceMesh.VertexCount;

            if (upperIndex == 0)
            {
                // 最小ウェイトのフレームより下は、変形なし（0）との線形補間になる
                // （負ウェイトのフレームも扱えるよう、分母の判定は絶対値で行う）
                float scale = Mathf.Abs(upperWeight) > Mathf.Epsilon ? targetWeight / upperWeight : 0f;
                if (!Mathf.Approximately(scale, 1f))
                {
                    for (int i = 0; i < vertexCount; i++)
                    {
                        deltaVertices[i] *= scale;
                        deltaNormals[i] *= scale;
                        deltaTangents[i] *= scale;
                    }
                }

                return true;
            }

            float lowerWeight = sourceMesh.GetBlendShapeFrameWeight(shapeIndex, upperIndex - 1);
            float range = upperWeight - lowerWeight;
            if (range <= Mathf.Epsilon)
            {
                return true;
            }

            var lowerDeltaV = scratch.FrameVertices;
            var lowerDeltaN = scratch.FrameNormals;
            var lowerDeltaT = scratch.FrameTangents;
            sourceMesh.GetBlendShapeFrameVertices(shapeIndex, upperIndex - 1, lowerDeltaV, lowerDeltaN, lowerDeltaT);

            // 最終フレームを超えるウェイトはクランプせず、Unityの評価に合わせて外挿する
            float t = (targetWeight - lowerWeight) / range;
            for (int i = 0; i < vertexCount; i++)
            {
                deltaVertices[i] = lowerDeltaV[i] + ((deltaVertices[i] - lowerDeltaV[i]) * t);
                deltaNormals[i] = lowerDeltaN[i] + ((deltaNormals[i] - lowerDeltaN[i]) * t);
                deltaTangents[i] = lowerDeltaT[i] + ((deltaTangents[i] - lowerDeltaT[i]) * t);
            }

            return true;
        }

        /// <summary>
        /// 手続き的生成の対象を選び、書き込み計画へ加える。
        /// メッシュへ書き込む前に呼ぶため、既存シェイプ名の判定には書き込み前の状態を使う
        /// （書き込みで増える名前は、いずれもここで既に除外済みの「生成済み」の名前になる）。
        /// </summary>
        private static void CollectProceduralShapes(
            IMeshRepository sourceMesh,
            IMeshRepository targetMesh,
            BlendShapeGenerationOptions options,
            IReadOnlyList<string> proceduralTargets,
            HashSet<string> customMappedNames,
            HashSet<string> plannedArkitNames,
            HashSet<string> plannedOutputNames,
            HashSet<string> targetExistingNames,
            string adjacentDuplicateName,
            MouthCancellationDelta cancellation,
            Func<ProceduralSource> resolveSource,
            string sourceNotFoundReason,
            List<BlendShapeBuildTask> plannedTasks,
            Dictionary<string, BlendShapeBuildTask> replacements,
            List<BlendShapeBuildTask> appended,
            IGenerationLogger logger)
        {
            if (sourceMesh.VertexCount != targetMesh.VertexCount)
            {
                Log(logger, options, "Skip procedural (vertex count mismatch)");
                return;
            }

            // 正準名ごとに、出力先の名前で既存との重なりを判定する
            var outputsToGenerate = new List<(string arkitName, OutputBlendShape output)>();
            var namesToReplace = new HashSet<string>();

            foreach (var arkitName in proceduralTargets)
            {
                // 既存シェイプキーからの生成（既存ARKitシェイプキーの変換を含む）が成立している場合はそちらを優先
                if (plannedArkitNames.Contains(arkitName))
                {
                    continue;
                }

                // カスタムマッピングで定義済みの名前はユーザー設定を尊重して対象外にする
                // （ソース未検出等で生成に失敗した場合もフォールバックしない）
                if (customMappedNames != null && customMappedNames.Contains(arkitName))
                {
                    Log(logger, options, $"Skip procedural (custom defined): {arkitName}");
                    continue;
                }

                foreach (var output in OutputBlendShapeNameTable.Resolve(arkitName, options.OutputNaming))
                {
                    if (plannedOutputNames.Contains(output.Name))
                    {
                        Log(logger, options, $"Skip procedural (output name already planned): {output.Name}");
                        continue;
                    }

                    if (targetExistingNames.Contains(output.Name))
                    {
                        if (!options.OverwriteExisting)
                        {
                            Log(logger, options, $"Skip procedural (exists): {output.Name}");
                            continue;
                        }

                        namesToReplace.Add(output.Name);
                    }

                    plannedOutputNames.Add(output.Name);
                    outputsToGenerate.Add((arkitName, output));
                }
            }

            if (outputsToGenerate.Count == 0)
            {
                return;
            }

            var context = resolveSource();
            if (context == null)
            {
                Log(logger, options, $"Skip procedural ({sourceNotFoundReason})");
                return;
            }

            if (namesToReplace.Count > 0 &&
                adjacentDuplicateName != null &&
                !TryDropUnbuildableProceduralReplacements(context, options, outputsToGenerate, namesToReplace))
            {
                // 手続き的生成は補助機能のため、メッシュを守って生成を見送る
                Log(logger, options, $"Skip procedural (replacement would merge duplicate shape: {adjacentDuplicateName})");
                return;
            }

            if (outputsToGenerate.Count == 0)
            {
                return;
            }

            var vertices = sourceMesh.GetVertices();
            foreach (var (arkitName, output) in outputsToGenerate)
            {
                var mask = new OutputMask(vertices, output, context.LowerRatios, options);
                var task = new BlendShapeBuildTask(
                    output.Name,
                    true,
                    () => BuildProceduralBlendShape(context, arkitName, output.Name, mask, options, cancellation, logger));

                plannedTasks.Add(task);
                if (namesToReplace.Contains(output.Name))
                {
                    replacements[output.Name] = task;
                }
                else
                {
                    appended.Add(task);
                }
            }
        }

        /// <summary>
        /// 差し替えが1件も成立しないことを確かめ、成立しないと分かった候補を生成対象から外す。
        /// 1件でも成立する場合はfalse（再構築が走って同名シェイプが統合されるため、呼び出し側で中止する）。
        ///
        /// 差し替え候補はデルタを作れないことがあり、その場合は差し替えが起きないので
        /// 再構築も走らない。候補が残っているという理由だけで手続き的生成全体を諦めないよう、
        /// 実際に組み立てられるかを確かめる。元から同名シェイプが隣接するメッシュでしか
        /// 通らない経路のため、ここで先に組み立てを試すコストは許容する
        /// </summary>
        private static bool TryDropUnbuildableProceduralReplacements(
            ProceduralSource context,
            BlendShapeGenerationOptions options,
            List<(string arkitName, OutputBlendShape output)> outputsToGenerate,
            HashSet<string> namesToReplace)
        {
            foreach (var (arkitName, output) in outputsToGenerate)
            {
                if (namesToReplace.Contains(output.Name) &&
                    context.TryBuildDeltaVertices(arkitName, out _))
                {
                    return false;
                }
            }

            outputsToGenerate.RemoveAll(entry => namesToReplace.Contains(entry.output.Name));
            namesToReplace.Clear();
            return true;
        }

        private static void CollectCustomMappings(
            IMeshRepository sourceMesh,
            List<CustomBlendShapeMapping> customMappings,
            BlendShapeGenerationOptions options,
            Dictionary<string, int> existingShapes,
            HashSet<string> customMappedNames,
            List<PlannedBlendShape> plannedBlendShapes,
            IGenerationLogger logger)
        {
            foreach (var mapping in customMappings)
            {
                // 生成する名前として使うため、空白のみは未設定として扱う
                // （重複判定側も空白のみを無視するので、判定を素通りして生成されるのを防ぐ）
                if (mapping == null || !mapping.enabled || string.IsNullOrWhiteSpace(mapping.arkitName))
                {
                    continue;
                }

                if (mapping.sources == null || mapping.sources.Count == 0)
                {
                    continue;
                }

                customMappedNames.Add(mapping.arkitName);

                // ARKit名で書くときだけ、ソースに同名があれば計画の時点で除く。
                // ほかの種別では出力名が別になるため、既存との重なりは出力名へ展開した側で判定する
                if (SkipsExistingArkitName(options) &&
                    existingShapes.ContainsKey(mapping.arkitName) && !options.OverwriteExisting)
                {
                    Log(logger, options, $"Skip custom (exists): {mapping.arkitName}");
                    continue;
                }

                var sources = new List<(int index, float weight, BlendShapeSide side)>();
                foreach (var source in mapping.sources)
                {
                    if (source == null || string.IsNullOrEmpty(source.blendShapeName))
                    {
                        continue;
                    }

                    if (TryGetSourceIndex(existingShapes, sourceMesh, source.blendShapeName, out int srcIndex))
                    {
                        sources.Add((srcIndex, source.weight, source.side));
                    }
                    else
                    {
                        Log(logger, options, $"Warning: Source not found: {source.blendShapeName} for {mapping.arkitName}");
                    }
                }

                if (sources.Count == 0)
                {
                    Log(logger, options, $"Skip custom (no valid source): {mapping.arkitName}");
                    continue;
                }

                plannedBlendShapes.Add(new PlannedBlendShape(mapping.arkitName, sources, isCustom: true));
            }
        }

        private static void CollectAutoMappings(
            IMeshRepository sourceMesh,
            List<ARKitMapping> autoMappings,
            BlendShapeGenerationOptions options,
            Dictionary<string, int> existingShapes,
            HashSet<string> customMappedNames,
            HashSet<string> caseVariantKeys,
            List<PlannedBlendShape> plannedBlendShapes,
            IGenerationLogger logger)
        {
            var processedArkitNames = new HashSet<string>();

            foreach (var mapping in autoMappings)
            {
                if (mapping == null || string.IsNullOrEmpty(mapping.arkitName) || mapping.sources == null)
                {
                    continue;
                }

                if (customMappedNames.Contains(mapping.arkitName))
                {
                    Log(logger, options, $"Skip auto (custom defined): {mapping.arkitName}");
                    continue;
                }

                if (processedArkitNames.Contains(mapping.arkitName))
                {
                    Log(logger, options, $"Skip auto (already generated in this pass): {mapping.arkitName}");
                    continue;
                }

                if (UnifiedExpressionsOnlyTable.Contains(mapping.arkitName))
                {
                    // UE専用キーの自動マッピングは、呼び出し側が渡す一覧に入っていても設定がオフなら使わない
                    if (!options.GeneratesUnifiedExpressionsOnlyShapes)
                    {
                        continue;
                    }

                    if (caseVariantKeys.Contains(mapping.arkitName))
                    {
                        Log(logger, options, $"Skip auto (exists with different case): {mapping.arkitName}");
                        continue;
                    }
                }

                if (SkipsExistingArkitName(options) &&
                    existingShapes.ContainsKey(mapping.arkitName) && !options.OverwriteExisting)
                {
                    Log(logger, options, $"Skip auto (exists in source): {mapping.arkitName}");
                    continue;
                }

                var sources = FindAutoSources(mapping.sources, existingShapes, sourceMesh);
                if (sources.Count == 0)
                {
                    Log(logger, options, $"Skip auto (no source): {mapping.arkitName}");
                    continue;
                }

                var side = options.EnableLeftRightSplit ? mapping.side : BlendShapeSide.Both;
                var sourcesWithSide = sources.Select(s => (s.index, s.weight, side)).ToList();

                plannedBlendShapes.Add(new PlannedBlendShape(mapping.arkitName, sourcesWithSide));
                processedArkitNames.Add(mapping.arkitName);
            }
        }

        /// <summary>
        /// UE専用キーのうち、綴りの一致するシェイプキーは無いが、大文字小文字だけが違うシェイプキーがあるもの。
        /// UE専用キーを自動生成しない設定では空
        /// </summary>
        private static HashSet<string> FindUnifiedExpressionsOnlyCaseVariants(
            Dictionary<string, int> existingShapes,
            BlendShapeGenerationOptions options)
        {
            var result = new HashSet<string>();
            if (!options.GeneratesUnifiedExpressionsOnlyShapes)
            {
                return result;
            }

            var existingIgnoringCase = new HashSet<string>(existingShapes.Keys, StringComparer.OrdinalIgnoreCase);
            foreach (var keyName in UnifiedExpressionsOnlyBlendShapeNames.GetAll())
            {
                if (!existingShapes.ContainsKey(keyName) && existingIgnoringCase.Contains(keyName))
                {
                    result.Add(keyName);
                }
            }

            return result;
        }

        /// <summary>
        /// 手続き的生成の元になる検出結果。口領域と舌とで検出の方法もデルタの作り方も違うので、
        /// 書き込み計画へ加える処理からは「名前からデルタを作るもの」として同じに扱う
        /// </summary>
        private sealed class ProceduralSource
        {
            public delegate bool DeltaBuilder(string name, out Vector3[] deltaVertices);

            private readonly DeltaBuilder _build;

            /// <summary>上下分割の出力先に使う下唇側の割合。舌のように上下分割の無い領域ではnull</summary>
            public readonly float[] LowerRatios;

            private ProceduralSource(DeltaBuilder build, float[] lowerRatios)
            {
                _build = build;
                LowerRatios = lowerRatios;
            }

            public bool TryBuildDeltaVertices(string name, out Vector3[] deltaVertices)
            {
                return _build(name, out deltaVertices);
            }

            public static ProceduralSource FromMouthRegion(
                ProceduralMouthShapeGenerator.MouthRegionContext context,
                BlendShapeGenerationOptions options)
            {
                if (context == null)
                {
                    return null;
                }

                return new ProceduralSource(
                    (string name, out Vector3[] deltaVertices) =>
                        ProceduralMouthShapeGenerator.TryBuildDeltaVertices(context, name, options, out deltaVertices),
                    context.LowerRatios);
            }

            public static ProceduralSource FromTongue(
                ProceduralTongueShapeGenerator.TongueContext context,
                BlendShapeGenerationOptions options)
            {
                if (context == null)
                {
                    return null;
                }

                return new ProceduralSource(
                    (string name, out Vector3[] deltaVertices) =>
                        ProceduralTongueShapeGenerator.TryBuildDeltaVertices(context, name, options, out deltaVertices),
                    null);
            }
        }

        /// <summary>
        /// 舌の手続き的生成の対象にする正準名。舌のキーはすべてUE専用キーなので、UE専用キーの設定に従う
        /// </summary>
        private static List<string> ResolveProceduralTongueTargets(
            BlendShapeGenerationOptions options,
            HashSet<string> caseVariantKeys,
            IGenerationLogger logger)
        {
            var targets = new List<string>();
            if (!options.GeneratesUnifiedExpressionsOnlyShapes || !options.EnableProceduralUnifiedExpressionsOnlyShapes)
            {
                return targets;
            }

            foreach (var keyName in ProceduralTongueShapeGenerator.TargetShapeNames)
            {
                if (caseVariantKeys.Contains(keyName))
                {
                    Log(logger, options, $"Skip procedural (exists with different case): {keyName}");
                    continue;
                }

                targets.Add(keyName);
            }

            return targets;
        }

        /// <summary>
        /// 舌を出す変形から舌を検出する。舌を出すシェイプキーが無いメッシュではnull。
        ///
        /// 変形は、このビルドでTongueOutへ実際に書き込む計画の形を優先して使う。生成した舌のキーはTongueOutへ
        /// 足して使うので、同じ形を基準にしないと舌を出したときの向きがずれる。
        /// 収集した計画ではなく書き込む計画を見るのは、既存のTongueOutを上書きせずに残す場合、
        /// 見送られた計画の形ではなく残る側の形に合わせるため。書き込む計画が無ければ、既存のシェイプキーを使う
        /// </summary>
        private static ProceduralTongueShapeGenerator.TongueContext ResolveTongueContext(
            IMeshRepository sourceMesh,
            Dictionary<string, PlannedBlendShape> plannedByOutputName,
            Dictionary<string, int> existingShapes,
            BlendShapeGenerationOptions options)
        {
            var deltas = ResolveTongueOutDeltas(sourceMesh, plannedByOutputName, existingShapes, options);
            if (deltas == null)
            {
                return null;
            }

            return ProceduralTongueShapeGenerator.TryCreateContext(sourceMesh.GetVertices(), deltas, out var context)
                ? context
                : null;
        }

        private static Vector3[] ResolveTongueOutDeltas(
            IMeshRepository sourceMesh,
            Dictionary<string, PlannedBlendShape> plannedByOutputName,
            Dictionary<string, int> existingShapes,
            BlendShapeGenerationOptions options)
        {
            // 舌のキーはUE名で出すときだけ生成するので、相手になるのはUE名のTongueOut
            if (plannedByOutputName.TryGetValue(TongueOutUnifiedName, out var planned) &&
                planned.Sources != null &&
                HasBuildableSource(sourceMesh, planned.Sources))
            {
                // 舌の検出に要るのは動く範囲と形なので、ソースの左右の指定は反映し、生成強度は反映しない。
                // 左右の指定を落とすと、TongueOutでは動かない側の頂点まで舌に含めてしまう
                var vertices = sourceMesh.GetVertices();
                float blendWidth = Mathf.Max(0.0001f, options.BlendWidth);
                var sum = new Vector3[sourceMesh.VertexCount];
                var buffer = new Vector3[sourceMesh.VertexCount];
                foreach (var source in planned.Sources)
                {
                    if (!TryReadLastFrame(sourceMesh, source.index, buffer))
                    {
                        continue;
                    }

                    bool splitSide = options.EnableLeftRightSplit && source.side != BlendShapeSide.Both;
                    for (int i = 0; i < sum.Length; i++)
                    {
                        float weight = source.weight;
                        if (splitSide)
                        {
                            weight *= CalculateSideMultiplier(vertices[i].x, source.side, blendWidth);
                        }

                        sum[i] += buffer[i] * weight;
                    }
                }

                return sum;
            }

            int existingIndex = FindExistingTongueOutIndex(existingShapes);
            if (existingIndex < 0)
            {
                return null;
            }

            var deltas = new Vector3[sourceMesh.VertexCount];
            return TryReadLastFrame(sourceMesh, existingIndex, deltas) ? deltas : null;
        }

        private const string TongueOutArkitName = "tongueOut";
        private const string TongueOutUnifiedName = "TongueOut";

        /// <summary>
        /// 既存の舌を出すシェイプキー。綴りの一致を優先し、無ければ大文字小文字を無視して探す
        /// </summary>
        private static int FindExistingTongueOutIndex(Dictionary<string, int> existingShapes)
        {
            if (existingShapes.TryGetValue(TongueOutUnifiedName, out int index) ||
                existingShapes.TryGetValue(TongueOutArkitName, out index))
            {
                return index;
            }

            foreach (var pair in existingShapes)
            {
                if (string.Equals(pair.Key, TongueOutArkitName, StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Value;
                }
            }

            return -1;
        }

        private static bool TryReadLastFrame(IMeshRepository sourceMesh, int shapeIndex, Vector3[] deltaVertices)
        {
            if (shapeIndex < 0 || shapeIndex >= sourceMesh.BlendShapeCount)
            {
                return false;
            }

            int frameCount = sourceMesh.GetBlendShapeFrameCount(shapeIndex);
            if (frameCount == 0)
            {
                return false;
            }

            sourceMesh.GetBlendShapeFrameVertices(shapeIndex, frameCount - 1, deltaVertices, null, null);
            return true;
        }

        /// <summary>
        /// 手続き的生成の対象にする正準名。ARKit名とUE専用キーは別々の設定で決まる
        /// </summary>
        private static List<string> ResolveProceduralTargets(
            BlendShapeGenerationOptions options,
            HashSet<string> caseVariantKeys,
            IGenerationLogger logger)
        {
            var targets = new List<string>();
            if (options.EnableProceduralMouthShapes)
            {
                targets.AddRange(ProceduralMouthShapeGenerator.TargetShapeNames);
            }

            if (options.GeneratesUnifiedExpressionsOnlyShapes && options.EnableProceduralUnifiedExpressionsOnlyShapes)
            {
                foreach (var keyName in ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames)
                {
                    if (caseVariantKeys.Contains(keyName))
                    {
                        Log(logger, options, $"Skip procedural (exists with different case): {keyName}");
                        continue;
                    }

                    targets.Add(keyName);
                }
            }

            return targets;
        }

        /// <summary>
        /// 計画の段階でARKit名の既存シェイプキーを除くか。
        /// ARKit名で書くときは出力名が正準名と一致するので、ここで除けば出力名の判定と同じ結果になる。
        /// ほかの種別では出力名が別なので、ここで除くと出力名の生成まで止めてしまう
        /// </summary>
        /// <summary>
        /// v2のmouthCloseを、実際に使われるjawOpenの逆向きとして計画し直す。
        ///
        /// 対応表が返すmouthCloseは自動マッピングのjawOpenを逆にしたものなので、jawOpenが
        /// カスタムマッピングで作られるときや、メッシュに既にあるjawOpenをそのまま使うときは形が合わない。
        /// ここでは逆向きにする印だけを置き、相手は出力先を確定するときに決める（ResolveJawOpenInverses）
        /// </summary>
        private static void AlignMouthCloseWithJawOpen(
            BlendShapeGenerationOptions options,
            HashSet<string> customMappedNames,
            List<PlannedBlendShape> plannedBlendShapes)
        {
            const string mouthClose = ARKitMappingTableV2.MouthCloseName;

            // mouthCloseをカスタムマッピングで指定しているときは、利用者の指定をそのまま使う
            if (options.MappingVersion != AutoMappingVersion.V2 || customMappedNames.Contains(mouthClose))
            {
                return;
            }

            // メッシュに既にあるmouthCloseを変換元にする計画は、用意された形としてそのまま使う
            if (plannedBlendShapes.Exists(planned => planned.ArkitName == mouthClose && planned.IsConversion))
            {
                return;
            }

            plannedBlendShapes.RemoveAll(planned => planned.ArkitName == mouthClose);

            // 逆にする相手より後で出力先を決められるよう、末尾へ置く
            plannedBlendShapes.Add(new PlannedBlendShape(
                mouthClose,
                new List<(int index, float weight, BlendShapeSide side)>(),
                isJawOpenInverse: true));
        }

        /// <summary>
        /// mouthCloseの出力先ごとに、対になるjawOpenの出力先の逆向きの計画を返す
        /// （出力名がBothなら mouthClose は jawOpen の、MouthClosed は JawOpen の逆向き）。
        ///
        /// 相手は、その出力名へ今回書き込む計画があればそれ、無ければメッシュに既にある同名のシェイプキー。
        /// 後者は上書きOFFで残したものも、上書きONで作り直す元が無く残るものも含む。
        /// 既にある形は最終的な形なので、変換と同じく強度係数も打ち消しも掛けずに読む。
        /// 相手が1つも無ければnull
        /// </summary>
        private static List<PlannedBlendShape> ResolveJawOpenInverses(
            IMeshRepository sourceMesh,
            PlannedBlendShape planned,
            BlendShapeGenerationOptions options,
            Dictionary<string, int> existingShapes,
            Dictionary<string, PlannedBlendShape> plannedByOutputName)
        {
            var outputs = OutputBlendShapeNameTable.Resolve(planned.ArkitName, options.OutputNaming);
            var jawOpenOutputs = OutputBlendShapeNameTable.Resolve(
                ARKitMappingTableV2.MouthCloseSourceName, options.OutputNaming);

            var result = new List<PlannedBlendShape>();
            bool any = false;
            for (int i = 0; i < outputs.Count; i++)
            {
                PlannedBlendShape basePlan = null;
                if (i < jawOpenOutputs.Count)
                {
                    string jawOpenOutputName = jawOpenOutputs[i].Name;
                    if (!plannedByOutputName.TryGetValue(jawOpenOutputName, out basePlan) &&
                        TryGetSourceIndex(existingShapes, sourceMesh, jawOpenOutputName, out int existingIndex))
                    {
                        basePlan = new PlannedBlendShape(
                            jawOpenOutputName,
                            new List<(int index, float weight, BlendShapeSide side)> { (existingIndex, 1.0f, BlendShapeSide.Both) },
                            isConversion: true);
                    }

                    if (basePlan != null && !HasBuildableSource(sourceMesh, basePlan.Sources))
                    {
                        basePlan = null;
                    }
                }

                any |= basePlan != null;
                result.Add(basePlan != null
                    ? new PlannedBlendShape(planned.ArkitName, basePlan.Sources, inverseOf: basePlan)
                    : null);
            }

            return any ? result : null;
        }

        private static void Negate(Vector3[] deltas)
        {
            if (deltas == null)
            {
                return;
            }

            for (int i = 0; i < deltas.Length; i++)
            {
                deltas[i] = -deltas[i];
            }
        }

        private static bool SkipsExistingArkitName(BlendShapeGenerationOptions options)
        {
            return options.OutputNaming == BlendShapeNaming.ARKit;
        }

        private static List<(int index, float weight)> FindAutoSources(
            List<SourceMapping> sourceMappings,
            Dictionary<string, int> existingShapes,
            IMeshRepository sourceMesh)
        {
            var result = new List<(int index, float weight)>();

            foreach (var sourceMapping in sourceMappings)
            {
                if (sourceMapping == null || sourceMapping.names == null)
                {
                    continue;
                }

                foreach (var name in sourceMapping.names)
                {
                    if (TryGetSourceIndex(existingShapes, sourceMesh, name, out int srcIndex))
                    {
                        result.Add((srcIndex, sourceMapping.weight));
                        break;
                    }
                }
            }

            return result;
        }

        private static bool TryGetSourceIndex(
            Dictionary<string, int> existingShapes,
            IMeshRepository sourceMesh,
            string sourceName,
            out int srcIndex)
        {
            srcIndex = -1;
            if (string.IsNullOrEmpty(sourceName))
            {
                return false;
            }

            if (!existingShapes.TryGetValue(sourceName, out int index))
            {
                return false;
            }

            if (index < 0 || index >= sourceMesh.BlendShapeCount)
            {
                return false;
            }

            srcIndex = index;
            return true;
        }

        /// <summary>
        /// 合成に使えるソース（有効なインデックスで、フレームを1つ以上持つもの）があるか。
        /// デルタを読まずに判定できるため、BuildBlendShapeを走らせる前に生成の成否が分かる。
        /// BuildBlendShapeが「ソース0件」で失敗する条件と一致させること
        /// </summary>
        private static bool HasBuildableSource(
            IMeshRepository sourceMesh,
            List<(int index, float weight, BlendShapeSide side)> sources)
        {
            foreach (var source in sources)
            {
                if (source.index < 0 || source.index >= sourceMesh.BlendShapeCount)
                {
                    continue;
                }

                if (sourceMesh.GetBlendShapeFrameCount(source.index) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 既存シェイプキーを合成して生成するBlendShapeのデルタを組み立てる。メッシュへの書き込みは行わない。
        /// 生成できなかった場合はnull（HasBuildableSourceで事前に弾いていれば発生しない）
        /// </summary>
        private static BlendShapeData BuildBlendShape(
            IMeshRepository sourceMesh,
            PlannedBlendShape planned,
            string outputName,
            OutputMask mask,
            BlendShapeGenerationOptions options,
            MouthCancellationDelta cancellation,
            DeltaScratch scratch,
            IGenerationLogger logger)
        {
            if (planned.InverseOf != null)
            {
                // 相手の計画をこの出力先の名前と範囲で組み立て、全フレームを反転する
                var inverted = BuildBlendShape(
                    sourceMesh, planned.InverseOf, outputName, mask, options, cancellation, scratch, logger);
                if (inverted != null)
                {
                    foreach (var frame in inverted.Frames)
                    {
                        Negate(frame.DeltaVertices);
                        Negate(frame.DeltaNormals);
                        Negate(frame.DeltaTangents);
                    }
                }

                return inverted;
            }

            if (planned.IsConversion)
            {
                return BuildConversionBlendShape(sourceMesh, planned, outputName, mask, options, logger);
            }

            int vertexCount = sourceMesh.VertexCount;
            var deltaVertices = new Vector3[vertexCount];
            var deltaNormals = new Vector3[vertexCount];
            var deltaTangents = new Vector3[vertexCount];
            var vertices = sourceMesh.GetVertices();

            int sourceCount = 0;
            float blendWidth = Mathf.Max(0.0001f, options.BlendWidth);

            foreach (var (index, weight, side) in planned.Sources)
            {
                if (index < 0 || index >= sourceMesh.BlendShapeCount)
                {
                    continue;
                }

                int frameCount = sourceMesh.GetBlendShapeFrameCount(index);
                if (frameCount == 0)
                {
                    continue;
                }

                var srcDeltaV = scratch.SourceVertices;
                var srcDeltaN = scratch.SourceNormals;
                var srcDeltaT = scratch.SourceTangents;

                int targetFrame = frameCount - 1;
                sourceMesh.GetBlendShapeFrameVertices(index, targetFrame, srcDeltaV, srcDeltaN, srcDeltaT);

                float adjustedWeight = weight * options.IntensityMultiplier;
                if (!planned.IsCustom)
                {
                    adjustedWeight *= options.GetAutoMappingScale(
                        planned.ArkitName,
                        sourceMesh.GetBlendShapeName(index));
                }

                for (int i = 0; i < vertexCount; i++)
                {
                    float sideMultiplier = 1.0f;
                    if (options.EnableLeftRightSplit && side != BlendShapeSide.Both)
                    {
                        sideMultiplier = CalculateSideMultiplier(vertices[i].x, side, blendWidth);
                    }

                    if (sideMultiplier > 0.0f)
                    {
                        float finalWeight = adjustedWeight * sideMultiplier;
                        deltaVertices[i] += srcDeltaV[i] * finalWeight;
                        deltaNormals[i] += srcDeltaN[i] * finalWeight;
                        deltaTangents[i] += srcDeltaT[i] * finalWeight;
                    }
                }

                sourceCount++;
            }

            if (sourceCount == 0)
            {
                return null;
            }

            // 打ち消しのみのBlendShapeを作らないよう、ソースから生成できた場合だけ焼き込む
            if (cancellation != null && cancellation.AppliesTo(planned.ArkitName))
            {
                for (int i = 0; i < vertexCount; i++)
                {
                    deltaVertices[i] += cancellation.DeltaVertices[i];
                    deltaNormals[i] += cancellation.DeltaNormals[i];
                    deltaTangents[i] += cancellation.DeltaTangents[i];
                }

                Log(logger, options, $"Applied cancellation: {planned.ArkitName}");
            }

            // 出力先の範囲（左右・上下）は、打ち消しまで足し終えた形に対して切り出す。
            // 先に切り出すと、分割した出力先を足し合わせても元の形に戻らなくなる
            ApplyOutputMask(mask, deltaVertices, deltaNormals, deltaTangents);

            Log(logger, options, $"Generated: {outputName} from {sourceCount} source(s)");
            return new BlendShapeData(
                outputName,
                new List<BlendShapeFrameData>
                {
                    new BlendShapeFrameData(100f, deltaVertices, deltaNormals, deltaTangents),
                });
        }

        /// <summary>
        /// 既存ARKitシェイプキーを出力名へ複写する。
        /// 形を変えない複写なので、全フレームをウェイトごと写し、強度係数と打ち消しは適用しない
        /// （元のシェイプキーが既に最終的な形で、打ち消しも焼き込み済みでありうる）。
        /// 出力先の範囲（左右・上下）だけを各フレームに掛ける
        /// </summary>
        private static BlendShapeData BuildConversionBlendShape(
            IMeshRepository sourceMesh,
            PlannedBlendShape planned,
            string outputName,
            OutputMask mask,
            BlendShapeGenerationOptions options,
            IGenerationLogger logger)
        {
            int vertexCount = sourceMesh.VertexCount;
            var frames = new List<BlendShapeFrameData>();

            foreach (var (index, _, _) in planned.Sources)
            {
                if (index < 0 || index >= sourceMesh.BlendShapeCount)
                {
                    continue;
                }

                int frameCount = sourceMesh.GetBlendShapeFrameCount(index);
                for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
                {
                    var deltaVertices = new Vector3[vertexCount];
                    var deltaNormals = new Vector3[vertexCount];
                    var deltaTangents = new Vector3[vertexCount];
                    sourceMesh.GetBlendShapeFrameVertices(index, frameIndex, deltaVertices, deltaNormals, deltaTangents);
                    ApplyOutputMask(mask, deltaVertices, deltaNormals, deltaTangents);

                    frames.Add(new BlendShapeFrameData(
                        sourceMesh.GetBlendShapeFrameWeight(index, frameIndex),
                        deltaVertices,
                        deltaNormals,
                        deltaTangents));
                }

                break;
            }

            if (frames.Count == 0)
            {
                return null;
            }

            Log(logger, options, $"Converted: {outputName} from existing {planned.ArkitName} ({frames.Count} frame(s))");
            return new BlendShapeData(outputName, frames);
        }

        /// <summary>
        /// 手続き的生成のデルタを組み立てる。検出した領域から生成できなかった場合はnull
        /// </summary>
        private static BlendShapeData BuildProceduralBlendShape(
            ProceduralSource context,
            string arkitName,
            string outputName,
            OutputMask mask,
            BlendShapeGenerationOptions options,
            MouthCancellationDelta cancellation,
            IGenerationLogger logger)
        {
            if (!context.TryBuildDeltaVertices(arkitName, out var deltaVertices))
            {
                return null;
            }

            // 手続き的生成は平行移動のみのため、打ち消しを焼き込まない限り法線・接線のデルタは不要
            Vector3[] deltaNormals = null;
            Vector3[] deltaTangents = null;
            if (cancellation != null && cancellation.AppliesTo(arkitName))
            {
                deltaNormals = new Vector3[deltaVertices.Length];
                deltaTangents = new Vector3[deltaVertices.Length];
                for (int i = 0; i < deltaVertices.Length; i++)
                {
                    deltaVertices[i] += cancellation.DeltaVertices[i];
                    deltaNormals[i] = cancellation.DeltaNormals[i];
                    deltaTangents[i] = cancellation.DeltaTangents[i];
                }

                Log(logger, options, $"Applied cancellation (procedural): {arkitName}");
            }

            ApplyOutputMask(mask, deltaVertices, deltaNormals, deltaTangents);

            Log(logger, options, $"Generated (procedural): {outputName}");
            return new BlendShapeData(
                outputName,
                new List<BlendShapeFrameData>
                {
                    new BlendShapeFrameData(100f, deltaVertices, deltaNormals, deltaTangents),
                });
        }

        /// <summary>
        /// 組み立て終えたデルタに出力先の範囲を掛ける。範囲の指定が無ければ何もしない
        /// </summary>
        private static void ApplyOutputMask(
            OutputMask mask,
            Vector3[] deltaVertices,
            Vector3[] deltaNormals,
            Vector3[] deltaTangents)
        {
            if (mask == null || mask.IsIdentity)
            {
                return;
            }

            for (int i = 0; i < deltaVertices.Length; i++)
            {
                float multiplier = mask.Multiplier(i);
                if (Mathf.Approximately(multiplier, 1f))
                {
                    continue;
                }

                deltaVertices[i] *= multiplier;
                if (deltaNormals != null)
                {
                    deltaNormals[i] *= multiplier;
                }

                if (deltaTangents != null)
                {
                    deltaTangents[i] *= multiplier;
                }
            }
        }

        private static void AppendBlendShape(IMeshRepository mesh, BlendShapeData shape)
        {
            foreach (var frame in shape.Frames)
            {
                mesh.AddBlendShapeFrame(
                    shape.Name,
                    frame.Weight,
                    frame.DeltaVertices,
                    frame.DeltaNormals,
                    frame.DeltaTangents);
            }
        }

        /// <summary>
        /// 左右分割時の頂点ごとの適用係数を算出する（中央付近はblendWidthの範囲でグラデーション）
        /// </summary>
        internal static float CalculateSideMultiplier(float vertexX, BlendShapeSide side, float blendWidth)
        {
            if (side == BlendShapeSide.LeftOnly)
            {
                if (vertexX > blendWidth)
                {
                    return 0.0f;
                }

                if (vertexX > -blendWidth)
                {
                    return (blendWidth - vertexX) / (blendWidth * 2.0f);
                }

                return 1.0f;
            }

            if (side == BlendShapeSide.RightOnly)
            {
                if (vertexX < -blendWidth)
                {
                    return 0.0f;
                }

                if (vertexX < blendWidth)
                {
                    return (vertexX + blendWidth) / (blendWidth * 2.0f);
                }

                return 1.0f;
            }

            return 1.0f;
        }

        /// <summary>
        /// メッシュ上の既存BlendShape名を集める。
        /// 空名シェイプは生成・置き換えの対象にならないため含めない（保持自体は再構築側で担保する）。
        /// </summary>
        private static HashSet<string> GetExistingBlendShapeNames(IMeshRepository mesh)
        {
            var result = new HashSet<string>();
            if (mesh == null)
            {
                return result;
            }

            for (int i = 0; i < mesh.BlendShapeCount; i++)
            {
                var shapeName = mesh.GetBlendShapeName(i);
                if (!string.IsNullOrEmpty(shapeName))
                {
                    result.Add(shapeName);
                }
            }

            return result;
        }

        /// <summary>
        /// 確定した差し替え・追加をメッシュへ書き込み、実際に書き込めたARKit名を返す。
        /// 差し替えと追加は1回の再構築でまとめて行う（差し替えが無ければ再構築自体を行わない）。
        /// </summary>
        private static HashSet<string> WriteBlendShapes(
            IMeshRepository targetMesh,
            IMeshRepository sourceMesh,
            bool targetIsSourceCopy,
            Dictionary<string, BlendShapeBuildTask> replacements,
            List<BlendShapeBuildTask> appended,
            BlendShapeGenerationOptions options,
            IGenerationLogger logger)
        {
            var writtenNames = new HashSet<string>();

            if (replacements.Count > 0 && ReferenceEquals(sourceMesh, targetMesh))
            {
                // 対象メッシュ自身がソースを兼ねる場合、再構築のClearBlendShapesでソースのデルタも消える。
                // 組み立てを書き込み直前まで遅らせると読み直せなくなるため、ここで先に確定させる
                // （抱えるメモリは生成シェイプ数分に戻るが、この経路を通るのは複製を渡さない呼び出しだけ）
                foreach (var task in replacements.Values)
                {
                    task.Materialize();
                }

                foreach (var task in appended)
                {
                    task.Materialize();
                }
            }

            if (replacements.Count > 0)
            {
                RebuildWithReplacements(
                    targetMesh,
                    sourceMesh,
                    targetIsSourceCopy,
                    replacements,
                    writtenNames,
                    options,
                    logger);
            }

            foreach (var task in appended)
            {
                var built = task.Build();
                if (built == null)
                {
                    continue;
                }

                AppendBlendShape(targetMesh, built);
                writtenNames.Add(built.Name);
            }

            return writtenNames;
        }

        /// <summary>
        /// 差し替え対象のBlendShapeを、その場で新しいデルタへ置き換える（ClearBlendShapes後に全体を再構築する）。
        ///
        /// 削除して末尾へ追加し直すのではなく元の位置へ書き戻すのは、削除で空いた隙間によって
        /// 同名シェイプが隣接するのを防ぐため。AddBlendShapeFrameは名前をキーにするうえ、
        /// 同名シェイプのフレームウェイトは昇順でなければならないため、同名シェイプが隣接すると
        /// 後続の同一ウェイトのフレームが追加されずデルタが失われる。
        /// 並びを変えないので、隣接が新たに生じることはない。
        /// （元から同名が隣接しているメッシュは、呼び出し前にFindAdjacentDuplicateNameで弾いている）
        ///
        /// 同じ名前のシェイプが複数ある場合は、そのすべてを置き換える。
        ///
        /// 差し替えないシェイプのデルタは再構築元から1シェイプずつ読み直し、
        /// 差し替えるシェイプのデルタもこの時点で組み立てる。どちらも書き込んだ端から捨てられるため、
        /// 一度に確保するデルタは頂点数のオーダーに収まる。
        /// </summary>
        private static void RebuildWithReplacements(
            IMeshRepository targetMesh,
            IMeshRepository sourceMesh,
            bool targetIsSourceCopy,
            Dictionary<string, BlendShapeBuildTask> replacements,
            HashSet<string> writtenNames,
            BlendShapeGenerationOptions options,
            IGenerationLogger logger)
        {
            // ClearBlendShapes後は対象メッシュから元のデルタを読めないため、読み直す先を先に決める。
            // 複製元が使えるならメモリを増やさずに済み、使えない場合だけ対象メッシュの内容を退避する。
            // 複製ではなく対象そのものを渡された場合は、読み直す前に消えてしまうので退避側へ落とす
            bool canReadFromSource = targetIsSourceCopy
                && !ReferenceEquals(sourceMesh, targetMesh)
                && HasSameBlendShapeLayout(sourceMesh, targetMesh);
            var origin = canReadFromSource
                ? (IBlendShapeOrigin)new MeshBlendShapeOrigin(sourceMesh)
                : CaptureBlendShapes(targetMesh);

            // 同名シェイプが複数ある場合は同じデルタを各位置へ書く。
            // 最後の1つを書き終えるまでだけ保持し、それ以外は書き込んだ端から解放する
            var remainingOccurrences = CountReplacementOccurrences(origin, replacements);
            var builtByName = new Dictionary<string, BlendShapeData>();

            var replacedNames = new HashSet<string>();
            var replacedProceduralNames = new HashSet<string>();

            int vertexCount = targetMesh.VertexCount;
            var frameVertices = new Vector3[vertexCount];
            var frameNormals = new Vector3[vertexCount];
            var frameTangents = new Vector3[vertexCount];

            int blendShapeCount = origin.BlendShapeCount;
            targetMesh.ClearBlendShapes();

            for (int shapeIndex = 0; shapeIndex < blendShapeCount; shapeIndex++)
            {
                string shapeName = origin.GetBlendShapeName(shapeIndex);

                // 空名シェイプは生成・照合の対象外だが、メッシュのデータとしては保持する
                // （ここで積み直さないと、ClearBlendShapes後の再構築で黙って消える）
                if (!string.IsNullOrEmpty(shapeName) &&
                    replacements.TryGetValue(shapeName, out var task) &&
                    TryTakeReplacement(task, shapeName, remainingOccurrences, builtByName, out var built))
                {
                    AppendBlendShape(targetMesh, built);
                    writtenNames.Add(shapeName);
                    (task.IsProcedural ? replacedProceduralNames : replacedNames).Add(shapeName);
                    continue;
                }

                int frameCount = origin.GetBlendShapeFrameCount(shapeIndex);
                for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
                {
                    origin.GetBlendShapeFrameVertices(
                        shapeIndex,
                        frameIndex,
                        frameVertices,
                        frameNormals,
                        frameTangents);

                    targetMesh.AddBlendShapeFrame(
                        shapeName,
                        origin.GetBlendShapeFrameWeight(shapeIndex, frameIndex),
                        frameVertices,
                        frameNormals,
                        frameTangents);
                }
            }

            if (replacedNames.Count > 0)
            {
                Log(logger, options, $"Replaced existing blendshapes: {string.Join(", ", replacedNames.OrderBy(name => name))}");
            }

            if (replacedProceduralNames.Count > 0)
            {
                Log(logger, options, $"Replaced existing blendshapes (procedural): {string.Join(", ", replacedProceduralNames.OrderBy(name => name))}");
            }
        }

        /// <summary>
        /// 差し替えるデルタを取り出す。組み立てに失敗した場合はfalse（元のシェイプをそのまま残す）。
        /// 同名シェイプが残っている間だけ組み立て結果を保持し、最後の1つを渡したら手放す
        /// </summary>
        private static bool TryTakeReplacement(
            BlendShapeBuildTask task,
            string shapeName,
            Dictionary<string, int> remainingOccurrences,
            Dictionary<string, BlendShapeData> builtByName,
            out BlendShapeData built)
        {
            if (!builtByName.TryGetValue(shapeName, out built))
            {
                built = task.Build();
            }

            int remaining = remainingOccurrences[shapeName] - 1;
            remainingOccurrences[shapeName] = remaining;

            if (built == null)
            {
                return false;
            }

            if (remaining > 0)
            {
                builtByName[shapeName] = built;
            }
            else
            {
                builtByName.Remove(shapeName);
            }

            return true;
        }

        private static Dictionary<string, int> CountReplacementOccurrences(
            IBlendShapeOrigin origin,
            Dictionary<string, BlendShapeBuildTask> replacements)
        {
            var occurrences = new Dictionary<string, int>();
            for (int shapeIndex = 0; shapeIndex < origin.BlendShapeCount; shapeIndex++)
            {
                string shapeName = origin.GetBlendShapeName(shapeIndex);
                if (string.IsNullOrEmpty(shapeName) || !replacements.ContainsKey(shapeName))
                {
                    continue;
                }

                occurrences.TryGetValue(shapeName, out int count);
                occurrences[shapeName] = count + 1;
            }

            return occurrences;
        }

        /// <summary>
        /// 対象メッシュのBlendShapeをメモリへ退避する。
        /// 全シェイプ分のデルタを抱えるため、複製元から読み直せない場合のフォールバックに限る
        /// </summary>
        private static IBlendShapeOrigin CaptureBlendShapes(IMeshRepository mesh)
        {
            int vertexCount = mesh.VertexCount;
            int blendShapeCount = mesh.BlendShapeCount;
            var shapes = new List<BlendShapeData>(blendShapeCount);

            for (int shapeIndex = 0; shapeIndex < blendShapeCount; shapeIndex++)
            {
                int frameCount = mesh.GetBlendShapeFrameCount(shapeIndex);
                var frames = new List<BlendShapeFrameData>(frameCount);

                for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
                {
                    var deltaVertices = new Vector3[vertexCount];
                    var deltaNormals = new Vector3[vertexCount];
                    var deltaTangents = new Vector3[vertexCount];

                    mesh.GetBlendShapeFrameVertices(
                        shapeIndex,
                        frameIndex,
                        deltaVertices,
                        deltaNormals,
                        deltaTangents);

                    frames.Add(new BlendShapeFrameData(
                        mesh.GetBlendShapeFrameWeight(shapeIndex, frameIndex),
                        deltaVertices,
                        deltaNormals,
                        deltaTangents));
                }

                shapes.Add(new BlendShapeData(mesh.GetBlendShapeName(shapeIndex), frames));
            }

            return new BufferedBlendShapeOrigin(shapes);
        }

        /// <summary>
        /// 2つのメッシュのBlendShapeの並び（頂点数・シェイプ名・フレーム構成）が一致するか。
        /// デルタは読まないため、頂点数に比例したコストはかからない
        /// </summary>
        private static bool HasSameBlendShapeLayout(IMeshRepository a, IMeshRepository b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            if (a.VertexCount != b.VertexCount || a.BlendShapeCount != b.BlendShapeCount)
            {
                return false;
            }

            for (int shapeIndex = 0; shapeIndex < a.BlendShapeCount; shapeIndex++)
            {
                if (!string.Equals(a.GetBlendShapeName(shapeIndex), b.GetBlendShapeName(shapeIndex)))
                {
                    return false;
                }

                int frameCount = a.GetBlendShapeFrameCount(shapeIndex);
                if (frameCount != b.GetBlendShapeFrameCount(shapeIndex))
                {
                    return false;
                }

                for (int frameIndex = 0; frameIndex < frameCount; frameIndex++)
                {
                    if (!Mathf.Approximately(
                            a.GetBlendShapeFrameWeight(shapeIndex, frameIndex),
                            b.GetBlendShapeFrameWeight(shapeIndex, frameIndex)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// 再構築したときに統合されてしまう同名シェイプ（隣り合う同名の並び）を探す。
        /// 見つからなければnull。空名も統合の対象になるため同様に扱う。
        ///
        /// 元から同名シェイプが隣接しているメッシュ（FBXインポート等、AddBlendShapeFrameを
        /// 経由せずに作られたもの）だけは再構築でデータを失うため、書き込み前に判定する
        /// </summary>
        private static string FindAdjacentDuplicateName(IMeshRepository mesh)
        {
            for (int shapeIndex = 1; shapeIndex < mesh.BlendShapeCount; shapeIndex++)
            {
                if (string.Equals(mesh.GetBlendShapeName(shapeIndex - 1), mesh.GetBlendShapeName(shapeIndex)))
                {
                    return mesh.GetBlendShapeName(shapeIndex);
                }
            }

            return null;
        }

        private static void Log(IGenerationLogger logger, BlendShapeGenerationOptions options, string message)
        {
            if (logger != null && options != null && options.Debug)
            {
                logger.Debug(message);
            }
        }
    }
}
