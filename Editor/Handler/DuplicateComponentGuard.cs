using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ARKitBlendShapeGenerator.UseCase;
using static ARKitBlendShapeGenerator.Localization;

namespace ARKitBlendShapeGenerator.Handler
{
    /// <summary>
    /// 同一アバター内にARKitBlendShapeGeneratorComponentが複数配置された場合に警告するガード。
    /// ビルドは選定された1つだけを処理し、残りを無視する。
    /// どれを残すかは利用者が決めるので、ここでは削除しない。
    /// RuntimeコンポーネントのOnValidateフック経由で呼び出される
    /// </summary>
    [InitializeOnLoad]
    internal static class DuplicateComponentGuard
    {
        // 警告を出したコンポーネント。OnValidateは値を変えるたびに届くので、同じ重複で繰り返し出さない
        private static readonly HashSet<int> Warned = new HashSet<int>();

        static DuplicateComponentGuard()
        {
            ARKitBlendShapeGeneratorComponent.EditorOnValidateHook = WarnDuplicateComponents;
        }

        /// <summary>
        /// componentのアバターにGeneratorが複数あるとき、ビルドが処理する1つを返す。重複が無ければnull
        /// </summary>
        internal static ARKitBlendShapeGeneratorComponent FindPrimaryOfDuplicates(
            ARKitBlendShapeGeneratorComponent component)
        {
            if (component == null)
            {
                return null;
            }

            var avatarRoot = FindAvatarRootForUniqueness(component.transform);
            if (avatarRoot == null)
            {
                return null;
            }

            var components = CollectComponents(avatarRoot);
            return components.Length <= 1
                ? null
                : GenerateBlendShapesUseCase.SelectPrimaryComponent(avatarRoot, components);
        }

        private static void WarnDuplicateComponents(ARKitBlendShapeGeneratorComponent component)
        {
            if (component == null)
            {
                return;
            }

            var avatarRoot = FindAvatarRootForUniqueness(component.transform);
            if (avatarRoot == null)
            {
                return;
            }

            var components = CollectComponents(avatarRoot);
            if (components.Length <= 1)
            {
                // 重複が解消されたら、次に重複したときにまた警告できるよう記録を消す
                Warned.Remove(component.GetInstanceID());
                return;
            }

            // OnValidateは編集されたコンポーネントにしか届かないため、
            // 触られた側が処理される側でも、無視される側すべてについて警告する
            var primary = GenerateBlendShapesUseCase.SelectPrimaryComponent(avatarRoot, components);
            Warned.Remove(primary.GetInstanceID());
            foreach (var ignored in components)
            {
                if (ignored != primary && Warned.Add(ignored.GetInstanceID()))
                {
                    Debug.LogWarning("[ARKitGenerator] " + S("guard.log.duplicate", primary.name), ignored);
                }
            }
        }

        private static ARKitBlendShapeGeneratorComponent[] CollectComponents(Transform avatarRoot)
        {
            return avatarRoot.GetComponentsInChildren<ARKitBlendShapeGeneratorComponent>(true)
                .Where(c => c != null)
                .ToArray();
        }

        /// <summary>
        /// 重複を判定する範囲（アバター）の根を返す。最も上にあるAvatar Descriptorのオブジェクトで、
        /// アバターの外ではシーン上の最上位のオブジェクトとする。
        /// 右クリックからの生成も、作る前の重複の確認にこの範囲を使う
        /// </summary>
        internal static Transform FindAvatarRootForUniqueness(Transform transform)
        {
            Transform lastDescriptorRoot = null;
            var cursor = transform;

            while (cursor != null)
            {
                if (HasAvatarDescriptor(cursor.gameObject))
                {
                    lastDescriptorRoot = cursor;
                }

                cursor = cursor.parent;
            }

            if (lastDescriptorRoot != null)
            {
                return lastDescriptorRoot;
            }

            return transform.root;
        }

        private static bool HasAvatarDescriptor(GameObject go)
        {
            // 文字列指定のGetComponentは配列アロケーションなしで型名一致を判定できる
            // （EditorアセンブリはVRC SDKを参照していないため型名での判定が必要）
            return go != null && go.GetComponent("VRCAvatarDescriptor") != null;
        }
    }
}
