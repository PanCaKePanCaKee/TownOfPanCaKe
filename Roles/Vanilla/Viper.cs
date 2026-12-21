using AmongUs.GameOptions;
using TownOfPancake.Roles.Core;
using TownOfPancake.Roles.Core.Interfaces;

namespace TownOfPancake.Roles.Vanilla;

public sealed class Viper : RoleBase, IImpostor
{
    public Viper(PlayerControl player) : base(RoleInfo, player) { }
    public static readonly SimpleRoleInfo RoleInfo = SimpleRoleInfo.CreateForVanilla(typeof(Viper), player => new Viper(player), RoleTypes.Viper);
}
