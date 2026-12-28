#nullable enable
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Discord;

namespace TownOfPancake
{
    [HarmonyPatch]
    public static class DiscordApplicationIdPatch
    {
        private const long ApplicationId = 1586502399575461941L;
        private static ConstructorInfo? _targetConstructor;

        private static bool Prepare()
        {
            Type? discordType = AccessTools.TypeByName("Discord.Discord");

            if (discordType == null)
            {
                Logger.Error("Could not find Discord.Discord. The Discord Game SDK constructor was not patched.", "DiscordRPC");
                return false;
            }

            _targetConstructor = discordType
                .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(constructor =>
                {
                    ParameterInfo[] parameters = constructor.GetParameters();
                    return parameters.Length == 2 &&
                        parameters[0].ParameterType == typeof(long) &&
                        parameters[1].ParameterType == typeof(ulong);
                });

            if (_targetConstructor == null)
            {
                string signatures = string.Join(" | ", discordType
                    .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Select(constructor => constructor.ToString()));

                Logger.Error($"Could not find the Discord Game SDK constructor with (long, ulong). Found: {signatures}", "DiscordRPC");
                return false;
            }

            Logger.Info($"Found Discord Game SDK constructor: {_targetConstructor}", "DiscordRPC");
            return true;
        }

        private static MethodBase TargetMethod()
        {
            return _targetConstructor!;
        }

        private static void Prefix(ref long __0)
        {
            long originalApplicationId = __0;
            Logger.Info($"Discord Game SDK constructor called with application ID {originalApplicationId}.", "DiscordRPC");
            __0 = ApplicationId;
            Logger.Info($"Replaced Discord application ID {originalApplicationId} with TOP application ID {ApplicationId}.", "DiscordRPC");
        }

        private static void Postfix()
        {
            Logger.Info("Discord Game SDK constructor completed.", "DiscordRPC");
        }
    }

    [HarmonyPatch(typeof(ActivityManager), nameof(ActivityManager.UpdateActivity))]
    public static class DiscordActivityPatch
    {
        private static bool _activityLogged;

        private static void Prefix(ref Activity __0)
        {
            string details = $"TOP v{Main.PluginVersion}";
            __0.Details = details;

            if (!_activityLogged)
            {
                Logger.Info($"Discord UpdateActivity intercepted. Setting details to '{details}'.", "DiscordRPC");
                _activityLogged = true;
            }
        }
    }
}
