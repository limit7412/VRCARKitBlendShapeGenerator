using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// コンポーネントの設定値から生成オプションへの変換の検証。
    /// 設定項目を増やしたときに変換の追加を忘れると、インスペクタの操作が生成へ届かなくなる。
    /// </summary>
    public class BlendShapeGenerationOptionsTests
    {
        private GameObject _gameObject;

        [TearDown]
        public void TearDown()
        {
            if (_gameObject != null)
            {
                Object.DestroyImmediate(_gameObject);
                _gameObject = null;
            }
        }

        private ARKitBlendShapeGeneratorComponent CreateComponent()
        {
            _gameObject = new GameObject("Avatar");
            return _gameObject.AddComponent<ARKitBlendShapeGeneratorComponent>();
        }

        [Test]
        public void FromComponent_ComponentSavedBeforeThePupilSettings_GetsTheNewPupilDefaults()
        {
            // 瞳孔の設定を持たない保存データを読み込む。書かれていないフィールドは上書きされず、
            // フィールドの初期値が残る。Resetを通らないこの経路でも新しい既定になることを確かめる
            var component = CreateComponent();
            JsonUtility.FromJsonOverwrite("{\"intensityMultiplier\":1.0}", component);

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.PupilSources.UsePupilOnlyShapes, Is.True);
            Assert.That(options.PupilConstrictIntensity, Is.EqualTo(0.3f));
            Assert.That(options.PupilDilationIntensity, Is.EqualTo(0.3f));
            Assert.That(options.PupilOnlyConstrictIntensity, Is.EqualTo(0.5f));
            Assert.That(options.PupilOnlyDilationIntensity, Is.EqualTo(0.5f));
        }

        [Test]
        public void FromComponent_ComponentSavedWithPupilSettings_KeepsTheSavedValues()
        {
            // 利用者が保存した値は、既定を変えても読み込みで元に戻る
            var component = CreateComponent();
            JsonUtility.FromJsonOverwrite(
                "{\"usePupilOnlyShapes\":false,\"pupilConstrictIntensity\":1.0,\"pupilDilationIntensity\":0.5}",
                component);

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.PupilSources.UsePupilOnlyShapes, Is.False);
            Assert.That(options.PupilConstrictIntensity, Is.EqualTo(1.0f));
            Assert.That(options.PupilDilationIntensity, Is.EqualTo(0.5f));
        }

        [Test]
        public void FromComponent_ComponentAddedInEditor_PrefersPupilOnlyShapesAndWeakensWholeIrisOnes()
        {
            _gameObject = new GameObject("Avatar");
            // エディタでコンポーネントを追加したときと同じ経路（Resetが呼ばれる）
            var component = UnityEditor.ObjectFactory.AddComponent<ARKitBlendShapeGeneratorComponent>(_gameObject);

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.PupilSources.UsePupilOnlyShapes, Is.True);
            Assert.That(options.PupilConstrictIntensity, Is.EqualTo(0.3f));
            Assert.That(options.PupilDilationIntensity, Is.EqualTo(0.3f));
            Assert.That(options.PupilOnlyConstrictIntensity, Is.EqualTo(0.5f));
            Assert.That(options.PupilOnlyDilationIntensity, Is.EqualTo(0.5f));
        }

        [Test]
        public void FromComponent_CopiesGenerationSettings()
        {
            var component = CreateComponent();
            component.intensityMultiplier = 0.8f;
            component.enableLeftRightSplit = false;
            component.blendWidth = 0.05f;
            component.overwriteExisting = true;
            component.enableProceduralMouthShapes = true;
            component.proceduralMouthIntensity = 1.4f;
            component.outputNaming = BlendShapeNaming.Both;
            component.mouthOpenLimit = 0.6f;
            component.pupilConstrictIntensity = 0.4f;
            component.pupilDilationIntensity = 0.7f;
            component.usePupilOnlyShapes = true;
            component.pupilOnlyConstrictSource = "small";
            component.pupilOnlyDilationSource = "big";
            component.pupilOnlyConstrictIntensity = 0.9f;
            component.pupilOnlyDilationIntensity = 0.5f;
            component.debugMode = true;

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.OutputNaming, Is.EqualTo(BlendShapeNaming.Both));
            Assert.That(options.IntensityMultiplier, Is.EqualTo(0.8f));
            Assert.That(options.EnableLeftRightSplit, Is.False);
            Assert.That(options.BlendWidth, Is.EqualTo(0.05f));
            Assert.That(options.OverwriteExisting, Is.True);
            Assert.That(options.EnableProceduralMouthShapes, Is.True);
            Assert.That(options.ProceduralMouthIntensity, Is.EqualTo(1.4f));
            Assert.That(options.MouthOpenLimit, Is.EqualTo(0.6f));
            Assert.That(options.PupilConstrictIntensity, Is.EqualTo(0.4f));
            Assert.That(options.PupilDilationIntensity, Is.EqualTo(0.7f));
            Assert.That(options.PupilSources.UsePupilOnlyShapes, Is.True);
            Assert.That(options.PupilSources.ConstrictSource, Is.EqualTo("small"));
            Assert.That(options.PupilSources.DilationSource, Is.EqualTo("big"));
            Assert.That(options.PupilOnlyConstrictIntensity, Is.EqualTo(0.9f));
            Assert.That(options.PupilOnlyDilationIntensity, Is.EqualTo(0.5f));
            Assert.That(options.Debug, Is.True);
        }

        [Test]
        public void FromComponent_CopiesMouthCancellationSettings()
        {
            var component = CreateComponent();
            component.enableMouthCancellation = true;
            component.mouthCancellationStrength = 0.6f;
            component.mouthCancellationSources = new List<BlendShapeSource>
            {
                new BlendShapeSource { blendShapeName = "口開き", weight = 0.5f, side = BlendShapeSide.LeftOnly },
            };
            component.mouthCancellationTargets = new List<string> { "jawOpen", "mouthFunnel" };

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.EnableMouthCancellation, Is.True);
            Assert.That(options.MouthCancellationStrength, Is.EqualTo(0.6f));
            Assert.That(options.MouthCancellationSources, Is.SameAs(component.mouthCancellationSources));
            Assert.That(options.MouthCancellationTargets, Is.EquivalentTo(new[] { "jawOpen", "mouthFunnel" }));
        }

        [Test]
        public void FromComponent_IgnoresBlankCancellationTargets()
        {
            // 空白のみの項目は未設定として扱う。名前自体は加工せず、照合は完全一致で行う
            var component = CreateComponent();
            component.mouthCancellationTargets = new List<string> { "jawOpen", "", "   ", null, " mouthFunnel" };

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.MouthCancellationTargets, Is.EquivalentTo(new[] { "jawOpen", " mouthFunnel" }));
        }

        [Test]
        public void FromComponent_ReturnsEmptyTargets_WhenTargetListIsNull()
        {
            var component = CreateComponent();
            component.mouthCancellationTargets = null;

            var options = BlendShapeGenerationOptions.FromComponent(component);

            Assert.That(options.MouthCancellationTargets, Is.Empty);
        }
    }
}
