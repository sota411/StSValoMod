using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Powers;
using StSValoMod.StSValoModCode.Characters.Fade;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;

namespace StSValoMod.StSValoModCode.Characters.Chamber;

[HarmonyPatch(typeof(NHealthBar), "RefreshForeground")]
internal static class InterceptPreview
{
    private const string ShaderPath = "res://StSValoMod/shaders/intercept_preview.gdshader";

    [HarmonyPostfix]
    private static void Show(NHealthBar __instance, Creature ____creature, Control ____hpForeground)
    {
        if (!__instance.IsNodeReady() || ____hpForeground == null) return;
        var material = ____hpForeground.Material as ShaderMaterial;
        if (____hpForeground.Material != null && material?.Shader?.ResourcePath != ShaderPath) return;
        if (material != null) ____hpForeground.Material = null;
        if (____creature is { IsAlive: true, Player: { Character: FadeCharacter, PlayerCombatState: not null } fade } &&
            ____creature.CombatState?.CurrentSide == CombatSide.Player && ____hpForeground.Visible)
        {
            int penalty = FadeCombat.ForecastLoss(fade);
            if (penalty == 0) return;
            material ??= new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
            material.SetShaderParameter("nightmare", true);
            material.SetShaderParameter("start_x", ____hpForeground.Size.X * (____creature.CurrentHp - penalty) / ____creature.CurrentHp);
            ____hpForeground.Material = material;
            return;
        }
        var enemy = ____creature;
        if (!____hpForeground.Visible || enemy is not { IsAlive: true, IsEnemy: true } ||
            enemy.HpDisplay.IsInfinite() || enemy.CombatState?.CurrentSide != CombatSide.Player ||
            LocalContext.GetMe(enemy.CombatState) is not { Creature.IsAlive: true } player) return;

        int decay = enemy.GetPowerInstances<NightmareDecayPower>().Select(p => p.Amount).DefaultIfEmpty().Max();
        int loss = enemy.Monster?.IntendsToAttack == true ? Forecast(player.Creature, enemy) : 0;
        if (loss <= 0 && decay <= 0) return;

        // Poison shortens the foreground. Reserve the left edge for Doom.
        int remaining = enemy.CurrentHp - (enemy.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() ?? 0);
        int available = remaining - enemy.GetPowerAmount<DoomPower>();
        if (available <= 0) return;
        material ??= new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
        material.SetShaderParameter("nightmare", false);
        float width = ____hpForeground.Size.X;
        material.SetShaderParameter("decay_x", width * Math.Min(decay, remaining) / remaining);
        material.SetShaderParameter("start_x", width * (remaining - Math.Min(loss, available)) / remaining);
        ____hpForeground.Material = material;
    }

    private static int Forecast(Creature owner, Creature enemy)
    {
        int amount = owner.GetPowerAmount<InterceptPower>();
        if (owner.GetPower<AbsolutePerimeterPower>() is { } perimeter)
            amount += perimeter.Counter * owner.GetPowerAmount<DefenseCountPower>();
        if (amount <= 0) return 0;

        // CombatManager acts in enemy order. Multi-hit attacks consume one charge per attack command.
        int traps = owner.GetPowerAmount<TrademarkPower>();
        foreach (var previous in enemy.CombatState!.Enemies)
        {
            if (previous == enemy) break;
            if (!previous.IsAlive || previous.Monster?.IntendsToAttack != true ||
                previous.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() >= previous.CurrentHp) continue;
            traps--;
            amount /= 2;
            if (amount == 0) return 0;
        }

        decimal raw = ChamberCombat.InterceptDamage(owner, enemy, amount, traps > 0);
        var state = enemy.CombatState!;
        decimal damage = Hook.ModifyDamage(state.RunState, state, enemy, owner, raw, ValueProp.Unpowered,
            null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
        // Normal Block expires before the enemy attacks. Retained Block still absorbs the shot.
        var props = ValueProp.Unpowered;
        if (enemy.Block > 0 && Hook.ShouldClearBlock(state, enemy, out _)) props |= ValueProp.Unblockable;
        return CreatureCmd.GetDamageResultsPreview(state.RunState, state, enemy, damage, props, owner, null,
            DamagePreviewTiming.Immediate).Where(r => r.Receiver == enemy).Sum(r => r.UnblockedDamage);
    }
}
