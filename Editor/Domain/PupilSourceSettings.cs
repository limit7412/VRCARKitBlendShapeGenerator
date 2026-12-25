namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// 瞳孔のキー（EyeConstrict / EyeDilation）を、どのシェイプキーから作るかの設定。
    ///
    /// 瞳の縮小・拡大のシェイプキーには、虹彩ごと動かすものと、黒目（瞳孔）だけを動かすものがある。
    /// 人の瞳孔は虹彩の中で大きさが変わるので、黒目だけを動かすほうが見た目が近い。
    /// ただし黒目のシェイプキーを持たないアバターもあるので、設定はどちらを優先するかだけを決める
    /// </summary>
    internal sealed class PupilSourceSettings
    {
        /// <summary>黒目だけを動かすシェイプキーがあれば、虹彩ごと動かすものより先に使う</summary>
        public bool UsePupilOnlyShapes { get; set; }

        /// <summary>縮小に使う黒目のシェイプキー名。空なら慣用の名前から探す</summary>
        public string ConstrictSource { get; set; }

        /// <summary>拡大に使う黒目のシェイプキー名。空なら慣用の名前から探す</summary>
        public string DilationSource { get; set; }

        /// <summary>
        /// 候補名をすべて並べるための設定。インスペクタの一覧表示のように、
        /// 特定のコンポーネントの設定によらず、探す名前を全部見せたい場面で使う
        /// </summary>
        public static PupilSourceSettings AllCandidates => new PupilSourceSettings { UsePupilOnlyShapes = true };
    }

    /// <summary>瞳孔のキーの元に選ばれたシェイプキーの種類</summary>
    internal enum PupilSourceKind
    {
        /// <summary>元にできるシェイプキーがメッシュに無い</summary>
        None,

        /// <summary>黒目（瞳孔）だけを動かすシェイプキー</summary>
        PupilOnly,

        /// <summary>虹彩ごと動かすシェイプキー（瞳小、瞳大など）</summary>
        WholeIris,
    }

    /// <summary>瞳孔のキーの元に選ばれるシェイプキー。無いときNameはnull</summary>
    internal readonly struct PupilSourceResolution
    {
        public readonly string Name;
        public readonly PupilSourceKind Kind;

        public PupilSourceResolution(string name, PupilSourceKind kind)
        {
            Name = name;
            Kind = kind;
        }
    }
}
