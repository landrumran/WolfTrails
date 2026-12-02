namespace WolfTrails.Core;

public static class RewardCatalog
{
    public static readonly (string Region, string Badge, string Accessory)[] Rewards =
    {
        ("First Pawprints", "First Tracks", "Little scarf"),
        ("Home Clearing", "Home Row Hero", "Cozy hat"),
        ("Upper Forest", "Sky Watcher", "Brave badge"),
        ("Lower Trails", "Trail Walker", "Muddy boots"),
        ("Word Woodland", "Word Weaver", "Woven ribbon"),
        ("Capital Peaks", "Mountain Climber", "Warm mittens"),
        ("Number Ridge", "Number Napper", "Counting beads"),
        ("Symbol Summit", "Summit Star", "Shiny star cloak"),
    };

    public static (string Badge, string Accessory)? ForRegion(string region) =>
        Rewards.FirstOrDefault(r => r.Region == region) is var r && !string.IsNullOrEmpty(r.Badge) ? (r.Badge, r.Accessory) : null;
}
