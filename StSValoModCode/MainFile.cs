using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using StSValoMod.StSValoModCode.Core;

namespace StSValoMod.StSValoModCode;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "StSValoMod";
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();
        Harmony harmony = new(ModId);
        harmony.PatchAll(assembly);
        Logger.Info("StSValoMod initialized.");
        _ = Task.Run(() => AutoUpdate.CheckAsync(message => Logger.Info(message)))
            .ContinueWith(task => Logger.Info($"Auto-update failed: {task.Exception!.GetBaseException().Message}"),
                TaskContinuationOptions.OnlyOnFaulted);
    }
}
