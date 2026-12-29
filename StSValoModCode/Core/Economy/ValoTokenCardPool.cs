using BaseLib.Abstracts;
using Godot;

namespace StSValoMod.StSValoModCode.Core.Economy;

public sealed class ValoTokenCardPool : CustomCardPoolModel
{
    public const string PoolTitle = "ValoTokens";

    public override string Title => PoolTitle;
    public override string EnergyColorName => "colorless";
    public override string CardFrameMaterialPath => "card_frame_colorless";
    public override Color DeckEntryCardColor => new("38bdf8");
    public override bool IsColorless => true;
    public override bool IsShared => true;
    public override bool SeenByDefault => false;
}
