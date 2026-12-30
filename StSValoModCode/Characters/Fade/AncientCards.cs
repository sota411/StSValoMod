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

public sealed class NightmareHound() : FadeCard(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new IntVar("Bonus", 12), new IntVar("Decay", 4)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
        await Unseal(context, async () =>
        {
            await Attack(context, play, damage: Value("Bonus"), all: true);
            foreach (var enemy in Enemies)
            {
                await Decay(context, enemy, Value("Decay"));
                await Apply<WeakPower>(context, enemy, 2);
            }
        });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(4);
        DynamicVars["Decay"].UpgradeValueBy(2);
    }
}

public sealed class HeavyPrice() : NightmareCard(2, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy), ITomeCard
{
    internal override bool CanExhaustOnUnseal => false;
    private int _count;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(1, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await Attack(context, play);
    }

    internal override async Task OnUnsealed(PlayerChoiceContext context)
    {
        DynamicVars.Damage.BaseValue = NightmareRules.Price(++_count);
        await CreatureCmd.Damage(context, Owner.Creature, 5, ValueProp.Unpowered | ValueProp.Unblockable, Owner.Creature, this, null);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
