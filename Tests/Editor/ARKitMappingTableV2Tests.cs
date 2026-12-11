using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// 自動マッピング v2 の規則と、シェイプキー名への当て方を固定化する
    /// </summary>
    public class ARKitMappingTableV2Tests
    {
        /// <summary>
        /// エンジンと同じ規則で、実際に使われる定義だけを残す。
        /// 同じARKit名のうち、メッシュにあるシェイプキーを指す最初の定義が使われる
        /// </summary>
        private static List<ARKitMapping> Effective(List<ARKitMapping> mappings, IEnumerable<string> shapeNames)
        {
            var existing = new HashSet<string>(shapeNames.Where(name => !string.IsNullOrEmpty(name)));
            var seen = new HashSet<string>();
            var result = new List<ARKitMapping>();
            foreach (var mapping in mappings)
            {
                if (seen.Contains(mapping.arkitName) ||
                    !mapping.sources.Any(source => source.names.Any(existing.Contains)))
                {
                    continue;
                }

                seen.Add(mapping.arkitName);
                result.Add(mapping);
            }

            return result;
        }

        private static List<ARKitMapping> ResolveNames(params string[] shapeNames)
        {
            return Effective(ARKitMappingTableV2.Resolve(shapeNames), shapeNames);
        }

        private static List<ARKitMapping> ResolveMesh(FakeMeshRepository mesh)
        {
            return Effective(ARKitMappingTableV2.Resolve(mesh), mesh.Shapes.Select(shape => shape.Name));
        }

        private static ARKitMapping Find(List<ARKitMapping> mappings, string arkitName)
        {
            return mappings.FirstOrDefault(mapping => mapping.arkitName == arkitName);
        }

        private static void AssertSource(ARKitMapping mapping, string shapeName, float weight, BlendShapeSide side)
        {
            Assert.That(mapping, Is.Not.Null);
            Assert.That(mapping.sources, Has.Count.EqualTo(1));
            Assert.That(mapping.sources[0].names, Is.EqualTo(new[] { shapeName }));
            Assert.That(mapping.sources[0].weight, Is.EqualTo(weight).Within(1e-6f));
            Assert.That(mapping.side, Is.EqualTo(side));
        }

        [Test]
        public void Rules_AllArkitNamesAreKnown()
        {
            var known = new HashSet<string>(ARKitBlendShapeNames.GetAll());
            foreach (var mapping in ARKitMappingTableV2.GetMappingsForDisplay())
            {
                Assert.That(known, Does.Contain(mapping.arkitName));
            }
        }

        [Test]
        public void Normalize_IgnoresCaseAndSeparators()
        {
            Assert.That(ARKitMappingTableV2.Normalize("Mouth_Corner-Up. L"), Is.EqualTo("mouthcornerupl"));
            Assert.That(ARKitMappingTableV2.Normalize("まばたき"), Is.EqualTo("まばたき"));
            Assert.That(ARKitMappingTableV2.Normalize(null), Is.EqualTo(string.Empty));
        }

        [Test]
        public void Resolve_SplitsBothSidedShape_WhenNoPairExists()
        {
            var mappings = ResolveNames("まばたき");

            AssertSource(Find(mappings, "eyeBlinkLeft"), "まばたき", 1.0f, BlendShapeSide.LeftOnly);
            AssertSource(Find(mappings, "eyeBlinkRight"), "まばたき", 1.0f, BlendShapeSide.RightOnly);
        }

        [Test]
        public void Resolve_PrefersLeftRightPair_AndKeepsOriginalNames()
        {
            var mappings = ResolveNames("口角上げ", "Mouth_Smile.L", "Mouth_Smile.R");

            AssertSource(Find(mappings, "mouthSmileLeft"), "Mouth_Smile.L", 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "mouthSmileRight"), "Mouth_Smile.R", 1.0f, BlendShapeSide.Both);
        }

        [TestCase("eye_under_up_Left", "eye_under_up_Right")]
        [TestCase("eye_under_up1_L", "eye_under_up1_R")]
        [TestCase("eye_under_up_L1", "eye_under_up_R1")]
        public void Resolve_FindsPairs_WithSuffixAndNumberVariants(string left, string right)
        {
            var mappings = ResolveNames(left, right);

            AssertSource(Find(mappings, "eyeSquintLeft"), left, 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "eyeSquintRight"), right, 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_SwapsPair_WhenNamesAreOppositeToActualSide()
        {
            // メッシュのローカル座標ではXが負の側が左。名前がLのシェイプが正の側を動かしている
            var mesh = new FakeMeshRepository(new[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f) });
            mesh.AddShape("mouth_smile_L", Vector3.zero, Vector3.up);
            mesh.AddShape("mouth_smile_R", Vector3.up, Vector3.zero);

            var mappings = ResolveMesh(mesh);

            AssertSource(Find(mappings, "mouthSmileLeft"), "mouth_smile_R", 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "mouthSmileRight"), "mouth_smile_L", 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_KeepsPair_WhenNamesMatchActualSide()
        {
            var mesh = new FakeMeshRepository(new[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f) });
            mesh.AddShape("mouth_smile_L", Vector3.up, Vector3.zero);
            mesh.AddShape("mouth_smile_R", Vector3.zero, Vector3.up);

            var mappings = ResolveMesh(mesh);

            AssertSource(Find(mappings, "mouthSmileLeft"), "mouth_smile_L", 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "mouthSmileRight"), "mouth_smile_R", 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_EyeSquint_UsesSmileOnlyAsWeakFallback()
        {
            var withLowerLid = ResolveNames("笑い", "eye_under_up");
            AssertSource(Find(withLowerLid, "eyeSquintLeft"), "eye_under_up", 1.0f, BlendShapeSide.LeftOnly);

            var smileOnly = ResolveNames("笑い");
            AssertSource(Find(smileOnly, "eyeSquintLeft"), "笑い", 0.3f, BlendShapeSide.LeftOnly);
            AssertSource(Find(smileOnly, "eyeSquintRight"), "笑い", 0.3f, BlendShapeSide.RightOnly);
        }

        [Test]
        public void Resolve_DoesNotReuseSmileOrVowelsAcrossKeys()
        {
            // v1で重なっていた組み合わせ。v2では「笑い」は頬と口角に、母音は口角に使わない
            var mappings = ResolveNames("笑い", "にやり", "あ", "い", "う", "え", "お", "ん", "困る", "怒り");

            Assert.That(Find(mappings, "cheekSquintLeft"), Is.Null);
            Assert.That(Find(mappings, "mouthSmileLeft"), Is.Null);
            Assert.That(Find(mappings, "mouthStretchLeft"), Is.Null);
            Assert.That(Find(mappings, "mouthShrugUpper"), Is.Null);
            Assert.That(Find(mappings, "noseSneerLeft"), Is.Null);
            Assert.That(Find(mappings, "browInnerUp"), Is.Null);
            AssertSource(Find(mappings, "browDownLeft"), "怒り", 1.0f, BlendShapeSide.LeftOnly);
        }

        [Test]
        public void Resolve_Mouth_UsesWeakenedVowelsForLips()
        {
            var mappings = ResolveNames("vrc.v_aa", "vrc.v_ih", "vrc.v_ou");

            AssertSource(Find(mappings, "jawOpen"), "vrc.v_aa", 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "mouthFunnel"), "vrc.v_ou", 0.6f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "mouthUpperUpLeft"), "vrc.v_ih", 0.75f, BlendShapeSide.LeftOnly);
            AssertSource(Find(mappings, "mouthUpperUpRight"), "vrc.v_ih", 0.75f, BlendShapeSide.RightOnly);
            AssertSource(Find(mappings, "mouthLowerDownLeft"), "vrc.v_aa", 0.45f, BlendShapeSide.LeftOnly);
            AssertSource(Find(mappings, "mouthLowerDownRight"), "vrc.v_aa", 0.45f, BlendShapeSide.RightOnly);
        }

        [Test]
        public void Resolve_MouthClose_IsInverseOfJawOpen()
        {
            var mappings = ResolveNames("あ");

            AssertSource(Find(mappings, "mouthClose"), "あ", -1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_MouthClose_IsNotGenerated_WithoutJawOpenSource()
        {
            var mappings = ResolveNames("ん", "vrc.v_nn");

            Assert.That(Find(mappings, "mouthClose"), Is.Null);
        }

        [Test]
        public void Resolve_BrowOuterUp_PrefersSplittingBothSidedShapeOverPair()
        {
            var mappings = ResolveNames("brow_up.L", "brow_up.R", "上");

            AssertSource(Find(mappings, "browOuterUpLeft"), "上", 1.0f, BlendShapeSide.LeftOnly);
            AssertSource(Find(mappings, "browOuterUpRight"), "上", 1.0f, BlendShapeSide.RightOnly);
        }

        [Test]
        public void Resolve_BrowOuterUp_FallsBackToPair_WhenOnlyPairExists()
        {
            var mappings = ResolveNames("eyebrow_up_L", "eyebrow_up_R");

            AssertSource(Find(mappings, "browOuterUpLeft"), "eyebrow_up_L", 1.0f, BlendShapeSide.Both);
            AssertSource(Find(mappings, "browOuterUpRight"), "eyebrow_up_R", 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_BrowInnerUp_UsesSmileBrowNotTroubledBrow()
        {
            var mappings = ResolveNames("困る", "上", "eyebrow_smile");

            AssertSource(Find(mappings, "browInnerUp"), "eyebrow_smile", 0.7f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_FindsNumberedShape_ByNameWithoutTrailingOne()
        {
            var mappings = ResolveNames("mouth_tongue1", "mouth_tongue2");

            AssertSource(Find(mappings, "tongueOut"), "mouth_tongue1", 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void Resolve_KeepsDirectNamesAndEyeLookFromV1()
        {
            var mappings = ResolveNames("Smile_L", "JawForward", "目上", "口角上げ");

            // v1から引き継いだ定義が先に並ぶので、ARKit名に近い名前が優先される
            Assert.That(Find(mappings, "mouthSmileLeft").sources[0].names, Does.Contain("Smile_L"));
            Assert.That(Find(mappings, "jawForward").sources[0].names, Does.Contain("JawForward"));
            Assert.That(Find(mappings, "eyeLookUpLeft"), Is.Not.Null);
        }

        [Test]
        public void Resolve_IgnoresEmptyNames()
        {
            var mappings = ResolveNames("", null, "まばたき");

            AssertSource(Find(mappings, "eyeBlinkLeft"), "まばたき", 1.0f, BlendShapeSide.LeftOnly);
        }

        [Test]
        public void Generate_WithV2Mappings_BuildsMouthCloseThatCancelsJawOpen()
        {
            var vertices = new[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f) };
            var source = new FakeMeshRepository(vertices);
            source.AddShape("あ", new Vector3(0f, -1f, 0f), new Vector3(0f, -1f, 0f));
            var target = new FakeMeshRepository(vertices);
            target.AddShape("あ", new Vector3(0f, -1f, 0f), new Vector3(0f, -1f, 0f));

            var options = new BlendShapeGenerationOptions { MappingVersion = AutoMappingVersion.V2 };
            BlendShapeGenerationEngine.Generate(
                source,
                target,
                new List<CustomBlendShapeMapping>(),
                AutoMappingTables.ForGeneration(options.MappingVersion, source),
                options,
                null,
                targetIsSourceCopy: true);

            var jawOpen = target.Shapes.Single(shape => shape.Name == "jawOpen").Frames.Last().DeltaVertices;
            var mouthClose = target.Shapes.Single(shape => shape.Name == "mouthClose").Frames.Last().DeltaVertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Assert.That((jawOpen[i] + mouthClose[i]).magnitude, Is.EqualTo(0f).Within(1e-5f));
            }
        }

        private static readonly Vector3[] MouthVertices =
        {
            new Vector3(-1f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
        };

        private static FakeMeshRepository MouthMesh(params (string name, float y)[] shapes)
        {
            var mesh = new FakeMeshRepository(MouthVertices);
            foreach (var (name, y) in shapes)
            {
                mesh.AddShape(name, new Vector3(0f, y, 0f), new Vector3(0f, y, 0f));
            }

            return mesh;
        }

        private static FakeMeshRepository GenerateV2(
            (string name, float y)[] shapes,
            List<CustomBlendShapeMapping> customMappings,
            bool overwriteExisting = false,
            BlendShapeNaming naming = BlendShapeNaming.ARKit,
            float intensity = 1.0f,
            float mouthOpenLimit = 1.0f,
            AutoMappingVersion version = AutoMappingVersion.V2)
        {
            var source = MouthMesh(shapes);
            var target = MouthMesh(shapes);
            var options = new BlendShapeGenerationOptions
            {
                MappingVersion = version,
                OverwriteExisting = overwriteExisting,
                OutputNaming = naming,
                IntensityMultiplier = intensity,
                MouthOpenLimit = mouthOpenLimit,
            };
            BlendShapeGenerationEngine.Generate(
                source,
                target,
                customMappings,
                AutoMappingTables.ForGeneration(options.MappingVersion, source),
                options,
                null,
                targetIsSourceCopy: true);
            return target;
        }

        private static float LastY(FakeMeshRepository mesh, string shapeName)
        {
            return mesh.Shapes.Last(shape => shape.Name == shapeName).Frames.Last().DeltaVertices[0].y;
        }

        private static CustomBlendShapeMapping Custom(string arkitName, string sourceName, float weight)
        {
            return new CustomBlendShapeMapping
            {
                arkitName = arkitName,
                enabled = true,
                sources = new List<BlendShapeSource>
                {
                    new BlendShapeSource { blendShapeName = sourceName, weight = weight },
                },
            };
        }

        [Test]
        public void Generate_V2_MouthCloseFollowsCustomJawOpen()
        {
            // jawOpenを「あ」の半分で指定したら、mouthCloseも同じ半分の逆向きになる
            var target = GenerateV2(
                new[] { ("あ", -1f) },
                new List<CustomBlendShapeMapping> { Custom("jawOpen", "あ", 0.5f) });

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-0.5f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseFollowsCustomJawOpen_WhenAutoSourceIsMissing()
        {
            var target = GenerateV2(
                new[] { ("open", -2f) },
                new List<CustomBlendShapeMapping> { Custom("jawOpen", "open", 1.0f) });

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-2f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(2f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseIsNotGenerated_WhenCustomJawOpenHasNoValidSource()
        {
            // 有効なカスタム定義は、ソースが見つからなくても自動マッピングのjawOpenを止める
            var target = GenerateV2(
                new[] { ("あ", -1f) },
                new List<CustomBlendShapeMapping> { Custom("jawOpen", "missing", 1.0f) });

            Assert.That(target.Shapes.Any(shape => shape.Name == "jawOpen"), Is.False);
            Assert.That(target.Shapes.Any(shape => shape.Name == "mouthClose"), Is.False);
        }

        [Test]
        public void Generate_V2_MouthCloseInvertsExistingJawOpen_WhenNotOverwriting()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>());

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseInvertsRegeneratedJawOpen_WhenOverwriting()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                overwriteExisting: true);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-1f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseInvertsExistingJawOpen_WithoutIntensity()
        {
            // 残すjawOpenは既に最終的な形なので、逆向きにも生成強度を掛けない
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                intensity: 0.5f);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseFollowsIntensityOfGeneratedJawOpen()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f) },
                new List<CustomBlendShapeMapping>(),
                intensity: 0.5f);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-0.5f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void Generate_MouthOpenLimit_ScalesJawOpenAndItsInverse()
        {
            // 口の開きの上限は生成強度と掛け合わさり、v2のmouthCloseも同じ割合になる
            var target = GenerateV2(
                new[] { ("あ", -1f) },
                new List<CustomBlendShapeMapping>(),
                intensity: 0.5f,
                mouthOpenLimit: 0.8f);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-0.4f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void Generate_MouthOpenLimit_LeavesOtherMouthShapesAlone()
        {
            // 同じ「あ」から作るmouthLowerDownには掛けない
            var limited = GenerateV2(
                new[] { ("あ", -1f) }, new List<CustomBlendShapeMapping>(), mouthOpenLimit: 0.8f);
            var full = GenerateV2(
                new[] { ("あ", -1f) }, new List<CustomBlendShapeMapping>());

            Assert.That(
                LastY(limited, "mouthLowerDownLeft"),
                Is.EqualTo(LastY(full, "mouthLowerDownLeft")).Within(1e-6f));
        }

        [Test]
        public void Generate_MouthOpenLimit_AppliesToV1JawOpen()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f) },
                new List<CustomBlendShapeMapping>(),
                mouthOpenLimit: 0.5f,
                version: AutoMappingVersion.V1);

            // v1のjawOpenは「あ」の0.7倍
            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-0.35f).Within(1e-5f));
        }

        [Test]
        public void Generate_MouthOpenLimit_DoesNotScaleCustomJawOpen()
        {
            // カスタムマッピングは利用者が重みを決めた形なので、そのまま使う。mouthCloseもその逆向きになる
            var target = GenerateV2(
                new[] { ("あ", -1f), ("口開け", -2f) },
                new List<CustomBlendShapeMapping> { Custom("jawOpen", "口開け", 1.0f) },
                mouthOpenLimit: 0.8f);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-2f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(2f).Within(1e-5f));
        }

        [Test]
        public void Generate_MouthOpenLimit_DoesNotScaleExistingJawOpen()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                mouthOpenLimit: 0.8f);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(3f).Within(1e-5f));
        }

        [TestCase(BlendShapeNaming.UnifiedExpressions)]
        [TestCase(BlendShapeNaming.Both)]
        public void Generate_V2_MouthClosedInvertsConvertedJawOpen(BlendShapeNaming naming)
        {
            // UE名を出すときは既存のjawOpenが「あ」より優先して変換元になる。逆向きもそれに従う
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                naming: naming,
                intensity: 0.5f);

            Assert.That(LastY(target, "JawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "MouthClosed"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_ConvertsExistingMouthClose_InsteadOfInvertingJawOpen()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("mouthClose", 0.4f) },
                new List<CustomBlendShapeMapping>(),
                naming: BlendShapeNaming.UnifiedExpressions);

            Assert.That(LastY(target, "MouthClosed"), Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthClosedInvertsExistingUnifiedExpressionsJawOpen_WhenNotOverwriting()
        {
            // UE名のJawOpenが既にあり上書きしないときは、残るJawOpenの逆向きにする
            var target = GenerateV2(
                new[] { ("あ", -1f), ("JawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                naming: BlendShapeNaming.UnifiedExpressions);

            Assert.That(target.Shapes.Count(shape => shape.Name == "JawOpen"), Is.EqualTo(1));
            Assert.That(LastY(target, "JawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "MouthClosed"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseInvertsExistingJawOpen_WhenOverwritingWithoutSource()
        {
            // 上書きONでも、作り直す元が無いjawOpenはそのまま残る。その形を逆にする
            var target = GenerateV2(
                new[] { ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                overwriteExisting: true);

            Assert.That(LastY(target, "jawOpen"), Is.EqualTo(-3f).Within(1e-5f));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_Both_EachMouthCloseOutputInvertsItsOwnJawOpenOutput()
        {
            // jawOpenは既存を残し、JawOpenは既存のjawOpenから変換される。どちらの逆向きも同じ形になる
            var target = GenerateV2(
                new[] { ("あ", -1f), ("jawOpen", -3f) },
                new List<CustomBlendShapeMapping>(),
                naming: BlendShapeNaming.Both);

            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(3f).Within(1e-5f));
            Assert.That(LastY(target, "MouthClosed"), Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_MouthCloseIsNotGenerated_WithoutAnyJawOpen()
        {
            var target = GenerateV2(
                new[] { ("ん", 0.25f) },
                new List<CustomBlendShapeMapping>());

            Assert.That(target.Shapes.Any(shape => shape.Name == "mouthClose"), Is.False);
        }

        [Test]
        public void Generate_V2_KeepsCustomMouthClose()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("ん", 0.25f) },
                new List<CustomBlendShapeMapping> { Custom("mouthClose", "ん", 1.0f) });

            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void Generate_V2_KeepsExistingMouthClose_WhenNotOverwriting()
        {
            var target = GenerateV2(
                new[] { ("あ", -1f), ("mouthClose", 0.4f) },
                new List<CustomBlendShapeMapping>());

            Assert.That(target.Shapes.Count(shape => shape.Name == "mouthClose"), Is.EqualTo(1));
            Assert.That(LastY(target, "mouthClose"), Is.EqualTo(0.4f).Within(1e-5f));
        }

        [Test]
        public void Resolve_KeepsDirectBrowInnerUp()
        {
            var mappings = ResolveNames("BrowInnerUp", "困る");

            AssertSource(Find(mappings, "browInnerUp"), "BrowInnerUp", 1.0f, BlendShapeSide.Both);
        }

        [Test]
        public void AutoMappingTables_V1ReturnsTheOriginalTable()
        {
            var v1 = AutoMappingTables.ForNames(AutoMappingVersion.V1, new[] { "笑い" });

            // v1は従来どおり「笑い」を目と頬の両方に使う
            Assert.That(v1.Count, Is.EqualTo(ARKitMappingTable.GetMappings().Count));
            Assert.That(v1.Any(m => m.arkitName == "cheekSquintLeft" && m.sources[0].names.Contains("笑い")), Is.True);
        }

        [Test]
        public void Options_DefaultToV1()
        {
            Assert.That(new BlendShapeGenerationOptions().MappingVersion, Is.EqualTo(AutoMappingVersion.V1));
        }

        [Test]
        public void Summary_V2_CoversEveryRuleAndHasNoUncategorizedName()
        {
            var display = ARKitMappingTableV2.GetMappingsForDisplay();
            var shown = new HashSet<string>(
                AutoMappingSummary.Build(AutoMappingVersion.V2)
                    .SelectMany(category => category.Entries)
                    .Select(entry => entry.ArkitName));

            Assert.That(AutoMappingSummary.FindUncategorizedNames(display), Is.Empty);
            Assert.That(display.Select(mapping => mapping.arkitName).Where(name => !shown.Contains(name)), Is.Empty);
        }

        [Test]
        public void Component_AddedInEditor_StartsWithV2()
        {
            var gameObject = new GameObject("v2-default");
            try
            {
                // エディタでコンポーネントを追加したときと同じ経路（Resetが呼ばれる）
                var component = ObjectFactory.AddComponent<ARKitBlendShapeGeneratorComponent>(gameObject);

                Assert.That(component.mappingVersion, Is.EqualTo(AutoMappingVersion.V2));
                Assert.That(component.mouthOpenLimit, Is.EqualTo(0.8f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Component_SavedBeforeV2_LoadsAsV1()
        {
            var gameObject = new GameObject("v1-existing");
            try
            {
                var component = ObjectFactory.AddComponent<ARKitBlendShapeGeneratorComponent>(gameObject);

                // mappingVersionを持たない保存データを読み込む。書かれていないフィールドは
                // 上書きされないので、いったんフィールド初期値と同じv1へ戻してから読み込む
                component.mappingVersion = default;
                JsonUtility.FromJsonOverwrite("{\"intensityMultiplier\":1.0}", component);

                Assert.That(component.mappingVersion, Is.EqualTo(AutoMappingVersion.V1));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
