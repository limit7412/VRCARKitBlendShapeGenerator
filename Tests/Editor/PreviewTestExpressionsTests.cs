using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ARKitBlendShapeGenerator.Domain;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// プレビューの一覧の区分と、テスト用の表情の展開を固定化する
    /// </summary>
    public class PreviewTestExpressionsTests
    {
        private static PreviewTestExpression Find(string key)
        {
            return PreviewTestExpressions.GetAll().Single(expression => expression.Key == key);
        }

        [TestCase("jawOpen", "ARKit")]
        [TestCase("eyeBlinkLeft", "ARKit")]
        [TestCase("JawOpen", "UnifiedExpressions")]
        [TestCase("EyeClosedLeft", "UnifiedExpressions")]
        [TestCase("LipFunnelUpper", "UnifiedExpressions")]
        [TestCase("BrowInnerUpLeft", "UnifiedExpressions")]
        [TestCase("TongueUp", "UnifiedExpressions")]
        [TestCase("まばたき", "Other")]
        [TestCase("vrc.v_aa", "Other")]
        [TestCase("", "Other")]
        [TestCase(null, "Other")]
        public void Classify_SeparatesNamingSystems(string shapeName, string expected)
        {
            // 区分の型はinternalなので、公開のテストメソッドの引数には名前で渡す
            Assert.That(PreviewShapeGroups.Classify(shapeName).ToString(), Is.EqualTo(expected));
        }

        [Test]
        public void Classify_PutsEveryGeneratedNameIntoItsNamingSystem()
        {
            foreach (var arkitName in ARKitBlendShapeNames.GetAll())
            {
                Assert.That(PreviewShapeGroups.Classify(arkitName), Is.EqualTo(PreviewShapeGroup.ARKit), arkitName);
                foreach (var output in OutputBlendShapeNameTable.Resolve(arkitName, BlendShapeNaming.UnifiedExpressions))
                {
                    Assert.That(
                        PreviewShapeGroups.Classify(output.Name),
                        Is.EqualTo(PreviewShapeGroup.UnifiedExpressions),
                        output.Name);
                }
            }

            foreach (var name in UnifiedExpressionsOnlyBlendShapeNames.GetAll())
            {
                Assert.That(PreviewShapeGroups.Classify(name), Is.EqualTo(PreviewShapeGroup.UnifiedExpressions), name);
            }
        }

        [Test]
        public void GetOrder_KeepsLeftAndRightAdjacent()
        {
            Assert.That(
                PreviewShapeGroups.GetOrder("eyeBlinkRight") - PreviewShapeGroups.GetOrder("eyeBlinkLeft"),
                Is.EqualTo(1));
            Assert.That(PreviewShapeGroups.GetOrder("まばたき"), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void Expressions_HaveUniqueKeys_AndOnlyKnownNamesWithinRange()
        {
            // 瞳孔のようにARKit名を持たないキーは、Unified Expressionsのキー名で定義する
            var known = new HashSet<string>(ARKitBlendShapeNames.GetAll());
            known.UnionWith(UnifiedExpressionsOnlyBlendShapeNames.GetAll());
            var expressions = PreviewTestExpressions.GetAll();

            Assert.That(expressions.Select(expression => expression.Key).Distinct().Count(), Is.EqualTo(expressions.Count));
            foreach (var expression in expressions)
            {
                Assert.That(expression.Weights, Is.Not.Empty, expression.Key);
                Assert.That(
                    expression.Weights.Select(pair => pair.Key).Distinct().Count(),
                    Is.EqualTo(expression.Weights.Count),
                    expression.Key);
                foreach (var pair in expression.Weights)
                {
                    Assert.That(known, Does.Contain(pair.Key), expression.Key);
                    Assert.That(pair.Value, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), expression.Key);
                }
            }
        }

        [Test]
        public void Expressions_ExpandBothSides_WhenSideIsOmitted()
        {
            var weights = Find("blink").Weights.ToDictionary(pair => pair.Key, pair => pair.Value);

            Assert.That(weights.Keys, Is.EquivalentTo(new[] { "eyeBlinkLeft", "eyeBlinkRight" }));
        }

        [Test]
        public void Expressions_KeepOneSide_WhenSideIsGiven()
        {
            var names = Find("wink_left").Weights.Select(pair => pair.Key).ToArray();

            Assert.That(names, Does.Contain("eyeBlinkLeft"));
            Assert.That(names, Does.Not.Contain("eyeBlinkRight"));
        }

        [TestCase("ARKit")]
        [TestCase("UnifiedExpressions")]
        public void Resolve_PupilExpression_UsesTheKeyNameInEitherGroup(string groupName)
        {
            // 瞳孔のキーには名前が1つしか無いので、入れる先がどちらでも同じシェイプキーへ入る
            var group = (PreviewShapeGroup)System.Enum.Parse(typeof(PreviewShapeGroup), groupName);
            var missing = new List<string>();
            var weights = PreviewTestExpressions.Resolve(
                Find("pupil_constrict"),
                group,
                new HashSet<string> { "EyeConstrictLeft", "EyeConstrictRight", "EyeDilationLeft" },
                missing);

            Assert.That(weights.Keys, Is.EquivalentTo(new[] { "EyeConstrictLeft", "EyeConstrictRight" }));
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void SelectAvailableNames_Arkit_IncludesUnifiedExpressionsOnlyKeys()
        {
            // 出力名が「両方」のとき。瞳孔のキーはUnified Expressionsの区分にしか無いが、ARKitへ入れるときも動かす
            var arkit = new HashSet<string> { "eyeSquintLeft", "eyeSquintRight" };
            var unified = new HashSet<string>
            {
                "EyeSquintLeft", "EyeSquintRight", "EyeConstrictLeft", "EyeConstrictRight",
            };

            var available = PreviewTestExpressions.SelectAvailableNames(PreviewShapeGroup.ARKit, arkit, unified);
            var weights = PreviewTestExpressions.Resolve(Find("bright_place"), PreviewShapeGroup.ARKit, available);

            Assert.That(
                weights.Keys,
                Is.EquivalentTo(new[] { "EyeConstrictLeft", "EyeConstrictRight", "eyeSquintLeft", "eyeSquintRight" }));
        }

        [Test]
        public void SelectAvailableNames_UnifiedExpressions_ReturnsOnlyUnifiedExpressionsNames()
        {
            var available = PreviewTestExpressions.SelectAvailableNames(
                PreviewShapeGroup.UnifiedExpressions,
                new HashSet<string> { "eyeSquintLeft" },
                new HashSet<string> { "EyeSquintLeft", "EyeConstrictLeft" });

            Assert.That(available, Is.EquivalentTo(new[] { "EyeSquintLeft", "EyeConstrictLeft" }));
        }

        [Test]
        public void Resolve_BrightPlace_CombinesPupilKeysWithConvertedEyelidKeys()
        {
            // 瞳孔のキーはキー名のまま、まぶたのキーは入れる先の体系の名前へ変換して入れる
            var weights = PreviewTestExpressions.Resolve(
                Find("bright_place"),
                PreviewShapeGroup.UnifiedExpressions,
                new HashSet<string>
                {
                    "EyeConstrictLeft", "EyeConstrictRight", "EyeSquintLeft", "EyeSquintRight", "eyeSquintLeft",
                });

            Assert.That(
                weights.Keys,
                Is.EquivalentTo(new[] { "EyeConstrictLeft", "EyeConstrictRight", "EyeSquintLeft", "EyeSquintRight" }));
            Assert.That(weights["EyeConstrictLeft"], Is.EqualTo(0.8f));
            Assert.That(weights["EyeSquintLeft"], Is.EqualTo(0.3f));
        }

        [Test]
        public void Expressions_BrightAndDarkPlace_MoveThePupilsInOppositeDirections()
        {
            var bright = Find("bright_place").Weights.Select(pair => pair.Key).ToArray();
            var dark = Find("dark_place").Weights.Select(pair => pair.Key).ToArray();

            Assert.That(bright, Does.Contain("EyeConstrictLeft"));
            Assert.That(bright, Does.Not.Contain("EyeDilationLeft"));
            Assert.That(dark, Does.Contain("EyeDilationLeft"));
            Assert.That(dark, Does.Not.Contain("EyeConstrictLeft"));
        }

        [Test]
        public void Resolve_Arkit_UsesArkitNames_AndReportsMissingKeys()
        {
            var missing = new List<string>();
            var weights = PreviewTestExpressions.Resolve(
                Find("jaw_open_mouth_closed"),
                PreviewShapeGroup.ARKit,
                new HashSet<string> { "jawOpen", "JawOpen", "MouthClosed" },
                missing);

            Assert.That(weights.Keys, Is.EquivalentTo(new[] { "jawOpen" }));
            Assert.That(weights["jawOpen"], Is.EqualTo(0.4f));
            Assert.That(missing, Is.EqualTo(new[] { "mouthClose" }));
        }

        [Test]
        public void Resolve_UnifiedExpressions_UsesConvertedNames_NotArkitNames()
        {
            var weights = PreviewTestExpressions.Resolve(
                Find("jaw_open_mouth_closed"),
                PreviewShapeGroup.UnifiedExpressions,
                new HashSet<string> { "jawOpen", "mouthClose", "JawOpen", "MouthClosed" });

            Assert.That(weights.Keys, Is.EquivalentTo(new[] { "JawOpen", "MouthClosed" }));
        }

        [Test]
        public void Resolve_UnifiedExpressions_SetsEverySplitOutput()
        {
            // browInnerUpは左右に、mouthFunnelは上下に分かれる。分かれた先すべてへ同じ値を入れる
            var available = new HashSet<string>
            {
                "BrowInnerUpLeft", "BrowInnerUpRight", "BrowOuterUpLeft", "BrowOuterUpRight",
            };
            var weights = PreviewTestExpressions.Resolve(
                Find("brow_up_max"), PreviewShapeGroup.UnifiedExpressions, available);

            Assert.That(weights.Keys, Is.EquivalentTo(available));
            Assert.That(weights.Values, Is.All.EqualTo(1.0f));

            var funnel = PreviewTestExpressions.Resolve(
                Find("kiss"),
                PreviewShapeGroup.UnifiedExpressions,
                new HashSet<string> { "LipFunnelUpper", "LipFunnelLower", "LipPucker" });
            Assert.That(funnel["LipFunnelUpper"], Is.EqualTo(0.3f));
            Assert.That(funnel["LipFunnelLower"], Is.EqualTo(0.3f));
            Assert.That(funnel["LipPucker"], Is.EqualTo(1.0f));
        }

        [Test]
        public void Resolve_ReturnsEmpty_WhenNothingIsAvailable()
        {
            var missing = new List<string>();
            var weights = PreviewTestExpressions.Resolve(
                Find("blink"), PreviewShapeGroup.ARKit, new HashSet<string>(), missing);

            Assert.That(weights, Is.Empty);
            Assert.That(missing, Is.EqualTo(new[] { "eyeBlinkLeft", "eyeBlinkRight" }));
        }

        [Test]
        public void Combine_ScalesExpressionByStrength()
        {
            var weights = PreviewTestExpressions.Combine(
                new Dictionary<string, float> { { "jaw_open_mouth_closed", 0.5f } },
                PreviewShapeGroup.ARKit,
                new HashSet<string> { "jawOpen", "mouthClose" });

            Assert.That(weights["jawOpen"], Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(weights["mouthClose"], Is.EqualTo(0.2f).Within(1e-6f));
        }

        [Test]
        public void Combine_AddsExpressionsOnTheSameKey_AndClampsToOne()
        {
            // jawOpenは「発話あ」0.6と「驚き」0.5で1.1になるので、1で頭打ちにする
            var weights = PreviewTestExpressions.Combine(
                new Dictionary<string, float> { { "talk_a", 1.0f }, { "surprise", 1.0f } },
                PreviewShapeGroup.ARKit,
                new HashSet<string> { "jawOpen", "eyeWideLeft" });

            Assert.That(weights["jawOpen"], Is.EqualTo(1.0f));
            Assert.That(weights["eyeWideLeft"], Is.EqualTo(0.8f).Within(1e-6f));
        }

        [Test]
        public void Combine_IgnoresZeroStrengthAndUnknownKeys()
        {
            var weights = PreviewTestExpressions.Combine(
                new Dictionary<string, float> { { "blink", 0f }, { "not_an_expression", 1.0f } },
                PreviewShapeGroup.ARKit,
                new HashSet<string> { "eyeBlinkLeft", "eyeBlinkRight" });

            Assert.That(weights, Is.Empty);
            Assert.That(
                PreviewTestExpressions.Combine(null, PreviewShapeGroup.ARKit, new HashSet<string>()),
                Is.Empty);
        }

        [TestCase("ja-jp.po")]
        [TestCase("en-us.po")]
        public void Expressions_HaveLabelsInEveryLanguage(string fileName)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PreviewTestExpressions).Assembly);
            Assert.That(package, Is.Not.Null);
            string text = File.ReadAllText(Path.Combine(package.resolvedPath, "Editor", "Localization", fileName));

            foreach (var expression in PreviewTestExpressions.GetAll())
            {
                Assert.That(text, Does.Contain($"msgid \"preview.expression.{expression.Key}\""), expression.Key);
            }
        }
    }
}
