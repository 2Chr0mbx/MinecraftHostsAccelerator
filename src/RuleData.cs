using System;

namespace MinecraftHostsAccelerator
{
    /// <summary>
    /// The Minecraft rule from UsbEAm Hosts Editor 3.62 (rule 40028): 9 domains and 90 candidate IPs.
    /// The candidate order is the original order shown by the editor and is used as the tie-breaker.
    /// </summary>
    public static class RuleData
    {
        public const string Marker = "#MC_ACCEL";
        public const int Port = 443;
        public const int DefaultTimeoutMs = 1500;

        public static readonly string[] Domains =
        {
            "resources.download.minecraft.net",
            "libraries.minecraft.net",
            "launcher.mojang.com",
            "launchermeta.mojang.com",
            "sessionserver.mojang.com",
            "api.minecraftservices.com",
            "textures.minecraft.net",
            "redstone-launcher.mojang.com",
            "api.mojang.com"
        };

        public static readonly string[] CandidateIps =
        {
            "13.107.213.50",
            "13.107.246.50",
            "13.107.246.49",
            "13.107.213.49",
            "13.107.246.39",
            "13.107.213.39",
            "13.107.246.47",
            "13.107.213.47",
            "13.107.246.59",
            "13.107.213.59",
            "13.107.246.68",
            "13.107.213.68",
            "13.107.246.69",
            "13.107.213.69",
            "13.107.219.45",
            "13.107.227.45",
            "13.107.246.35",
            "13.107.213.35",
            "13.107.246.44",
            "13.107.213.44",
            "13.107.246.40",
            "13.107.213.40",
            "13.107.213.33",
            "13.107.246.33",
            "13.107.246.41",
            "13.107.213.41",
            "13.107.213.53",
            "13.107.246.53",
            "13.107.213.42",
            "13.107.246.42",
            "13.107.246.51",
            "13.107.213.51",
            "13.107.246.43",
            "13.107.213.43",
            "13.107.213.60",
            "13.107.246.60",
            "13.107.219.36",
            "13.107.227.36",
            "13.107.246.57",
            "13.107.213.57",
            "13.107.246.18",
            "13.107.246.55",
            "13.107.213.55",
            "13.107.246.64",
            "13.107.213.64",
            "13.107.246.31",
            "13.107.213.31",
            "2620:1ec:bdf::55",
            "2620:1ec:46::55",
            "2620:1ec:40::43",
            "2620:1ec:49::43",
            "2620:1ec:46::43",
            "2620:1ec:bdf::43",
            "2620:1ec:bdf::31",
            "2620:1ec:46::31",
            "2620:1ec:bdf::63",
            "2620:1ec:46::63",
            "2620:1ec:46::59",
            "2620:1ec:bdf::59",
            "2620:1ec:46::49",
            "2620:1ec:bdf::49",
            "2620:1ec:46::40",
            "2620:1ec:bdf::40",
            "2620:1ec:bdf::48",
            "2620:1ec:46::48",
            "2620:1ec:40::62",
            "2620:1ec:49::62",
            "2620:1ec:bdf::39",
            "2620:1ec:46::39",
            "2620:1ec:bdf::62",
            "2620:1ec:46::62",
            "2620:1ec:40::63",
            "2620:1ec:49::63",
            "2620:1ec:bdf::44",
            "2620:1ec:46::44",
            "2620:1ec:bdf::70",
            "2620:1ec:bdf::57",
            "2620:1ec:46::57",
            "2620:1ec:40::33",
            "2620:1ec:49::33",
            "2620:1ec:bdf::51",
            "2620:1ec:46::51",
            "2620:1ec:40::44",
            "2620:1ec:49::44",
            "2620:1ec:bdf::52",
            "2620:1ec:46::52",
            "2620:1ec:46::61",
            "2620:1ec:bdf::61",
            "2620:1ec:40::53",
            "2620:1ec:49::53"
        };
    }
}
