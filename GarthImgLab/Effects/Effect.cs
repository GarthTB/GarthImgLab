namespace GarthImgLab.Effects;

using Colour;

closed record Effect {
    public abstract bool IsNoOp { get; }
    public abstract bool IsValid { get; }
}

closed record ImgEffect: Effect {
    public abstract void Apply(Img img);
}

closed record PxEffect: Effect {
    public abstract Tri Apply(Tri rgb);
}
