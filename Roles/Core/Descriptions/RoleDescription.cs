using System.Text;

namespace TownOfPancake.Roles.Core.Descriptions;

public abstract class RoleDescription
{
    public RoleDescription(SimpleRoleInfo roleInfo)
    {
        RoleInfo = roleInfo;
    }

    public SimpleRoleInfo RoleInfo { get; }
    /// <summary>イントロなどで表示される短い文</summary>
    public abstract string Blurb { get; }
    /// <summary>
    /// ヘルプコマンドで使用される長い説明文<br/>
    /// AmongUs2023.7.12時点で，Impostor, Crewmateに関してはバニラ側でロング説明文が未実装のため「タスクを行う」と表示される
    /// </summary>
    public abstract string Description { get; }
    public string FullFormatHelp => BuildFullFormatHelp(includeBasis: true);
    public string FullFormatHelpWithoutBasis => BuildFullFormatHelp(includeBasis: false);

    private string BuildFullFormatHelp(bool includeBasis)
    {
        var builder = new StringBuilder(256);
        // 役職名と説明文
        builder.AppendFormat("{0}\n", Translator.GetRoleString(RoleInfo.RoleName.ToString()).Color(RoleInfo.RoleColor.ToReadableColor()));
        builder.AppendFormat("{0}\n", Description);
        // 陣営
        builder.AppendLine();
        //   マッドメイトはインポスター陣営
        var roleTeam = RoleInfo.CustomRoleType == CustomRoleTypes.Madmate ? CustomRoleTypes.Impostor : RoleInfo.CustomRoleType;
        builder.AppendFormat(
            "<b>{0}:</b> {1}\n",
            Translator.GetString("Team"),
            Translator.GetString($"CustomRoleTypes.{roleTeam}")
        );
        if (includeBasis)
        {
            // バニラ役職判定
            builder.AppendLine();
            builder.AppendLine(Translator.GetString("Basis"));
            builder.AppendLine(Translator.GetString(RoleInfo.BaseRoleType.Invoke().ToString()));
        }
        return builder.ToString();
    }

    public const string FirstHeaderSize = "130%";
    public const string SecondHeaderSize = "100%";
    public const string BodySize = "70%";
    public const string BlankLineSize = "30%";
}
