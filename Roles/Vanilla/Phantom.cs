using AmongUs.GameOptions;
using TownOfPancake.Roles.Core;
using TownOfPancake.Roles.Core.Interfaces;

namespace TownOfPancake.Roles.Vanilla;

public sealed class Phantom : RoleBase, IImpostor
{
    public Phantom(PlayerControl player) : base(RoleInfo, player) { }
    public static readonly SimpleRoleInfo RoleInfo = SimpleRoleInfo.CreateForVanilla(typeof(Phantom), player => new Phantom(player), RoleTypes.Phantom);
}
