using UnityEngine;
using ARKitBlendShapeGenerator.UseCase;

namespace ARKitBlendShapeGenerator
{
    /// <summary>
    /// メッシュのARKit名のシェイプキーをUnified Expressions名へ変換する処理を、他のパッケージへ公開する。
    ///
    /// Kx VRC NativeFT Manager が、アバターに本ツールのコンポーネントが無いときに、
    /// ビルド用の複製の上でARKitのシェイプキーからUEのシェイプキーを作るための入口。
    /// 変換は出力名をUnified Expressionsにしたときの既存ARKitシェイプキーの変換と同じで、
    /// browInnerUpやcheekPuffなどUEで左右・上下に分かれるものは変形を分けて書く。
    /// Managerはこの型をリフレクションで引くので、型名・メソッド名・引数と戻り値の型は変えない
    /// </summary>
    public static class UnifiedExpressionsConversion
    {
        /// <summary>
        /// レンダラーのメッシュにあるARKit名のシェイプキーから、UE名のシェイプキーを書き足す。
        /// 戻り値は書き足したシェイプキー名。
        ///
        /// 書き足すものが無ければメッシュは差し替えず、空の配列を返す。
        /// 書き足したときは複製したメッシュをレンダラーへ差し替える。元のメッシュアセットは変えないので、
        /// ビルド用のアバターの複製に対して呼ぶこと
        /// </summary>
        public static string[] ConvertArkitShapes(SkinnedMeshRenderer renderer)
        {
            return GenerateBlendShapesUseCase.ConvertArkitToUnifiedExpressions(renderer).ToArray();
        }

        /// <summary>
        /// レンダラーのメッシュへ、ARKitに対応する形が無いUnified Expressionsのキー（CheekSuckやJawBackwardなど）の
        /// シェイプキーを書き足す。戻り値は書き足したシェイプキー名。
        ///
        /// 本ツールのコンポーネントで「UE専用シェイプキーを追加で生成する」をオンにしたときの自動生成と同じで、
        /// 瞳の縮小・拡大のシェイプキーからの自動マッピングと、口領域の頂点を動かす手続き的生成を行う。
        /// コンポーネントの設定が無いので、手続き的生成は強度1.0で必ず行う。
        /// <see cref="ConvertArkitShapes"/>が行うARKit名からの変換は含まないので、両方が要るときは続けて呼ぶ。
        ///
        /// 書き足すものが無ければメッシュは差し替えず、空の配列を返す。
        /// 書き足したときは複製したメッシュをレンダラーへ差し替える。元のメッシュアセットは変えないので、
        /// ビルド用のアバターの複製に対して呼ぶこと
        /// </summary>
        public static string[] GenerateUnifiedExpressionsOnlyShapes(SkinnedMeshRenderer renderer)
        {
            return GenerateBlendShapesUseCase.GenerateUnifiedExpressionsOnlyShapes(renderer).ToArray();
        }
    }
}
