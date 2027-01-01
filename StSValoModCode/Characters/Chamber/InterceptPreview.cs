using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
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
            enemy.HpDisplay.IsInfinite() || enemy.CombatState?.CurrentSide != CombatSide.Player) return;

        int decay = enemy.GetPowerAmount<NightmareDecayPower>();
        int loss = enemy.Monster?.IntendsToAttack == true ? Forecast(enemy) : 0;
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

    private static int Forecast(Creature enemy)
    {
        var state = enemy.CombatState!;
        int previousAttacks = 0;
        foreach (var previous in state.Enemies)
        {
            if (previous == enemy) break;
            if (!previous.IsAlive || previous.Monster?.IntendsToAttack != true ||
                previous.GetPower<PoisonPower>()?.CalculateTotalDamageNextTurn() >= previous.CurrentHp) continue;
            previousAttacks++;
        }

        int loss = 0;
        int block = enemy.Block;
        int artifact = enemy.GetPowerAmount<ArtifactPower>();
        bool vulnerable = false;
        foreach (var player in state.Players)
        {
            var owner = player.Creature;
            if (owner.IsDead) continue;
            // Trademark applies Weak then Vulnerable before each shot, in player order.
            if (owner.GetPowerAmount<TrademarkPower>() > previousAttacks)
            {
                vulnerable |= artifact < 2;
                artifact = Math.Max(0, artifact - 2);
            }
            int amount = owner.GetPowerAmount<InterceptPower>();
            if (owner.GetPower<AbsolutePerimeterPower>() is { } perimeter)
                amount += perimeter.Counter * owner.GetPowerAmount<DefenseCountPower>();
            for (int i = 0; i < previousAttacks && amount > 0; i++) amount /= 2;
            if (amount <= 0) continue;

            decimal raw = ChamberCombat.InterceptDamage(owner, enemy, amount, vulnerable);
            decimal damage = Hook.ModifyDamage(state.RunState, state, enemy, owner, raw, ValueProp.Unpowered,
                null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
            // A dry run never spends Block. Only the unspent portion can absorb the next shot.
            var props = ValueProp.Unpowered;
            if (enemy.Block > 0 && (block < enemy.Block || Hook.ShouldClearBlock(state, enemy, out _)))
            {
                if (block == enemy.Block) block = 0;
                decimal absorbed = Math.Min(damage, block);
                block -= (int)absorbed;
                damage -= absorbed;
                props |= ValueProp.Unblockable;
            }
            foreach (var hit in CreatureCmd.GetDamageResultsPreview(state.RunState, state, enemy, damage, props,
                         owner, null, DamagePreviewTiming.Immediate))
            {
                if (hit.Receiver != enemy) continue;
                block -= hit.BlockedDamage;
                loss += hit.UnblockedDamage;
            }
            if (loss >= enemy.CurrentHp) break;
        }
        return loss;
    }
}
