using I = Smogon.Calc.Data.Interface;

namespace Smogon.Calc;

public static class State
{
    public sealed record Pokemon
    {
        public string? name { get; set; }
        public double? level { get; set; }
        public string? ability { get; set; }
        public bool? abilityOn { get; set; }
        public BoolOrGmax? isDynamaxed { get; set; }
        public double? dynamaxLevel { get; set; }
        public double? alliesFainted { get; set; }
        public string? boostedStat { get; set; }
        public string? item { get; set; }
        public string? gender { get; set; }
        public string? nature { get; set; }
        public I.PartialStatsTable? ivs { get; set; }
        public I.PartialStatsTable? evs { get; set; }
        public I.PartialStatsTable? boosts { get; set; }
        public double? originalCurHP { get; set; }
        public string? status { get; set; }
        public string? teraType { get; set; }
        public double? toxicCounter { get; set; }
        public string[]? moves { get; set; }
        public I.PartialSpecie? overrides { get; set; }
        public double? curHP { get; set; }
    }

    public sealed record Move
    {
        public string? name { get; set; }
        public bool? useZ { get; set; }
        public BoolOrGmax? useMax { get; set; }
        public bool? isCrit { get; set; }
        public bool? isStellarFirstUse { get; set; }
        public double? hits { get; set; }
        public double? timesUsed { get; set; }
        public double? timesUsedWithMetronome { get; set; }
        public I.PartialMove? overrides { get; set; }
        public string? ability { get; set; }
        public string? item { get; set; }
        public string? overrideMove { get; set; }
        public string? species { get; set; }
    }

    public sealed record Field
    {
        public string? gameType { get; set; }
        public string? weather { get; set; }
        public string? terrain { get; set; }
        public bool? isMagicRoom { get; set; }
        public bool? isWonderRoom { get; set; }
        public bool? isGravity { get; set; }
        public bool? isAuraBreak { get; set; }
        public bool? isFairyAura { get; set; }
        public bool? isDarkAura { get; set; }
        public bool? isBeadsOfRuin { get; set; }
        public bool? isSwordOfRuin { get; set; }
        public bool? isTabletsOfRuin { get; set; }
        public bool? isVesselOfRuin { get; set; }
        public Side? attackerSide { get; set; }
        public Side? defenderSide { get; set; }
    }

    public sealed record Side
    {
        public double? spikes { get; set; }
        public bool? steelsurge { get; set; }
        public bool? vinelash { get; set; }
        public bool? wildfire { get; set; }
        public bool? cannonade { get; set; }
        public bool? volcalith { get; set; }
        public bool? isSR { get; set; }
        public bool? isReflect { get; set; }
        public bool? isLightScreen { get; set; }
        public bool? isProtected { get; set; }
        public bool? isSeeded { get; set; }
        public bool? isNightmared { get; set; }
        public bool? isSaltCured { get; set; }
        public bool? isForesight { get; set; }
        public bool? isCharge { get; set; }
        public bool? isTailwind { get; set; }
        public bool? isHelpingHand { get; set; }
        public bool? isFlowerGift { get; set; }
        public bool? isPowerTrick { get; set; }
        public bool? isFriendGuard { get; set; }
        public bool? isAuroraVeil { get; set; }
        public bool? isBattery { get; set; }
        public bool? isPowerSpot { get; set; }
        public bool? isSteelySpirit { get; set; }
        public string? isSwitching { get; set; }
    }
}
