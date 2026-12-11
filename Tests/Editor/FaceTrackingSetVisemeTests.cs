using NUnit.Framework;
using UnityEngine;
using ARKitBlendShapeGenerator.Infra;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// ネイティブFTのSetのビゼーム欄へ書く名前の検証
    /// </summary>
    public class FaceTrackingSetVisemeTests
    {
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            };
            var deltas = new[] { Vector3.up, Vector3.zero, Vector3.zero };
            _mesh.AddBlendShapeFrame("vrc.v_sil", 100f, deltas, null, null);
            _mesh.AddBlendShapeFrame("vrc.v_aa", 100f, deltas, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void SelectVisemeNames_CopiesLipSyncVisemes_ThatExistOnTheMesh()
        {
            var names = FaceTrackingDescriptorWriter.SelectVisemeNames(
                new[] { "vrc.v_sil", "", "vrc.v_missing", "vrc.v_aa" }, 4, _mesh);

            Assert.That(names, Is.EqualTo(new[] { "vrc.v_sil", "", "", "vrc.v_aa" }));
        }

        [Test]
        public void SelectVisemeNames_FillsTheSdkLength_WhenLipSyncHasFewerEntries()
        {
            var names = FaceTrackingDescriptorWriter.SelectVisemeNames(new[] { "vrc.v_sil" }, 3, _mesh);

            Assert.That(names, Is.EqualTo(new[] { "vrc.v_sil", "", "" }));
        }

        [Test]
        public void SelectVisemeNames_IsAllEmpty_WhenThereIsNothingToCopy()
        {
            Assert.That(
                FaceTrackingDescriptorWriter.SelectVisemeNames(null, 2, _mesh),
                Is.EqualTo(new[] { "", "" }));
            Assert.That(
                FaceTrackingDescriptorWriter.SelectVisemeNames(new[] { "vrc.v_sil", "vrc.v_aa" }, 2, null),
                Is.EqualTo(new[] { "", "" }));
        }
    }
}
