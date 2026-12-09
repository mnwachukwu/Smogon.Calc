namespace Smogon.Calc;

public class Field
{
    public string gameType { get; set; }
    public string? weather { get; set; }
    public string? terrain { get; set; }
    public bool isMagicRoom { get; set; }
    public bool isWonderRoom { get; set; }
    public bool isGravity { get; set; }
    public bool? isAuraBreak { get; set; }
    public bool? isFairyAura { get; set; }
    public bool? isDarkAura { get; set; }
    public bool? isBeadsOfRuin { get; set; }
    public bool? isSwordOfRuin { get; set; }
    public bool? isTabletsOfRuin { get; set; }
    public bool? isVesselOfRuin { get; set; }
    public Side attackerSide { get; set; }
    public Side defenderSide { get; set; }

    public Field(State.Field? field = null)
    {
        field ??= new();
        this.gameType = JS.or(field.gameType, "Singles");
        this.terrain = field.terrain;
        this.weather = field.weather;
        this.isMagicRoom = JS.truthy(field.isMagicRoom);
        this.isWonderRoom = JS.truthy(field.isWonderRoom);
        this.isGravity = JS.truthy(field.isGravity);
        this.isAuraBreak = field.isAuraBreak ?? false;
        this.isFairyAura = field.isFairyAura ?? false;
        this.isDarkAura = field.isDarkAura ?? false;
        this.isBeadsOfRuin = field.isBeadsOfRuin ?? false;
        this.isSwordOfRuin = field.isSwordOfRuin ?? false;
        this.isTabletsOfRuin = field.isTabletsOfRuin ?? false;
        this.isVesselOfRuin = field.isVesselOfRuin ?? false;

        this.attackerSide = new Side(field.attackerSide ?? new());
        this.defenderSide = new Side(field.defenderSide ?? new());
    }

    public bool hasWeather(params string?[] weathers)
    {
        return JS.truthy(this.weather) && weathers.Contains(this.weather);
    }

    public bool hasTerrain(params string?[] terrains)
    {
        return JS.truthy(this.terrain) && terrains.Contains(this.terrain);
    }

    public Field swap()
    {
        (this.attackerSide, this.defenderSide) = (this.defenderSide, this.attackerSide);
        return this;
    }

    public Field clone()
    {
        return new Field(new State.Field
        {
            gameType = this.gameType,
            weather = this.weather,
            terrain = this.terrain,
            isMagicRoom = this.isMagicRoom,
            isWonderRoom = this.isWonderRoom,
            isGravity = this.isGravity,
            attackerSide = this.attackerSide,
            defenderSide = this.defenderSide,
            isAuraBreak = this.isAuraBreak,
            isDarkAura = this.isDarkAura,
            isFairyAura = this.isFairyAura,
            isBeadsOfRuin = this.isBeadsOfRuin,
            isSwordOfRuin = this.isSwordOfRuin,
            isTabletsOfRuin = this.isTabletsOfRuin,
            isVesselOfRuin = this.isVesselOfRuin,
        });
    }
}

public class Side
{
    public double spikes { get; set; }
    public bool steelsurge { get; set; }
    public bool vinelash { get; set; }
    public bool wildfire { get; set; }
    public bool cannonade { get; set; }
    public bool volcalith { get; set; }
    public bool isSR { get; set; }
    public bool isReflect { get; set; }
    public bool isLightScreen { get; set; }
    public bool isProtected { get; set; }
    public bool isSeeded { get; set; }
    public bool isNightmared { get; set; }
    public bool isSaltCured { get; set; }
    public bool isForesight { get; set; }
    public bool isCharge { get; set; }
    public bool isTailwind { get; set; }
    public bool isHelpingHand { get; set; }
    public bool isFlowerGift { get; set; }
    public bool? isPowerTrick { get; set; }
    public bool isFriendGuard { get; set; }
    public bool isAuroraVeil { get; set; }
    public bool isBattery { get; set; }
    public bool isPowerSpot { get; set; }
    public bool isSteelySpirit { get; set; }
    public string? isSwitching { get; set; }

    public Side(State.Side? side = null)
    {
        side ??= new();
        this.spikes = JS.or(side.spikes, 0);
        this.steelsurge = JS.truthy(side.steelsurge);
        this.vinelash = JS.truthy(side.vinelash);
        this.wildfire = JS.truthy(side.wildfire);
        this.cannonade = JS.truthy(side.cannonade);
        this.volcalith = JS.truthy(side.volcalith);
        this.isSR = JS.truthy(side.isSR);
        this.isReflect = JS.truthy(side.isReflect);
        this.isLightScreen = JS.truthy(side.isLightScreen);
        this.isProtected = JS.truthy(side.isProtected);
        this.isSeeded = JS.truthy(side.isSeeded);
        this.isNightmared = JS.truthy(side.isNightmared);
        this.isSaltCured = JS.truthy(side.isSaltCured);
        this.isForesight = JS.truthy(side.isForesight);
        this.isCharge = JS.truthy(side.isCharge);
        this.isTailwind = JS.truthy(side.isTailwind);
        this.isHelpingHand = JS.truthy(side.isHelpingHand);
        this.isFlowerGift = JS.truthy(side.isFlowerGift);
        this.isPowerTrick = JS.truthy(side.isPowerTrick);
        this.isFriendGuard = JS.truthy(side.isFriendGuard);
        this.isAuroraVeil = JS.truthy(side.isAuroraVeil);
        this.isBattery = JS.truthy(side.isBattery);
        this.isPowerSpot = JS.truthy(side.isPowerSpot);
        this.isSteelySpirit = JS.truthy(side.isSteelySpirit);
        this.isSwitching = side.isSwitching;
    }

    public Side clone()
    {
        return new Side(this);
    }

    public static implicit operator State.Side(Side side)
    {
        return new State.Side
        {
            spikes = side.spikes,
            steelsurge = side.steelsurge,
            vinelash = side.vinelash,
            wildfire = side.wildfire,
            cannonade = side.cannonade,
            volcalith = side.volcalith,
            isSR = side.isSR,
            isReflect = side.isReflect,
            isLightScreen = side.isLightScreen,
            isProtected = side.isProtected,
            isSeeded = side.isSeeded,
            isNightmared = side.isNightmared,
            isSaltCured = side.isSaltCured,
            isForesight = side.isForesight,
            isCharge = side.isCharge,
            isTailwind = side.isTailwind,
            isHelpingHand = side.isHelpingHand,
            isFlowerGift = side.isFlowerGift,
            isPowerTrick = side.isPowerTrick,
            isFriendGuard = side.isFriendGuard,
            isAuroraVeil = side.isAuroraVeil,
            isBattery = side.isBattery,
            isPowerSpot = side.isPowerSpot,
            isSteelySpirit = side.isSteelySpirit,
            isSwitching = side.isSwitching,
        };
    }
}
