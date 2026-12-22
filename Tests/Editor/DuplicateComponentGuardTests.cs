using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ARKitBlendShapeGenerator.Handler;
using Object = UnityEngine.Object;

namespace ARKitBlendShapeGenerator.Tests
{
    /// <summary>
    /// 同じアバターにGeneratorが複数あるときの扱いを検証する。
    /// 重複は警告するだけで、コンポーネントは消さない
    /// </summary>
    public class DuplicateComponentGuardTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var target in _created)
            {
                if (target != null)
                {
                    Object.DestroyImmediate(target);
                }
            }

            _created.Clear();
        }

        private GameObject CreateAvatarRoot()
        {
            var root = new GameObject("Avatar");
            _created.Add(root);
            return root;
        }

        private static ARKitBlendShapeGeneratorComponent AddChildComponent(GameObject parent, string childName)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(parent.transform, false);
            return child.AddComponent<ARKitBlendShapeGeneratorComponent>();
        }

        [Test]
        public void Duplicate_IsWarnedAndKept()
        {
            var root = CreateAvatarRoot();
            var onRoot = root.AddComponent<ARKitBlendShapeGeneratorComponent>();

            LogAssert.Expect(LogType.Warning, new Regex(@"^\[ARKitGenerator\] "));
            var onChild = AddChildComponent(root, "Child");

            // AddComponentでOnValidateが届かない環境でも判定が走るよう、フックを直接呼ぶ。
            // すでに警告していれば、同じ重複で2度は出ない
            ARKitBlendShapeGeneratorComponent.EditorOnValidateHook(onChild);
            ARKitBlendShapeGeneratorComponent.EditorOnValidateHook(onRoot);

            Assert.That(onRoot != null, Is.True);
            Assert.That(onChild != null, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void FindPrimaryOfDuplicates_ReturnsComponentUsedAtBuild()
        {
            var root = CreateAvatarRoot();
            var onChild = AddChildComponent(root, "Child");
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[ARKitGenerator\] "));
            var onRoot = root.AddComponent<ARKitBlendShapeGeneratorComponent>();
            ARKitBlendShapeGeneratorComponent.EditorOnValidateHook(onRoot);

            // アバタールートに付いたものを優先する（ビルドの選定と同じ規則）
            Assert.That(DuplicateComponentGuard.FindPrimaryOfDuplicates(onChild), Is.SameAs(onRoot));
            Assert.That(DuplicateComponentGuard.FindPrimaryOfDuplicates(onRoot), Is.SameAs(onRoot));
        }

        [Test]
        public void FindPrimaryOfDuplicates_ReturnsNull_WhenOnlyOneComponentExists()
        {
            var root = CreateAvatarRoot();
            var onRoot = root.AddComponent<ARKitBlendShapeGeneratorComponent>();

            Assert.That(DuplicateComponentGuard.FindPrimaryOfDuplicates(onRoot), Is.Null);
        }
    }
}
