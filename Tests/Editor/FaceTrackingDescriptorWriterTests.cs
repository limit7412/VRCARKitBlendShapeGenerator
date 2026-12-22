#if KX_VRC_NATIVE_FACE_TRACKING
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using ARKitBlendShapeGenerator.Domain;
using ARKitBlendShapeGenerator.Infra;
using ARKitBlendShapeGenerator.UseCase;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// ネイティブFTのSetをDescriptorへ書き込む処理の検証。
    ///
    /// 書き込みはModular Avatarの後で行うので、Descriptorには他のツールが足したSetとメッシュが既にある。
    /// それらを残したまま本ツールの分を書き足せることを確かめる。
    /// ネイティブフェイストラッキングの項目があるVRChat SDK（3.10.6以降）でだけコンパイルされる
    /// </summary>
    public class FaceTrackingDescriptorWriterTests
    {
        private GameObject _root;
        private VRCAvatarDescriptor _descriptor;
        private SkinnedMeshRenderer _face;
        private SkinnedMeshRenderer _ears;
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Avatar");
            _descriptor = _root.AddComponent<VRCAvatarDescriptor>();
            _descriptor.faceTrackingBlendshapesSetList = new List<VRCAvatarDescriptor.FaceTrackingBlendshapesSet>();
            _descriptor.faceTrackingMeshes = new List<SkinnedMeshRenderer>();

            _mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
            };
            _mesh.AddBlendShapeFrame("jawOpen", 100f, new[] { Vector3.up, Vector3.zero, Vector3.zero }, null, null);

            _face = CreateRenderer("Face");
            _ears = CreateRenderer("Ears");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void Write_KeepsSetsAndMeshesAlreadyOnTheDescriptor()
        {
            _descriptor.faceTrackingBlendshapesSetList.Add(CreateSet("Ears"));
            _descriptor.faceTrackingMeshes.Add(_ears);

            var result = FaceTrackingDescriptorWriter.Write(_root, _face, CreatePlan());

            Assert.That(result.Status, Is.EqualTo(FaceTrackingWriteStatus.Written), result.MismatchDetail);
            Assert.That(result.ReplacedSetCount, Is.EqualTo(0));
            Assert.That(
                SetNames(),
                Is.EqualTo(new[] { "Ears", FaceTrackingBlendshapesSetTable.SetName }));
            Assert.That(_descriptor.faceTrackingMeshes, Is.EqualTo(new[] { _ears, _face }));
            Assert.That(_descriptor.enableFaceTracking, Is.True);
            Assert.That(_descriptor.useAllTrackingKeys, Is.True);
        }

        [Test]
        public void Write_ReplacesTheSetWithTheSameName_AndReportsIt()
        {
            _descriptor.faceTrackingBlendshapesSetList.Add(CreateSet(FaceTrackingBlendshapesSetTable.SetName));
            _descriptor.faceTrackingBlendshapesSetList.Add(CreateSet("Ears"));

            var result = FaceTrackingDescriptorWriter.Write(_root, _face, CreatePlan());

            Assert.That(result.Status, Is.EqualTo(FaceTrackingWriteStatus.Written), result.MismatchDetail);
            Assert.That(result.ReplacedSetCount, Is.EqualTo(1));
            Assert.That(
                SetNames(),
                Is.EqualTo(new[] { "Ears", FaceTrackingBlendshapesSetTable.SetName }));

            var written = _descriptor.faceTrackingBlendshapesSetList.Last();
            Assert.That(written.faceTrackingBlendshapeNames, Does.Contain("jawOpen"));
        }

        [Test]
        public void WriteFaceTrackingBlendshapesSet_WritesNothing_WhenTheRendererWasDestroyed()
        {
            var request = new GenerateBlendShapesUseCase.FaceTrackingSetRequest(_face, _face.name, CreatePlan());
            Object.DestroyImmediate(_face.gameObject);

            GenerateBlendShapesUseCase.WriteFaceTrackingBlendshapesSet(_root, request);

            Assert.That(_descriptor.faceTrackingBlendshapesSetList, Is.Empty);
            Assert.That(_descriptor.faceTrackingMeshes, Is.Empty);
        }

        [Test]
        public void WriteFaceTrackingBlendshapesSet_WritesNothing_WhenThereIsNoRequest()
        {
            GenerateBlendShapesUseCase.WriteFaceTrackingBlendshapesSet(_root, null);

            Assert.That(_descriptor.faceTrackingBlendshapesSetList, Is.Empty);
            Assert.That(_descriptor.faceTrackingMeshes, Is.Empty);
        }

        private SkinnedMeshRenderer CreateRenderer(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            var renderer = child.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = _mesh;
            return renderer;
        }

        private FaceTrackingBlendshapesSetPlan CreatePlan()
        {
            return FaceTrackingBlendshapesSetTable.Build(new[] { "jawOpen" });
        }

        private static VRCAvatarDescriptor.FaceTrackingBlendshapesSet CreateSet(string name)
        {
            return new VRCAvatarDescriptor.FaceTrackingBlendshapesSet
            {
                setName = name,
                setWeight = 1f,
            };
        }

        private string[] SetNames()
        {
            return _descriptor.faceTrackingBlendshapesSetList.Select(set => set.setName).ToArray();
        }
    }
}
#endif
