using AmongUs.GameOptions;
using TownOfPancake.Roles.Core;
using TownOfPancake.Roles.Core.Interfaces;

namespace TownOfPancake.Roles.Vanilla;

public sealed class Judge : RoleBase
{
    public Judge(PlayerControl player) : base(RoleInfo, player) { }
    public static readonly SimpleRoleInfo RoleInfo = SimpleRoleInfo.CreateForVanilla(typeof(Judge), player => new Judge(player), RoleTypes.Judge);
}
