using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;
#if KX_VRC_NATIVE_FACE_TRACKING
using VRC.SDKBase;
using VRC.SDK3.Avatars.Components;
#endif

namespace ARKitBlendShapeGenerator.Infra
{
    /// <summary>
    /// Descriptorへの書き込みの結果
    /// </summary>
    internal enum FaceTrackingWriteStatus
    {
        /// <summary>書き込んだ</summary>
        Written,
        /// <summary>導入されているVRChat SDKにネイティブフェイストラッキングのAPIが無い</summary>
        Unsupported,
        /// <summary>アバタールートにVRCAvatarDescriptorが無い</summary>
        DescriptorNotFound,
        /// <summary>SDKのトラッキングキーの列挙体が、本ツールの対応表と食い違う</summary>
        KeyMismatch,
    }

    internal sealed class FaceTrackingWriteResult
    {
        public readonly FaceTrackingWriteStatus Status;

        /// <summary>
        /// 対象メッシュをFace Tracking Meshesへ加えられなかった（上限に達している）
        /// </summary>
        public readonly bool MeshLimitReached;

        /// <summary>
        /// 列挙体との食い違いの内容（KeyMismatchのとき）
        /// </summary>
        public readonly string MismatchDetail;

        /// <summary>
        /// 本ツールのSetと同じ名前で、書き込みの前からDescriptorにあって置き換えたSetの数
        /// </summary>
        public readonly int ReplacedSetCount;

        public FaceTrackingWriteResult(
            FaceTrackingWriteStatus status,
            bool meshLimitReached = false,
            string mismatchDetail = null,
            int replacedSetCount = 0)
        {
            Status = status;
            MeshLimitReached = meshLimitReached;
            MismatchDetail = mismatchDetail;
            ReplacedSetCount = replacedSetCount;
        }
    }

    /// <summary>
    /// ネイティブフェイストラッキングのBlendshapes SetをVRCAvatarDescriptorへ書き込む。
    ///
    /// Face Trackingの項目はVRChat SDK 3.10.6-beta.2で加わり、3.10.6で正式版になった。
    /// asmdefのversionDefinesで、正式版の3.10.6以降が入っているときだけ KX_VRC_NATIVE_FACE_TRACKING が定義され、
    /// 無いときは何も書き込まずにUnsupportedを返す。SDKの型に触れるのはこのクラスだけにする
    /// </summary>
    internal static class FaceTrackingDescriptorWriter
    {
        /// <summary>
        /// SDKの faceTrackingMeshes が有効と見なす件数の上限（SDK 3.10.6）
        /// </summary>
        internal const int FaceTrackingMeshLimit = 16;

        public static bool IsSupported
        {
            get
            {
#if KX_VRC_NATIVE_FACE_TRACKING
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// 対応表の内容をSetとして書き込み、対象メッシュをFace Tracking Meshesへ加え、フェイストラッキングを有効にする。
        /// 同名のSetが既にあれば置き換え、その数を結果に入れる。SetはParameter Behaviorsなどから名前で
        /// 参照されるので、同じ名前のSetを二重にはしない。同名のSetがあるのは、利用者がシーンのDescriptorへ
        /// 手で写したときか、MA Native Facial Trackingのコンポーネントが同じ名前のSetを持っているとき。
        /// 後者は本ツールの出力ではないSetを消すことになるため、呼び出し側が警告する
        /// </summary>
        public static FaceTrackingWriteResult Write(
            GameObject avatarRoot,
            SkinnedMeshRenderer targetRenderer,
            FaceTrackingBlendshapesSetPlan plan)
        {
#if KX_VRC_NATIVE_FACE_TRACKING
            var descriptor = avatarRoot != null ? avatarRoot.GetComponent<VRCAvatarDescriptor>() : null;
            if (descriptor == null)
            {
                return new FaceTrackingWriteResult(FaceTrackingWriteStatus.DescriptorNotFound);
            }

            var mismatch = FindKeyMismatch();
            if (mismatch != null)
            {
                return new FaceTrackingWriteResult(FaceTrackingWriteStatus.KeyMismatch, mismatchDetail: mismatch);
            }

            var set = new VRCAvatarDescriptor.FaceTrackingBlendshapesSet
            {
                setName = FaceTrackingBlendshapesSetTable.SetName,
                setWeight = 1f,
                faceTrackingBlendshapeNames = (string[])plan.BlendShapeNames.Clone(),
                faceTrackingBlendshapeMultipliers = Filled((int)VRCAvatarDescriptor.FaceTrackingKey.Max, 1f),
                visemeBlendshapeNames = SelectVisemeNames(
                    ReadLipSyncVisemes(descriptor, targetRenderer),
                    (int)VRC_AvatarDescriptor.Viseme.Count,
                    targetRenderer != null ? targetRenderer.sharedMesh : null),
                visemeBlendshapeMultipliers = Filled((int)VRC_AvatarDescriptor.Viseme.Count, 1f),
            };

            if (descriptor.faceTrackingBlendshapesSetList == null)
            {
                descriptor.faceTrackingBlendshapesSetList = new List<VRCAvatarDescriptor.FaceTrackingBlendshapesSet>();
            }

            int replacedSetCount = descriptor.faceTrackingBlendshapesSetList.RemoveAll(
                existing => existing != null && existing.setName == FaceTrackingBlendshapesSetTable.SetName);
            descriptor.faceTrackingBlendshapesSetList.Add(set);

            if (descriptor.faceTrackingMeshes == null)
            {
                descriptor.faceTrackingMeshes = new List<SkinnedMeshRenderer>();
            }

            bool meshLimitReached = false;
            if (targetRenderer != null && !descriptor.faceTrackingMeshes.Contains(targetRenderer))
            {
                if (descriptor.faceTrackingMeshes.Count(mesh => mesh != null) >= FaceTrackingMeshLimit)
                {
                    meshLimitReached = true;
                }
                else
                {
                    descriptor.faceTrackingMeshes.Add(targetRenderer);
                }
            }

            // Use All Tracking Keysが無効だと、受け取るキーは基本キー（視線とまばたき、FaceTrackingKeyの0〜9）に
            // 限られ、Setに書いた顎・頬・口などの割り当てが動かない。Setは全キーを前提にしているので、併せて有効にする
            descriptor.enableFaceTracking = true;
            descriptor.useAllTrackingKeys = true;

            return new FaceTrackingWriteResult(
                FaceTrackingWriteStatus.Written,
                meshLimitReached,
                replacedSetCount: replacedSetCount);
#else
            return new FaceTrackingWriteResult(FaceTrackingWriteStatus.Unsupported);
#endif
        }

        /// <summary>
        /// Setのビゼーム欄へ書く名前を決める。DescriptorのLip Syncに設定済みのビゼームを写し、
        /// 未設定のものと、対象メッシュに無いものは空にする。
        ///
        /// Lip Syncのモード「Viseme Blend Shape Face Tracking」では、ビゼームはDescriptorのLip Syncの欄ではなく
        /// Setのビゼーム欄を通して動く。欄が空のままだと、利用者がそのモードへ切り替えたときに口パクが止まる。
        /// 従来のモード「Viseme Blend Shape」ではSetのビゼーム欄は使われないので、書いても動きは変わらない
        /// </summary>
        /// <param name="lipSyncVisemes">DescriptorのLip Syncのビゼーム（ビゼームの番号順）。写せないときはnull</param>
        /// <param name="visemeCount">SDKのビゼームの数</param>
        /// <param name="mesh">Setを適用するメッシュ</param>
        internal static string[] SelectVisemeNames(string[] lipSyncVisemes, int visemeCount, Mesh mesh)
        {
            var names = new string[visemeCount];
            for (int i = 0; i < visemeCount; i++)
            {
                string name = lipSyncVisemes != null && i < lipSyncVisemes.Length ? lipSyncVisemes[i] : null;
                bool usable = !string.IsNullOrEmpty(name) && mesh != null && mesh.GetBlendShapeIndex(name) >= 0;
                names[i] = usable ? name : string.Empty;
            }

            return names;
        }

#if KX_VRC_NATIVE_FACE_TRACKING
        /// <summary>
        /// DescriptorのLip Syncからビゼームのシェイプキー名を読む。
        /// ビゼームをシェイプキーで動かすモードで、その対象が今回のメッシュのときだけ返す。
        /// 別のメッシュのビゼームは名前が合うとは限らないので写さない
        /// </summary>
        private static string[] ReadLipSyncVisemes(VRCAvatarDescriptor descriptor, SkinnedMeshRenderer targetRenderer)
        {
            // 「Viseme Blend Shape Face Tracking」は3.10.6の列挙体に無いことがあるので、名前で判定する
            bool usesVisemeShapes = descriptor.lipSync.ToString().StartsWith("VisemeBlendShape", StringComparison.Ordinal);
            if (!usesVisemeShapes || targetRenderer == null || descriptor.VisemeSkinnedMesh != targetRenderer)
            {
                return null;
            }

            return descriptor.VisemeBlendShapes;
        }

        /// <summary>
        /// 対応表のキーの並びがSDKの列挙体と一致するか確かめる。
        /// Setはキーの番号を添字にした配列なので、順序が1つずれると全部の割り当てが別のキーへ行く。
        /// 一致しないときはその内容を返し、一致するときはnull
        /// </summary>
        private static string FindKeyMismatch()
        {
            int sdkCount = (int)VRCAvatarDescriptor.FaceTrackingKey.Max;
            if (sdkCount != FaceTrackingBlendshapesSetTable.KeyCount)
            {
                return $"FaceTrackingKey.Max = {sdkCount}, table = {FaceTrackingBlendshapesSetTable.KeyCount}";
            }

            int index = 0;
            foreach (var keyName in FaceTrackingBlendshapesSetTable.GetKeyNames())
            {
                var sdkName = Enum.GetName(typeof(VRCAvatarDescriptor.FaceTrackingKey), index);
                if (sdkName != keyName)
                {
                    return $"[{index}] SDK = {sdkName}, table = {keyName}";
                }

                index++;
            }

            return null;
        }

        private static T[] Filled<T>(int length, T value)
        {
            var array = new T[length];
            for (int i = 0; i < length; i++)
            {
                array[i] = value;
            }

            return array;
        }
#endif
    }
}
