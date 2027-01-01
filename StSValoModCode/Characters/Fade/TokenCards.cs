using StSValoMod.StSValoModCode.Core.Ultimate;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using StSValoMod.StSValoModCode.Core;
using StSValoMod.StSValoModCode.Core.Rules;

namespace StSValoMod.StSValoModCode.Characters.Fade;

public sealed class Nightfall() : FadeCard(0, CardType.Skill, CardRarity.Token, TargetType.AllEnemies)
{
    public override Godot.Material CreateCustomFrameMaterial => UltCardVisual.CreateFoil(chamber: false, fade: true);
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("Decay", 6), new IntVar("Weak", 2)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        foreach (var enemy in Enemies)
        {
            await Decay(context, enemy, Value("Decay"));
        }
        await FadeCombat.Trail(Owner, context, Enemies, 2, this);
        foreach (var enemy in Enemies)
        {
            await Apply<WeakPower>(context, enemy, Value("Weak"));
        }
        await Unseal(context, all: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Decay"].UpgradeValueBy(3);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}
