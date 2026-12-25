using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// ARKitに対応する形が無いUnified Expressionsのキー（UE専用キー）の生成の検証。
    ///
    /// 名前の一覧とSetの対応表の整合、「UE専用シェイプキーを追加で生成する」の設定による切り替え、
    /// 自動マッピング、手続き的生成、カスタムマッピングとの優先順位を対象にする
    /// </summary>
    public class UnifiedExpressionsOnlyTests
    {
        // 口領域を模した直方体（左右2 × 上下2 × 前後2）に、口から離れた頂点を1つ足した構成。
        // 左右の頂点は口領域の端（口角）に当たる
        private const float SideX = 0.05f;
        private const float UpperY = 0.01f;
        private const float LowerY = -0.01f;
        private const int RegionVertexCount = 8;
        private const int OutsideVertexIndex = 8;

        private static Vector3[] MouthVertices() => new[]
        {
            new Vector3(-SideX, UpperY, 0.05f),
            new Vector3(SideX, UpperY, 0.05f),
            new Vector3(-SideX, LowerY, 0.05f),
            new Vector3(SideX, LowerY, 0.05f),
            new Vector3(-SideX, UpperY, 0f),
            new Vector3(SideX, UpperY, 0f),
            new Vector3(-SideX, LowerY, 0f),
            new Vector3(SideX, LowerY, 0f),
            new Vector3(0f, 0.5f, 0f),
        };

        private static Vector3[] RegionDeltas(Vector3 delta)
        {
            var deltas = new Vector3[MouthVertices().Length];
            for (int i = 0; i < RegionVertexCount; i++)
            {
                deltas[i] = delta;
            }

            return deltas;
        }

        private static Vector3[] UniformDeltas(Vector3 delta)
        {
            return Enumerable.Repeat(delta, MouthVertices().Length).ToArray();
        }

        private static FakeMeshRepository MouthMesh()
        {
            return new FakeMeshRepository(MouthVertices())
                .AddShape("vrc.v_aa", RegionDeltas(Vector3.down * 0.02f));
        }

        private static BlendShapeGenerationOptions CreateOptions(
            BlendShapeNaming naming,
            bool generateUnifiedExpressionsOnly = true,
            bool procedural = true)
        {
            return new BlendShapeGenerationOptions
            {
                IntensityMultiplier = 1.0f,
                EnableLeftRightSplit = true,
                BlendWidth = 0.02f,
                OutputNaming = naming,
                GenerateUnifiedExpressionsOnlyShapes = generateUnifiedExpressionsOnly,
                EnableProceduralMouthShapes = procedural,
                EnableProceduralUnifiedExpressionsOnlyShapes = procedural,
                ProceduralMouthIntensity = 1.0f,
            };
        }

        private static List<CustomBlendShapeMapping> CustomMapping(string name, string sourceName)
        {
            return new List<CustomBlendShapeMapping>
            {
                new CustomBlendShapeMapping
                {
                    arkitName = name,
                    enabled = true,
                    sources = new List<BlendShapeSource>
                    {
                        new BlendShapeSource { blendShapeName = sourceName, weight = 1.0f },
                    },
                },
            };
        }

        [Test]
        public void Names_MatchTheSetKeysWithoutArkitCandidates()
        {
            var keysWithoutCandidates = FaceTrackingBlendshapesSetTable.GetKeyNames()
                .Where(keyName => FaceTrackingBlendshapesSetTable.GetCandidates(keyName).Count == 1)
                .ToArray();

            Assert.That(UnifiedExpressionsOnlyBlendShapeNames.GetAll(), Has.Length.EqualTo(34));
            Assert.That(UnifiedExpressionsOnlyBlendShapeNames.GetAll(), Is.EquivalentTo(keysWithoutCandidates));
            Assert.That(UnifiedExpressionsOnlyBlendShapeNames.GetAll(), Is.Unique);
        }

        [Test]
        public void Names_DoNotCollideWithArkitNames()
        {
            // 変換表がARKit名として扱うと、UE名へ変換されて別の名前で出力されてしまう
            Assert.That(
                UnifiedExpressionsOnlyBlendShapeNames.GetAll().Intersect(ARKitBlendShapeNames.GetAll()),
                Is.Empty);

            foreach (var name in UnifiedExpressionsOnlyBlendShapeNames.GetAll())
            {
                var outputs = OutputBlendShapeNameTable.Resolve(name, BlendShapeNaming.Both);
                Assert.That(outputs.Select(output => output.Name), Is.EqualTo(new[] { name }), name);
            }
        }

        [Test]
        public void Table_TargetsOnlyUnifiedExpressionsOnlyNames()
        {
            foreach (var mapping in UnifiedExpressionsOnlyTable.GetMappings())
            {
                Assert.That(UnifiedExpressionsOnlyTable.Contains(mapping.arkitName), Is.True, mapping.arkitName);
            }

            foreach (var name in ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames)
            {
                Assert.That(UnifiedExpressionsOnlyTable.Contains(name), Is.True, name);
            }
        }

        [TestCase(BlendShapeNaming.ARKit, true, false)]
        [TestCase(BlendShapeNaming.UnifiedExpressions, true, true)]
        [TestCase(BlendShapeNaming.Both, true, true)]
        [TestCase(BlendShapeNaming.UnifiedExpressions, false, false)]
        [TestCase(BlendShapeNaming.Both, false, false)]
        public void GetAutoMappings_AddsUnifiedExpressionsOnlyMappings_OnlyWhenEnabled(
            BlendShapeNaming naming,
            bool generate,
            bool expected)
        {
            var names = UnifiedExpressionsOnlyTable.GetAutoMappings(naming, generate)
                .Select(mapping => mapping.arkitName)
                .ToArray();

            Assert.That(names.Contains("EyeConstrictLeft"), Is.EqualTo(expected));
            Assert.That(names, Contains.Item("eyeBlinkLeft"));
        }

        [Test]
        public void Generate_MapsPupilShapes_SplitIntoLeftAndRight()
        {
            var source = MouthMesh().AddShape("瞳小", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("瞳小", UniformDeltas(Vector3.up));

            var result = BlendShapeGenerationEngine.Generate(
                source,
                target,
                null,
                UnifiedExpressionsOnlyTable.GetMappings(),
                CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false),
                null);

            Assert.That(result.GeneratedShapes, Is.EquivalentTo(new[] { "EyeConstrictLeft", "EyeConstrictRight" }));

            // 左右分割の規約（LeftOnly = X < 0 側を残す）に従う
            var left = target.FindShape("EyeConstrictLeft").Frames[0].DeltaVertices;
            var right = target.FindShape("EyeConstrictRight").Frames[0].DeltaVertices;
            Assert.That(left[0], Is.EqualTo(Vector3.up));
            Assert.That(left[1], Is.EqualTo(Vector3.zero));
            Assert.That(right[0], Is.EqualTo(Vector3.zero));
            Assert.That(right[1], Is.EqualTo(Vector3.up));
        }

        [Test]
        public void Generate_ScalesPupilShapes_ByTheirOwnIntensity()
        {
            // 縮小と拡大は別々の強さを持ち、全体の強度と掛け合わせる
            var source = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("瞳大", UniformDeltas(Vector3.down));
            var target = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("瞳大", UniformDeltas(Vector3.down));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.IntensityMultiplier = 0.5f;
            options.PupilConstrictIntensity = 0.4f;
            options.PupilDilationIntensity = 0.8f;

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(), options, null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.up * 0.2f);
            AssertDelta(target, "EyeConstrictRight", 1, Vector3.up * 0.2f);
            AssertDelta(target, "EyeDilationLeft", 0, Vector3.down * 0.4f);
            AssertDelta(target, "EyeDilationRight", 1, Vector3.down * 0.4f);
        }

        private static PupilSourceSettings PupilOnly(string constrictSource = null, string dilationSource = null)
        {
            return new PupilSourceSettings
            {
                UsePupilOnlyShapes = true,
                ConstrictSource = constrictSource,
                DilationSource = dilationSource,
            };
        }

        [Test]
        public void Generate_PrefersPupilOnlyShape_OverWholeIrisShape()
        {
            // 黒目のシェイプキーを持つアバターの多くは「瞳小」も持つ。並びの後ろにある黒目のものを選ぶ
            var source = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.right));
            var target = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.right));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly();

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.right);
            AssertDelta(target, "EyeConstrictRight", 1, Vector3.right);
        }

        [Test]
        public void Generate_UsesWholeIrisShape_WhenPupilOnlyShapesAreNotUsed()
        {
            var source = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.right));
            var target = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.right));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.up);
        }

        [Test]
        public void Generate_FallsBackToWholeIrisShape_WhenTheMeshHasNoPupilOnlyShape()
        {
            var source = MouthMesh().AddShape("瞳大", UniformDeltas(Vector3.down));
            var target = MouthMesh().AddShape("瞳大", UniformDeltas(Vector3.down));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly();

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeDilationLeft", 0, Vector3.down);
        }

        [Test]
        public void Generate_UsesTheSpecifiedPupilShape_BeforeTheCommonNames()
        {
            var source = MouthMesh()
                .AddShape("eye_pupil_big", UniformDeltas(Vector3.right))
                .AddShape("my_pupil", UniformDeltas(Vector3.forward));
            var target = MouthMesh()
                .AddShape("eye_pupil_big", UniformDeltas(Vector3.right))
                .AddShape("my_pupil", UniformDeltas(Vector3.forward));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly(dilationSource: "my_pupil");

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeDilationLeft", 0, Vector3.forward);
        }

        [Test]
        public void Generate_SearchesTheCommonNames_WhenTheSpecifiedPupilShapeIsMissing()
        {
            var source = MouthMesh().AddShape("eye_pupil_big", UniformDeltas(Vector3.right));
            var target = MouthMesh().AddShape("eye_pupil_big", UniformDeltas(Vector3.right));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly(dilationSource: "renamed_away");

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeDilationLeft", 0, Vector3.right);
        }

        [Test]
        public void Generate_ScalesPupilOnlyShapes_ByTheirOwnIntensity()
        {
            // 黒目だけのシェイプキーと虹彩ごとのシェイプキーは、同じ割合でも見た目の変化が違うので強さを分ける
            var source = MouthMesh()
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.up))
                .AddShape("瞳大", UniformDeltas(Vector3.down));
            var target = MouthMesh()
                .AddShape("eye_pupil_small", UniformDeltas(Vector3.up))
                .AddShape("瞳大", UniformDeltas(Vector3.down));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly();
            options.PupilOnlyConstrictIntensity = 0.5f;
            options.PupilConstrictIntensity = 0.3f;
            options.PupilOnlyDilationIntensity = 0.5f;
            options.PupilDilationIntensity = 0.3f;

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.up * 0.5f);
            AssertDelta(target, "EyeDilationLeft", 0, Vector3.down * 0.3f);
        }

        [Test]
        public void Generate_ScalesTheSpecifiedPupilShape_ByThePupilOnlyIntensity()
        {
            var source = MouthMesh().AddShape("my_pupil", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("my_pupil", UniformDeltas(Vector3.up));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly(constrictSource: "my_pupil");
            options.PupilOnlyConstrictIntensity = 0.5f;
            options.PupilConstrictIntensity = 0.3f;

            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.up * 0.5f);
        }

        [Test]
        public void ResolvePupilSource_FindsThePupilOnlyShape_EvenWhenAWholeIrisShapeExists()
        {
            var resolution = UnifiedExpressionsOnlyTable.ResolvePupilSource(
                new[] { "瞳小", "eye_pupil_small", "eye_pupil_big" }, PupilOnly(), constrict: true);

            Assert.That(resolution.Name, Is.EqualTo("eye_pupil_small"));
            Assert.That(resolution.Kind, Is.EqualTo(PupilSourceKind.PupilOnly));
        }

        [Test]
        public void ResolvePupilSource_ReportsTheWholeIrisShape_WhenThereIsNoPupilOnlyShape()
        {
            var resolution = UnifiedExpressionsOnlyTable.ResolvePupilSource(
                new[] { "瞳小", "瞳大" }, PupilOnly(), constrict: false);

            Assert.That(resolution.Name, Is.EqualTo("瞳大"));
            Assert.That(resolution.Kind, Is.EqualTo(PupilSourceKind.WholeIris));
        }

        [Test]
        public void ResolvePupilSource_ReportsNone_WhenTheMeshHasNoSourceShape()
        {
            var resolution = UnifiedExpressionsOnlyTable.ResolvePupilSource(
                new[] { "まばたき" }, PupilOnly(), constrict: true);

            Assert.That(resolution.Name, Is.Null);
            Assert.That(resolution.Kind, Is.EqualTo(PupilSourceKind.None));
        }

        [Test]
        public void ResolvePupilSource_MatchesTheShapeTheEngineUses()
        {
            // インスペクタの表示と実際の生成が食い違うと、表示を信じた利用者が指定を誤る
            var source = MouthMesh()
                .AddShape("瞳大", UniformDeltas(Vector3.down))
                .AddShape("pupil_big", UniformDeltas(Vector3.right));
            var target = MouthMesh()
                .AddShape("瞳大", UniformDeltas(Vector3.down))
                .AddShape("pupil_big", UniformDeltas(Vector3.right));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilSources = PupilOnly();

            var resolution = UnifiedExpressionsOnlyTable.ResolvePupilSource(
                new[] { "vrc.v_aa", "瞳大", "pupil_big" }, options.PupilSources, constrict: false);
            BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(options.PupilSources), options, null);

            Assert.That(resolution.Name, Is.EqualTo("pupil_big"));
            AssertDelta(target, "EyeDilationLeft", 0, Vector3.right);
        }

        [Test]
        public void GetMappings_WithoutPupilOnlyShapes_KeepsTheNamesFromBeforeTheSetting()
        {
            var constrict = UnifiedExpressionsOnlyTable.GetMappings()
                .First(mapping => mapping.arkitName == "EyeConstrictLeft");

            Assert.That(
                constrict.sources[0].names,
                Is.EqualTo(new[] { "瞳小", "瞳孔小", "瞳縮小", "pupil_small", "Pupil_Small", "PupilSmall" }));
        }

        [Test]
        public void Generate_PupilIntensity_DoesNotScaleOtherShapes()
        {
            var source = MouthMesh().AddShape("まばたき", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("まばたき", UniformDeltas(Vector3.up));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilConstrictIntensity = 0.4f;
            options.PupilDilationIntensity = 0.4f;

            BlendShapeGenerationEngine.Generate(
                source,
                target,
                null,
                UnifiedExpressionsOnlyTable.GetAutoMappings(BlendShapeNaming.UnifiedExpressions, true),
                options,
                null);

            AssertDelta(target, "EyeClosedLeft", 0, Vector3.up);
        }

        [Test]
        public void Generate_PupilIntensity_DoesNotScaleCustomMappedPupilShape()
        {
            // カスタムマッピングは利用者が重みを決めた形なので、強さを掛けない
            var source = MouthMesh().AddShape("custom", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("custom", UniformDeltas(Vector3.up));
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false);
            options.PupilConstrictIntensity = 0.4f;

            BlendShapeGenerationEngine.Generate(
                source,
                target,
                CustomMapping("EyeConstrictLeft", "custom"),
                UnifiedExpressionsOnlyTable.GetMappings(),
                options,
                null);

            AssertDelta(target, "EyeConstrictLeft", 0, Vector3.up);
        }

        private static void AssertDelta(FakeMeshRepository mesh, string shapeName, int vertexIndex, Vector3 expected)
        {
            var shape = mesh.FindShape(shapeName);
            Assert.That(shape, Is.Not.Null, shapeName);

            var actual = shape.Frames[0].DeltaVertices[vertexIndex];
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(1e-5f), $"{shapeName}: {actual}");
        }

        [TestCase(BlendShapeNaming.ARKit, true)]
        [TestCase(BlendShapeNaming.UnifiedExpressions, false)]
        [TestCase(BlendShapeNaming.Both, false)]
        public void Generate_DoesNotGenerateUnifiedExpressionsOnlyShapes_WhenDisabled(
            BlendShapeNaming naming,
            bool generate)
        {
            // 呼び出し側がUE専用キーの自動マッピングを渡しても、設定が働かないあいだは使わない
            var source = MouthMesh().AddShape("瞳小", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("瞳小", UniformDeltas(Vector3.up));
            var options = CreateOptions(naming, generate);
            options.EnableProceduralMouthShapes = false;

            var result = BlendShapeGenerationEngine.Generate(
                source, target, null, UnifiedExpressionsOnlyTable.GetMappings(), options, null);

            Assert.That(result.GeneratedShapes, Is.Empty);
        }

        [Test]
        public void Generate_WritesProceduralUnifiedExpressionsOnlyShapes()
        {
            var source = MouthMesh();
            var target = MouthMesh();
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions);
            options.EnableProceduralMouthShapes = false;

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, options, null);

            Assert.That(
                result.GeneratedShapes,
                Is.EquivalentTo(ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames));

            foreach (var name in ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames)
            {
                var deltas = target.FindShape(name).Frames[0].DeltaVertices;
                Assert.That(deltas[OutsideVertexIndex], Is.EqualTo(Vector3.zero), name + " が口領域の外を動かしている");
            }
        }

        [Test]
        public void Generate_WritesEachUnifiedExpressionsOnlyKeyOnce_WithBothNaming()
        {
            var source = MouthMesh();
            var target = MouthMesh();
            var options = CreateOptions(BlendShapeNaming.Both);
            options.EnableProceduralMouthShapes = false;

            BlendShapeGenerationEngine.Generate(source, target, null, null, options, null);

            foreach (var name in ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames)
            {
                Assert.That(target.CountShapes(name), Is.EqualTo(1), name);
            }
        }

        [Test]
        public void Generate_SkipsProceduralUnifiedExpressionsOnlyShapes_WhenProceduralIsOff()
        {
            var source = MouthMesh();
            var target = MouthMesh();

            var result = BlendShapeGenerationEngine.Generate(
                source, target, null, null, CreateOptions(BlendShapeNaming.UnifiedExpressions, procedural: false), null);

            Assert.That(result.GeneratedShapes, Is.Empty);
        }

        [Test]
        public void Generate_KeepsArkitProceduralShapesOff_WhenOnlyUnifiedExpressionsOnlyProceduralIsOn()
        {
            // コンポーネントを介さずUE専用キーだけを書き足す経路の設定
            var source = MouthMesh();
            var target = MouthMesh();
            var options = CreateOptions(BlendShapeNaming.UnifiedExpressions);
            options.EnableProceduralMouthShapes = false;

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, options, null);

            Assert.That(result.GeneratedShapes, Has.No.Member("JawForward"));
            Assert.That(result.GeneratedShapes, Has.No.Member("MouthUpperLeft"));
        }

        // アバターは+Zを向いている前提。Left は X < 0 側で、口の中心（X=0）へ寄せると +X へ動く
        [TestCase("JawBackward", 2, 0f, -1f)]
        [TestCase("MouthUpperDeepenLeft", 0, 0f, -1f)]
        [TestCase("MouthUpperDeepenRight", 1, 0f, -1f)]
        [TestCase("MouthTightenerLeft", 0, 1f, 0f)]
        [TestCase("MouthTightenerRight", 1, -1f, 0f)]
        [TestCase("LipSuckCornerLeft", 0, 1f, -1f)]
        [TestCase("LipSuckCornerRight", 1, -1f, -1f)]
        public void Generate_MovesProceduralShapes_InTheExpectedDirection(
            string name,
            int vertexIndex,
            float expectedSignX,
            float expectedSignZ)
        {
            var source = MouthMesh();
            var target = MouthMesh();

            BlendShapeGenerationEngine.Generate(
                source, target, null, null, CreateOptions(BlendShapeNaming.UnifiedExpressions), null);

            var delta = target.FindShape(name).Frames[0].DeltaVertices[vertexIndex];
            Assert.That(Sign(delta.x), Is.EqualTo(expectedSignX), name + " X");
            Assert.That(Sign(delta.z), Is.EqualTo(expectedSignZ), name + " Z");
            Assert.That(delta.y, Is.EqualTo(0f).Within(0.000001f), name + " Y");
        }

        private static float Sign(float value)
        {
            if (Mathf.Abs(value) < 0.000001f)
            {
                return 0f;
            }

            return value > 0f ? 1f : -1f;
        }

        [Test]
        public void Generate_MovesOnlyOneSide_ForSidedProceduralShapes()
        {
            var source = MouthMesh();
            var target = MouthMesh();

            BlendShapeGenerationEngine.Generate(
                source, target, null, null, CreateOptions(BlendShapeNaming.UnifiedExpressions), null);

            var left = target.FindShape("MouthTightenerLeft").Frames[0].DeltaVertices;
            Assert.That(left[0].magnitude, Is.GreaterThan(0f));
            Assert.That(left[1], Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Generate_PrefersCustomMapping_OverAutoMappingAndProcedural()
        {
            var source = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("custom", UniformDeltas(Vector3.forward));
            var target = MouthMesh()
                .AddShape("瞳小", UniformDeltas(Vector3.up))
                .AddShape("custom", UniformDeltas(Vector3.forward));
            var customMappings = CustomMapping("EyeConstrictLeft", "custom");
            customMappings.AddRange(CustomMapping("JawBackward", "custom"));

            BlendShapeGenerationEngine.Generate(
                source,
                target,
                customMappings,
                UnifiedExpressionsOnlyTable.GetMappings(),
                CreateOptions(BlendShapeNaming.UnifiedExpressions),
                null);

            Assert.That(target.CountShapes("EyeConstrictLeft"), Is.EqualTo(1));
            Assert.That(target.CountShapes("JawBackward"), Is.EqualTo(1));
            Assert.That(
                target.FindShape("EyeConstrictLeft").Frames[0].DeltaVertices[OutsideVertexIndex],
                Is.EqualTo(Vector3.forward));
            Assert.That(
                target.FindShape("JawBackward").Frames[0].DeltaVertices[OutsideVertexIndex],
                Is.EqualTo(Vector3.forward));
        }

        [TestCase(BlendShapeNaming.ARKit, true)]
        [TestCase(BlendShapeNaming.ARKit, false)]
        [TestCase(BlendShapeNaming.UnifiedExpressions, false)]
        public void Generate_WritesCustomMappedUnifiedExpressionsOnlyShape_RegardlessOfTheSetting(
            BlendShapeNaming naming,
            bool generate)
        {
            var source = MouthMesh().AddShape("custom", UniformDeltas(Vector3.forward));
            var target = MouthMesh().AddShape("custom", UniformDeltas(Vector3.forward));

            var result = BlendShapeGenerationEngine.Generate(
                source,
                target,
                CustomMapping("CheekSuckLeft", "custom"),
                null,
                CreateOptions(naming, generate, procedural: false),
                null);

            Assert.That(result.GeneratedShapes, Is.EqualTo(new[] { "CheekSuckLeft" }));
        }

        [Test]
        public void Generate_KeepsExistingUnifiedExpressionsOnlyShape_WithoutOverwrite()
        {
            var source = MouthMesh().AddShape("JawBackward", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("JawBackward", UniformDeltas(Vector3.up));

            var result = BlendShapeGenerationEngine.Generate(
                source, target, null, null, CreateOptions(BlendShapeNaming.UnifiedExpressions), null);

            Assert.That(result.GeneratedShapes, Has.No.Member("JawBackward"));
            Assert.That(target.CountShapes("JawBackward"), Is.EqualTo(1));
            Assert.That(
                target.FindShape("JawBackward").Frames[0].DeltaVertices[OutsideVertexIndex],
                Is.EqualTo(Vector3.up));
        }

        [Test]
        public void Generate_SkipsKey_WhenShapeDifferingOnlyInCaseExists()
        {
            // 大文字小文字だけが違うシェイプキーはSetへそのまま割り当てるので、同じキーを重ねて生成しない
            var source = MouthMesh()
                .AddShape("jawBackward", UniformDeltas(Vector3.up))
                .AddShape("eyeconstrictleft", UniformDeltas(Vector3.up))
                .AddShape("瞳小", UniformDeltas(Vector3.up));
            var target = MouthMesh()
                .AddShape("jawBackward", UniformDeltas(Vector3.up))
                .AddShape("eyeconstrictleft", UniformDeltas(Vector3.up))
                .AddShape("瞳小", UniformDeltas(Vector3.up));

            var result = BlendShapeGenerationEngine.Generate(
                source,
                target,
                null,
                UnifiedExpressionsOnlyTable.GetMappings(),
                CreateOptions(BlendShapeNaming.UnifiedExpressions),
                null);

            Assert.That(result.GeneratedShapes, Has.No.Member("JawBackward"));
            Assert.That(result.GeneratedShapes, Has.No.Member("EyeConstrictLeft"));
            Assert.That(result.GeneratedShapes, Contains.Item("EyeConstrictRight"));
        }

        [Test]
        public void SetTable_AssignsCaseVariant_OnlyToUnifiedExpressionsOnlyKeys()
        {
            var keyNames = FaceTrackingBlendshapesSetTable.GetKeyNames().ToList();
            var meshNames = new[] { "jawBackward", "JAWOPEN" };

            var withoutOption = FaceTrackingBlendshapesSetTable.Build(meshNames, ignoreCase: false);
            var withOption = FaceTrackingBlendshapesSetTable.Build(
                meshNames,
                ignoreCase: false,
                ignoreCaseForUnifiedExpressionsOnly: true);

            int jawBackward = keyNames.IndexOf("JawBackward");
            int jawOpen = keyNames.IndexOf("JawOpen");
            Assert.That(withoutOption.BlendShapeNames[jawBackward], Is.Empty);
            Assert.That(withOption.BlendShapeNames[jawBackward], Is.EqualTo("jawBackward"));

            // ARKit名の候補を持つキーは、これまでどおり完全一致だけで割り当てる
            Assert.That(withOption.BlendShapeNames[jawOpen], Is.Empty);
        }

        [Test]
        public void SetTable_AssignsGeneratedUnifiedExpressionsOnlyShapes()
        {
            var source = MouthMesh().AddShape("瞳大", UniformDeltas(Vector3.up));
            var target = MouthMesh().AddShape("瞳大", UniformDeltas(Vector3.up));

            var result = BlendShapeGenerationEngine.Generate(
                source,
                target,
                null,
                UnifiedExpressionsOnlyTable.GetMappings(),
                CreateOptions(BlendShapeNaming.UnifiedExpressions),
                null);

            var keyNames = FaceTrackingBlendshapesSetTable.GetKeyNames().ToList();
            var plan = FaceTrackingBlendshapesSetTable.Build(result.ShapeIndices.Keys);
            foreach (var name in new[] { "EyeDilationLeft", "EyeDilationRight", "JawBackward", "MouthTightenerRight" })
            {
                Assert.That(plan.BlendShapeNames[keyNames.IndexOf(name)], Is.EqualTo(name));
            }
        }

        [Test]
        public void Options_FromComponent_CopiesTheSetting_AndFollowsProceduralMouth()
        {
            var gameObject = new GameObject("Generator");
            try
            {
                var component = gameObject.AddComponent<ARKitBlendShapeGeneratorComponent>();
                Assert.That(component.generateUnifiedExpressionsOnlyShapes, Is.False, "既定値はオフ");

                component.outputNaming = BlendShapeNaming.UnifiedExpressions;
                component.generateUnifiedExpressionsOnlyShapes = true;
                component.enableProceduralMouthShapes = true;
                var options = BlendShapeGenerationOptions.FromComponent(component);

                Assert.That(options.GenerateUnifiedExpressionsOnlyShapes, Is.True);
                Assert.That(options.GeneratesUnifiedExpressionsOnlyShapes, Is.True);
                Assert.That(options.EnableProceduralUnifiedExpressionsOnlyShapes, Is.True);
                Assert.That(options.ConvertExistingArkitShapes, Is.True);

                component.outputNaming = BlendShapeNaming.ARKit;
                Assert.That(
                    BlendShapeGenerationOptions.FromComponent(component).GeneratesUnifiedExpressionsOnlyShapes,
                    Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
