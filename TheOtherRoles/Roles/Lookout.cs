using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TheOtherRoles.MetaContext;
using TheOtherRoles.Modules;
using UnityEngine;
using static TheOtherRoles.Patches.PlayerControlFixedUpdatePatch;
using static TheOtherRoles.TheOtherRoles;

namespace TheOtherRoles.Roles;

[TORRPCHolder]
public class Lookout: RoleBase<Lookout>
{
    public static Color32 color = new Color(0.2f, 1f, 0.4f, 1f);
    public PlayerControl currentTarget;
    public Lookout()
    {
        RoleId = roleId = RoleId.Lookout;
        currentTarget = null;
        remainingWatches = maxWatches;
        watched = [];
    }

    public static float cooldown;
    public static bool resetTargets;
    public static int maxWatches;
    public int remainingWatches;

    public override void FixedUpdate()
    {
        if (PlayerControl.LocalPlayer != player || PlayerControl.LocalPlayer.Data.IsDead || remainingWatches == 0) return;
        var untargetables = new List<PlayerControl>();
        foreach (var p in watched.Keys)
        {
            var player = Helpers.playerById(p);
            if (player != null) untargetables.Add(player);
        }
        currentTarget = setTarget(untargetablePlayers: untargetables);
        setPlayerOutline(currentTarget, color);
    }

    public Dictionary<byte, List<RoleInfo>> watched = [];

    public override void OnMeetingEnd(PlayerControl exiled = null)
    {
        if (resetTargets)
        {
            watched.Clear();
            remainingWatches = maxWatches;
        }
        else
        {
            List<byte> toRemove = [];
            foreach (var (key, value) in watched)
            {
                value.Clear();
                if (Helpers.playerById(key)?.Data?.IsDead == true || Helpers.playerById(key)?.Data?.Disconnected == true) toRemove.Add(key);
            }
            foreach (var key in toRemove)
            {
                watched.Remove(key);
            }
        }
    }

    private static Sprite buttonSprite;
    public static Sprite getButtonSprite()
    {
        if (buttonSprite) return buttonSprite;
        buttonSprite = Helpers.loadSpriteFromResources("TheOtherRoles.Resources.LookoutButton.png", 115f);
        return buttonSprite;
    }

    public static RemoteProcess<(byte lookoutId, byte playerId)> RpcWatch = new("LookoutWatch", (message, _) =>
    {
        var lookout = Helpers.playerById(message.lookoutId);
        var player = Helpers.playerById(message.playerId);
        if (lookout == null || player == null) return;
        var lookoutRole = getRole(lookout);
        lookoutRole.watched.TryAdd(message.playerId, []);
        lookoutRole.remainingWatches--;
    });

    public static RemoteProcess<(byte lookoutId, byte playerId, byte watchedId)> RpcObserve = new("LookoutObserve", (message, _) =>
    {
        var lookout = Helpers.playerById(message.lookoutId);
        var player = Helpers.playerById(message.playerId);
        if (lookout == null || player == null) return;
        var lookoutRole = getRole(lookout);
        if (lookoutRole.watched.TryGetValue(message.watchedId, out var roleList))
        {
            var roleInfo = RoleInfo.getRoleInfoForPlayer(player, false, true).FirstOrDefault();
            roleList.TryAdd(roleInfo);
        }
    });

    public override void OnMeetingStart()
    {
        if (player != null && (PlayerControl.LocalPlayer == player || Helpers.shouldShowGhostInfo()) && !player.Data.IsDead)
        {
            foreach (var (playerId, roleList) in watched)
            {
                var player = Helpers.playerById(playerId);
                if (player == null) continue;
                string msg = "";
                if (roleList.Count == 0)
                {
                    msg = string.Format(ModTranslation.getString("lookoutNoInteraction"), player.Data.PlayerName);
                    if (PlayerControl.LocalPlayer == this.player)
                        _ = new StaticAchievementToken("lookout.another1");
                }
                else
                {
                    var roles = roleList.OrderBy(x => Guid.NewGuid());
                    msg = string.Format(ModTranslation.getString("lookoutRoleInteraction"), player.Data.PlayerName) + string.Join(", ", roles.Select(r => r.name));
                    if (roleList.Any(x => x.isImpostor) && PlayerControl.LocalPlayer == this.player)
                        _ = new StaticAchievementToken("lookout.challenge");
                }

                if (!string.IsNullOrWhiteSpace(msg))
                {
                    RPCProcedure.AddFakeChat(this.player.Data, Helpers.cs(color, ModTranslation.getString("lookoutInfoText")), msg);
                    if (PlayerControl.LocalPlayer == this.player)
                    {
                        MeetingOverlayHolder.RegisterOverlay(TORGUIContextEngine.API.VerticalHolder(GUIAlignment.Left,
                        new TORGUIText(GUIAlignment.Left, TORGUIContextEngine.API.GetAttribute(AttributeAsset.OverlayTitle), new TranslateTextComponent("lookoutInfoText")),
                        new TORGUIText(GUIAlignment.Left, TORGUIContextEngine.API.GetAttribute(AttributeAsset.OverlayContent), new RawTextComponent(msg)))
                        , MeetingOverlayHolder.IconsSprite[6], color);
                    }
                }
            }
        }
    }

    public static void clearAndReload()
    {
        cooldown = CustomOptionHolder.lookoutWatchCooldown.getFloat();
        resetTargets = CustomOptionHolder.lookoutResetTargets.getBool();
        maxWatches = Mathf.RoundToInt(CustomOptionHolder.lookoutNumberOfWatches.getFloat());
        players = [];
    }
}
