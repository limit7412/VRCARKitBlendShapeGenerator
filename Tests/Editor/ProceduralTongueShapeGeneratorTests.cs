using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// 舌の手続き的生成の検証。
    ///
    /// 舌を出すシェイプキーからの舌の検出、キーごとの動く向き、生成エンジンでの設定による切り替えと
    /// 舌を出す変形の選び方を対象にする
    /// </summary>
    public class ProceduralTongueShapeGeneratorTests
    {
        // 舌を模した角柱（左右2 × 上下2）を前後3段に並べ、顎の頂点と離れた頂点を1つずつ足した構成。
        // 舌を出す変形は根元の段を動かさず、中ほどの段を半分、舌先の段を最大に前へ出す
        private const float HalfWidth = 0.01f;
        private const float HalfThickness = 0.002f;
        private const float SegmentLength = 0.01f;
        private const float TongueOutDistance = 0.02f;

        private const int RootLeftUpper = 0;
        private const int MiddleLeftUpper = 4;
        private const int TipLeftUpper = 8;
        private const int TipRightUpper = 9;
        private const int TipLeftLower = 10;
        private const int JawVertexIndex = 12;
        private const int OutsideVertexIndex = 13;

        // 舌を出した姿勢では、中ほどの段と舌先の段が TongueOutDistance / 2 だけ余計に離れる
        private const float ExpectedLength = SegmentLength + (TongueOutDistance * 0.5f);

        // 静止姿勢の舌先（Z = SegmentLength * 2）より前へ出た部分を曲げる。このメッシュでは中ほどの段がちょうど境目になる
        private const float ExpectedBendLength = TongueOutDistance;

        private static Vector3[] TongueVertices()
        {
            var vertices = new List<Vector3>();
            for (int segment = 0; segment < 3; segment++)
            {
                float z = segment * SegmentLength;
                vertices.Add(new Vector3(-HalfWidth, HalfThickness, z));
                vertices.Add(new Vector3(HalfWidth, HalfThickness, z));
                vertices.Add(new Vector3(-HalfWidth, -HalfThickness, z));
                vertices.Add(new Vector3(HalfWidth, -HalfThickness, z));
            }

            vertices.Add(new Vector3(0f, -0.05f, 0.03f));
            vertices.Add(new Vector3(0f, 0.5f, 0f));
            return vertices.ToArray();
        }

        private static Vector3[] TongueOutDeltas(Vector3 direction)
        {
            var deltas = new Vector3[TongueVertices().Length];
            for (int segment = 0; segment < 3; segment++)
            {
                for (int i = 0; i < 4; i++)
                {
                    deltas[(segment * 4) + i] = direction * (TongueOutDistance * segment * 0.5f);
                }
            }

            // 舌を出すシェイプキーが口も開ける場合を模して、顎を少し下げる
            deltas[JawVertexIndex] = Vector3.down * (TongueOutDistance * 0.5f);
            return deltas;
        }

        private static FakeMeshRepository TongueMesh(string tongueOutName = "tongueOut")
        {
            return new FakeMeshRepository(TongueVertices())
                .AddShape(tongueOutName, TongueOutDeltas(Vector3.forward));
        }

        private static BlendShapeGenerationOptions CreateOptions(
            BlendShapeNaming naming = BlendShapeNaming.UnifiedExpressions,
            bool generateUnifiedExpressionsOnly = true,
            bool procedural = true,
            float intensity = 1.0f)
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
                ProceduralMouthIntensity = intensity,
            };
        }

        private static ProceduralTongueShapeGenerator.TongueContext CreateContext()
        {
            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(
                    TongueVertices(), TongueOutDeltas(Vector3.forward), out var context),
                Is.True,
                "テストメッシュから舌を検出できていない");
            return context;
        }

        private static Vector3[] BuildDeltas(string keyName, BlendShapeGenerationOptions options = null)
        {
            Assert.That(
                ProceduralTongueShapeGenerator.TryBuildDeltaVertices(
                    CreateContext(), keyName, options ?? CreateOptions(), out var deltas),
                Is.True,
                keyName + " を生成できていない");
            return deltas;
        }

        [Test]
        public void TargetShapeNames_AreUnifiedExpressionsOnlyTongueKeys()
        {
            Assert.That(
                ProceduralTongueShapeGenerator.TargetShapeNames,
                Is.EquivalentTo(UnifiedExpressionsOnlyBlendShapeNames.Tongue));
            Assert.That(ProceduralTongueShapeGenerator.TargetShapeNames, Is.Unique);
        }

        [Test]
        public void TryCreateContext_DetectsOnlyTheVerticesMovedForward()
        {
            var context = CreateContext();

            Assert.That(context.Weights[TipLeftUpper], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(context.Weights[MiddleLeftUpper], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(context.Weights[RootLeftUpper], Is.EqualTo(0f));

            // 顎は同じシェイプキーで動くが、前へは出ないので舌に含めない
            Assert.That(context.Weights[JawVertexIndex], Is.EqualTo(0f));
            Assert.That(context.Weights[OutsideVertexIndex], Is.EqualTo(0f));
        }

        [Test]
        public void TryCreateContext_MeasuresTheTongueInTheExtendedPose()
        {
            var context = CreateContext();

            Assert.That(context.Length, Is.EqualTo(ExpectedLength).Within(0.00001f));
            Assert.That(context.BendLength, Is.EqualTo(ExpectedBendLength).Within(0.00001f));
            Assert.That(context.Width, Is.EqualTo(HalfWidth * 2f).Within(0.00001f));
            Assert.That(context.TipRatios[TipLeftUpper], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(context.TipRatios[MiddleLeftUpper], Is.EqualTo(0f).Within(0.0001f));
            Assert.That(context.LateralRatios[TipLeftUpper], Is.EqualTo(-1f).Within(0.0001f));
            Assert.That(context.LateralRatios[TipRightUpper], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(context.Heights[TipLeftUpper], Is.EqualTo(HalfThickness).Within(0.00001f));
            Assert.That(context.Heights[TipLeftLower], Is.EqualTo(-HalfThickness).Within(0.00001f));
        }

        // 前後4段の舌が、根元の段を残してそのまま前へ滑り出る形
        private static void SlidingTongue(float slide, out Vector3[] vertices, out Vector3[] tongueOut)
        {
            var vertexList = new List<Vector3>();
            var deltaList = new List<Vector3>();
            for (int segment = 0; segment < 4; segment++)
            {
                foreach (float x in new[] { -HalfWidth, HalfWidth })
                {
                    vertexList.Add(new Vector3(x, 0f, segment * SegmentLength));
                    deltaList.Add(segment == 0 ? Vector3.zero : Vector3.forward * slide);
                }
            }

            vertices = vertexList.ToArray();
            tongueOut = deltaList.ToArray();
        }

        [Test]
        public void TryBuildDeltaVertices_BendsOnlyThePartOutsideTheMouth()
        {
            // 舌を出しても静止姿勢の舌先（Z = 0.03）より前へ出ない段は口の中に残るので、動かさない
            const float slide = 0.015f;
            SlidingTongue(slide, out var vertices, out var tongueOut);

            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(vertices, tongueOut, out var context),
                Is.True);
            Assert.That(context.BendLength, Is.EqualTo(slide).Within(0.00001f));

            Assert.That(
                ProceduralTongueShapeGenerator.TryBuildDeltaVertices(
                    context, "TongueUp", CreateOptions(), out var deltas),
                Is.True);

            // 段ごとの出た位置は Z = 0.025、0.035、0.045。口の位置（0.03）より手前の段は動かない
            Assert.That(deltas[2], Is.EqualTo(Vector3.zero), "口の中に残る段");
            Assert.That(deltas[6].y, Is.EqualTo(slide * 0.5f).Within(0.00001f), "舌先の段");
            Assert.That(deltas[4].y, Is.GreaterThan(0f), "口から出た途中の段");
            Assert.That(deltas[4].y, Is.LessThan(deltas[6].y * 0.2f), "舌先ほど大きく動く");
        }

        [Test]
        public void TryCreateContext_UsesTheFrontHalf_WhenTheTongueBarelyLeavesTheMouth()
        {
            // 舌を出す量が舌の長さに比べて小さい形では、口の位置を決められないので舌先側の半分を曲げる
            SlidingTongue(0.001f, out var vertices, out var tongueOut);

            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(vertices, tongueOut, out var context),
                Is.True);
            Assert.That(context.BendLength, Is.EqualTo(context.Length * 0.5f).Within(0.00001f));
        }

        [Test]
        public void TryCreateContext_Fails_WhenTheShapeMovesNothing()
        {
            var vertices = TongueVertices();

            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(vertices, new Vector3[vertices.Length], out _),
                Is.False);
            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(vertices, new Vector3[vertices.Length - 1], out _),
                Is.False);
        }

        [Test]
        public void TryCreateContext_Fails_WhenNothingMovesForward()
        {
            // 前へ出る頂点が無い形では、一緒に下がる顎を舌から区別できないので検出しない
            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(
                    TongueVertices(), TongueOutDeltas(Vector3.down), out _),
                Is.False);
        }

        [Test]
        public void TryCreateContext_ExcludesTheJaw_WhenTheTongueGoesDiagonallyDown()
        {
            // 斜め下へ出る舌でも前方成分で測るので、同じく下へ動く顎は舌に含めない
            var direction = new Vector3(0f, -2f, 1f).normalized;

            Assert.That(
                ProceduralTongueShapeGenerator.TryCreateContext(
                    TongueVertices(), TongueOutDeltas(direction), out var context),
                Is.True);
            Assert.That(context.Weights[TipLeftUpper], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(context.Weights[RootLeftUpper], Is.EqualTo(0f));
            Assert.That(context.Weights[JawVertexIndex], Is.EqualTo(0f));
        }

        // アバターは+Zを向いている前提。左は X < 0 側
        [TestCase("TongueUp", 0f, 1f)]
        [TestCase("TongueDown", 0f, -1f)]
        [TestCase("TongueLeft", -1f, 0f)]
        [TestCase("TongueRight", 1f, 0f)]
        public void TryBuildDeltaVertices_MovesTheTip_InTheExpectedDirection(
            string keyName,
            float expectedSignX,
            float expectedSignY)
        {
            var deltas = BuildDeltas(keyName);

            float expected = ExpectedBendLength * 0.5f;
            Assert.That(deltas[TipLeftUpper].x, Is.EqualTo(expectedSignX * expected).Within(0.00001f), keyName + " X");
            Assert.That(deltas[TipLeftUpper].y, Is.EqualTo(expectedSignY * expected).Within(0.00001f), keyName + " Y");
            Assert.That(deltas[TipLeftUpper].z, Is.EqualTo(0f).Within(0.00001f), keyName + " Z");
            Assert.That(deltas[TipRightUpper], Is.EqualTo(deltas[TipLeftUpper]), keyName + " 左右で同じ");
        }

        [Test]
        public void TryBuildDeltaVertices_KeepsTheRootAndOtherVertices([ValueSource(nameof(TargetNames))] string keyName)
        {
            var deltas = BuildDeltas(keyName);

            Assert.That(deltas[RootLeftUpper], Is.EqualTo(Vector3.zero), keyName);
            Assert.That(deltas[JawVertexIndex], Is.EqualTo(Vector3.zero), keyName);
            Assert.That(deltas[OutsideVertexIndex], Is.EqualTo(Vector3.zero), keyName);
            Assert.That(deltas[TipLeftUpper].magnitude, Is.GreaterThan(0.0001f), keyName);
        }

        private static IEnumerable<string> TargetNames() => ProceduralTongueShapeGenerator.TargetShapeNames;

        [Test]
        public void TongueRoll_LiftsTheEdges_TowardTheCenter()
        {
            var deltas = BuildDeltas("TongueRoll");

            Assert.That(deltas[TipLeftUpper].y, Is.GreaterThan(0f));
            Assert.That(deltas[TipRightUpper].y, Is.GreaterThan(0f));
            Assert.That(deltas[TipLeftUpper].x, Is.GreaterThan(0f));
            Assert.That(deltas[TipRightUpper].x, Is.LessThan(0f));
        }

        [Test]
        public void TongueBendDownAndCurlUp_BendTheTip_InOppositeDirections()
        {
            var bendDown = BuildDeltas("TongueBendDown");
            var curlUp = BuildDeltas("TongueCurlUp");

            Assert.That(bendDown[TipLeftUpper].y, Is.LessThan(0f));
            Assert.That(curlUp[TipLeftUpper].y, Is.GreaterThan(0f));

            // どちらも舌先を巻き込むので、舌先は奥へ引かれる
            Assert.That(bendDown[TipLeftUpper].z, Is.LessThan(0f));
            Assert.That(curlUp[TipLeftUpper].z, Is.LessThan(0f));
        }

        [Test]
        public void TongueSquishAndFlat_ChangeWidthAndThickness_InOppositeDirections()
        {
            var squish = BuildDeltas("TongueSquish");
            var flat = BuildDeltas("TongueFlat");

            // 左上の頂点: Squishは中心へ寄って厚くなり、Flatは外へ広がって薄くなる
            Assert.That(squish[TipLeftUpper].x, Is.GreaterThan(0f));
            Assert.That(squish[TipLeftUpper].y, Is.GreaterThan(0f));
            Assert.That(flat[TipLeftUpper].x, Is.LessThan(0f));
            Assert.That(flat[TipLeftUpper].y, Is.LessThan(0f));
            Assert.That(squish[TipLeftLower].y, Is.LessThan(0f));
        }

        [Test]
        public void TongueTwist_RotatesTheTip_AroundTheCenterLine()
        {
            var twistRight = BuildDeltas("TongueTwistRight");
            var twistLeft = BuildDeltas("TongueTwistLeft");

            // 後ろから見て時計回り（Right）なら、左の縁が上がり右の縁が下がる
            Assert.That(twistRight[TipLeftUpper].y, Is.GreaterThan(0f));
            Assert.That(twistRight[TipRightUpper].y, Is.LessThan(0f));
            Assert.That(twistLeft[TipLeftUpper].y, Is.LessThan(0f));
            Assert.That(twistLeft[TipRightUpper].y, Is.GreaterThan(0f));
        }

        [Test]
        public void TryBuildDeltaVertices_ScalesWithTheProceduralIntensity()
        {
            var full = BuildDeltas("TongueUp");
            var half = BuildDeltas("TongueUp", CreateOptions(intensity: 0.5f));

            Assert.That(half[TipLeftUpper].y, Is.EqualTo(full[TipLeftUpper].y * 0.5f).Within(0.000001f));
        }

        [Test]
        public void TryBuildDeltaVertices_Fails_ForNamesOutsideTheTargets()
        {
            Assert.That(
                ProceduralTongueShapeGenerator.TryBuildDeltaVertices(
                    CreateContext(), "TongueOut", CreateOptions(), out _),
                Is.False);
            Assert.That(
                ProceduralTongueShapeGenerator.TryBuildDeltaVertices(
                    CreateContext(), "TongueUp", CreateOptions(intensity: 0f), out _),
                Is.False);
        }

        [Test]
        public void Generate_AddsTongueShapes_FromTheExistingTongueOut()
        {
            var source = TongueMesh();
            var target = TongueMesh();

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, CreateOptions(), null);

            Assert.That(result.GeneratedShapes, Is.SupersetOf(ProceduralTongueShapeGenerator.TargetShapeNames));
            Assert.That(
                target.FindShape("TongueUp").Frames[0].DeltaVertices[TipLeftUpper].y,
                Is.EqualTo(ExpectedBendLength * 0.5f).Within(0.00001f));
        }

        [Test]
        public void Generate_AddsTongueShapes_FromTheUnifiedExpressionsTongueOut()
        {
            var source = TongueMesh("TongueOut");
            var target = TongueMesh("TongueOut");

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, CreateOptions(), null);

            Assert.That(result.GeneratedShapes, Is.EquivalentTo(ProceduralTongueShapeGenerator.TargetShapeNames));
        }

        [Test]
        public void Generate_AddsTongueShapes_FromTheAutoMappedTongueOut()
        {
            var source = TongueMesh("べー");
            var target = TongueMesh("べー");

            var result = BlendShapeGenerationEngine.Generate(
                source, target, null, ARKitMappingTable.GetMappings(), CreateOptions(), null);

            Assert.That(result.GeneratedShapes, Contains.Item("TongueOut"));
            Assert.That(result.GeneratedShapes, Is.SupersetOf(ProceduralTongueShapeGenerator.TargetShapeNames));
        }

        [Test]
        public void Generate_AddsTongueShapes_FromTheCustomMappedTongueOut()
        {
            var source = TongueMesh("my_tongue");
            var target = TongueMesh("my_tongue");
            var customMappings = new List<CustomBlendShapeMapping>
            {
                new CustomBlendShapeMapping
                {
                    arkitName = "tongueOut",
                    enabled = true,
                    sources = new List<BlendShapeSource>
                    {
                        new BlendShapeSource { blendShapeName = "my_tongue", weight = 1.0f },
                    },
                },
            };

            var result = BlendShapeGenerationEngine.Generate(
                source, target, customMappings, null, CreateOptions(), null);

            Assert.That(result.GeneratedShapes, Is.SupersetOf(ProceduralTongueShapeGenerator.TargetShapeNames));
        }

        [Test]
        public void Generate_ExcludesTheUnmappedSide_WhenTheTongueOutSourceIsOneSided()
        {
            var source = TongueMesh("my_tongue");
            var target = TongueMesh("my_tongue");
            var customMappings = new List<CustomBlendShapeMapping>
            {
                new CustomBlendShapeMapping
                {
                    arkitName = "tongueOut",
                    enabled = true,
                    sources = new List<BlendShapeSource>
                    {
                        new BlendShapeSource
                        {
                            blendShapeName = "my_tongue",
                            weight = 1.0f,
                            side = BlendShapeSide.LeftOnly,
                        },
                    },
                },
            };

            // 左右の境界のブレンド帯を、テストメッシュの舌の幅より十分に狭くする
            var options = CreateOptions();
            options.BlendWidth = 0.001f;

            var result = BlendShapeGenerationEngine.Generate(source, target, customMappings, null, options, null);

            // TongueOutで動くのは左側（X < 0）の頂点だけになる。テストメッシュの左側は幅を持たない1列なので、
            // 右側を舌に含めなければ舌の幅を測れず、舌のキーは生成されない
            Assert.That(result.GeneratedShapes, Contains.Item("TongueOut"));
            Assert.That(
                result.GeneratedShapes.Intersect(ProceduralTongueShapeGenerator.TargetShapeNames),
                Is.Empty);
        }

        [Test]
        public void Generate_UsesTheExistingTongueOut_WhenTheAutoMappedOneIsNotWritten()
        {
            // 既存のTongueOutを上書きしないときは、見送られる「べー」ではなく残る側の形から舌を検出する。
            // 「べー」は離れた頂点だけを前へ出すので、こちらを使うと舌の頂点が動かない
            var other = new Vector3[TongueVertices().Length];
            other[OutsideVertexIndex] = Vector3.forward * TongueOutDistance;
            var source = TongueMesh("TongueOut").AddShape("べー", other);
            var target = TongueMesh("TongueOut").AddShape("べー", other);

            var result = BlendShapeGenerationEngine.Generate(
                source, target, null, ARKitMappingTable.GetMappings(), CreateOptions(), null);

            Assert.That(result.GeneratedShapes, Has.No.Member("TongueOut"));
            var tongueUp = target.FindShape("TongueUp").Frames[0].DeltaVertices;
            Assert.That(tongueUp[TipLeftUpper].y, Is.EqualTo(ExpectedBendLength * 0.5f).Within(0.00001f));
            Assert.That(tongueUp[OutsideVertexIndex], Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Generate_SkipsTongueShapes_WithoutATongueOutShape()
        {
            var source = TongueMesh("vrc.v_aa");
            var target = TongueMesh("vrc.v_aa");

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, CreateOptions(), null);

            Assert.That(
                result.GeneratedShapes.Intersect(ProceduralTongueShapeGenerator.TargetShapeNames),
                Is.Empty);
        }

        [TestCase(BlendShapeNaming.UnifiedExpressions, false, true)]
        [TestCase(BlendShapeNaming.UnifiedExpressions, true, false)]
        [TestCase(BlendShapeNaming.ARKit, true, true)]
        public void Generate_SkipsTongueShapes_WhenTheSettingsAreOff(
            BlendShapeNaming naming,
            bool generateUnifiedExpressionsOnly,
            bool procedural)
        {
            var source = TongueMesh();
            var target = TongueMesh();

            var result = BlendShapeGenerationEngine.Generate(
                source,
                target,
                null,
                null,
                CreateOptions(naming, generateUnifiedExpressionsOnly, procedural),
                null);

            Assert.That(
                result.GeneratedShapes.Intersect(ProceduralTongueShapeGenerator.TargetShapeNames),
                Is.Empty);
        }

        [Test]
        public void Generate_KeepsExistingTongueShapes()
        {
            var existing = Enumerable.Repeat(Vector3.up, TongueVertices().Length).ToArray();
            var source = TongueMesh().AddShape("TongueUp", existing).AddShape("tonguedown", existing);
            var target = TongueMesh().AddShape("TongueUp", existing).AddShape("tonguedown", existing);

            var result = BlendShapeGenerationEngine.Generate(source, target, null, null, CreateOptions(), null);

            // 同名の既存シェイプキーは上書きせず、大文字小文字だけが違う名前で既にあるキーも重ねて生成しない
            Assert.That(result.GeneratedShapes, Has.No.Member("TongueUp"));
            Assert.That(result.GeneratedShapes, Has.No.Member("TongueDown"));
            Assert.That(result.GeneratedShapes, Contains.Item("TongueLeft"));
            Assert.That(target.CountShapes("TongueUp"), Is.EqualTo(1));
        }

        [Test]
        public void Summary_MarksTongueKeys_AsProceduralFromTongueOut()
        {
            var entries = AutoMappingSummary.Build()
                .SelectMany(category => category.Entries)
                .ToDictionary(entry => entry.ArkitName);

            foreach (var name in ProceduralTongueShapeGenerator.TargetShapeNames)
            {
                Assert.That(entries.ContainsKey(name), Is.True, name);
                Assert.That(entries[name].HasProceduralFallback, Is.True, name);
                Assert.That(entries[name].ProceduralUsesTongueOut, Is.True, name);
            }

            Assert.That(entries["JawBackward"].ProceduralUsesTongueOut, Is.False);
        }
    }
}
