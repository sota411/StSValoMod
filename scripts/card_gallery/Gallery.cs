using StSValoMod.StSValoModCode.Characters.Clove;
using StSValoMod.StSValoModCode.Characters.Fade;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using StSValoMod.StSValoModCode.Characters.Chamber;
using StSValoMod.StSValoModCode.Characters.Jett;
using StSValoMod.StSValoModCode.Characters.Jett.Cards;
using StSValoMod.StSValoModCode.Core.Economy;

[ModInitializer(nameof(Initialize))]
public static class Gallery
{
    private static readonly SceneTree Tree = (SceneTree)Engine.GetMainLoop();

    public static void Initialize()
    {
        Tree.CreateTimer(1).Timeout += async () =>
        {
            try
            {
                await NGame.Instance.GameStartupComplete;
                await Render();
                GD.Print("GALLERY PASS");
                Tree.Quit();
            }
            catch (Exception ex)
            {
                GD.Print("GALLERY FAIL " + ex);
                Tree.Quit(2);
            }
        };
    }

    private static async Task Render()
    {
        TestMode.IsOn = true;
        MegaCrit.Sts2.Core.Context.LocalContext.NetId = 1;
        var jett = Player.CreateForNewRun<JettCharacter>(UnlockState.all, 1);
        var chamber = Player.CreateForNewRun<ChamberCharacter>(UnlockState.all, 2);
        var fade = Player.CreateForNewRun<FadeCharacter>(UnlockState.all, 3);
        var clove = Player.CreateForNewRun<CloveCharacter>(UnlockState.all, 4);
        var run = RunState.CreateForTest(new[] { jett, chamber, fade, clove }, seed: "GALLERY");
        var state = new CombatState(ModelDb.Encounter<BattlewornDummyEventV1Encounter>().ToMutable(), run);
        state.AddPlayer(jett);
        state.AddPlayer(chamber);
        state.AddPlayer(fade);
        state.AddPlayer(clove);
        TestMode.IsOn = false;

        // Freeze animated shaders only in this disposable renderer.
        foreach (var path in new[]
        {
            "res://StSValoMod/shaders/ultimate_card_frame.gdshader",
            "res://StSValoMod/shaders/nightmare.gdshader",
            "res://StSValoMod/shaders/nightmare_card_aura.gdshader"
        })
        {
            var shader = ResourceLoader.Load<Shader>(path);
            if (shader != null) shader.Code = shader.Code.Replace("TIME", "0.0");
        }
        using var index = new StreamWriter("cards.tsv");
        var models = ModelDb.AllCards.Where(c => c.GetType().Assembly == typeof(ChamberCard).Assembly);
        foreach (var group in models.GroupBy(c => (
            Agent: c switch
            {
                CloveCard or CloveBuyOption => "clove",
                FadeCard or FadeBuyOption => "fade",
                ChamberCard or ChamberBuyOption => "chamber",
                JettCardBase or ValoBuyOptionCard => "jett",
                _ => throw new InvalidDataException(c.Id.ToString())
            },
            Section: c switch
            {
                ValoBuyOptionCard => "Buy",
                BespokeWeapon => "Weapon",
                _ => c.Rarity.ToString()
            })))
        {
            var (agent, section) = group.Key;
            int page = 0;
            foreach (var chunk in group.OrderBy(c => c.Id.Entry, StringComparer.Ordinal).Chunk(20))
            {
                string file = $"{agent}-{section.ToLowerInvariant()}-{++page}";
                var viewport = new SubViewport
                {
                    Size = new Vector2I(2008, 48 + 673 * ((chunk.Length + 3) / 4)),
                    RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
                };
                Tree.Root.AddChild(viewport);
                viewport.AddChild(new ColorRect { Color = new Color("101b27"), Size = viewport.Size });
                for (int i = 0; i < chunk.Length; i++)
                {
                    var owner = agent switch
                    {
                        "jett" => jett,
                        "chamber" => chamber,
                        "fade" => fade,
                        "clove" => clove,
                        _ => throw new InvalidDataException(agent)
                    };
                    var card = state.CreateCard(chunk[i], owner);
                    var node = NCard.Create(card);
                    viewport.AddChild(node);
                    node.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);
                    node.GetNodeOrNull<GpuParticles2D>("CardContainer/CardSparkles")?.Hide();
                    node.Body.GetNodeOrNull<CanvasItem>("UltGlow")?.Hide();
                    node.Scale = Vector2.One * 1.5f;
                    int row = i / 4;
                    int empty = 4 - Math.Min(4, chunk.Length - row * 4);
                    node.Position = new Vector2(269 + empty * 245 + i % 4 * 490, 360.5f + row * 673);
                    index.WriteLine($"{agent}\t{section}\t{file}\t{card.Id.Entry}\t{card.Title}");
                }
                for (int i = 0; i < 3; i++)
                    await Tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
                await Tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = viewport.GetTexture().GetImage();
                if (image.SaveJpg(file + ".jpg", 0.94f) != Error.Ok) throw new IOException(file);
                viewport.QueueFree();
            }
        }
    }
}
