using ClimbingSim.Core;

namespace ClimbingSim.Game
{
    /// <summary>A fall in the words of the player: which limb did not hold, and why.</summary>
    public static class FallText
    {
        static readonly string[] LimbNames = { "lewa ręka", "prawa ręka", "lewa stopa", "prawa stopa" };

        public static string Describe(FallReport fall)
        {
            if (fall.Reason == FallReason.ShortJump) return "Skok był za krótki: ręce nie dosięgły chwytu.";
            if (fall.Reason == FallReason.OnPurpose) return "Ręce puściły na życzenie.";
            string who = fall.Limb.HasValue ? "Puściła " + LimbNames[(int)fall.Limb.Value] : "Ciało odpadło od ściany";
            return $"{who}: {Why(fall.Reason)}{(fall.Also.HasValue ? ", a do tego " + Why(fall.Also.Value) : "")}.";
        }

        static string Why(FallReason reason) => reason switch
        {
            FallReason.BadAngle => "chwyt trzyma w inną stronę",
            FallReason.Bent => "zgięte nogi i ręce nie uniosły ciała",
            FallReason.Tired => "zabrakło sił",
            FallReason.BadFeet => "stopy nie miały oparcia",
            FallReason.TooFast => "ruchy były za szybkie",
            FallReason.OffBalance => "biodra były w złym miejscu",
            FallReason.WeakHolds => "chwyt był za słaby na ten ciężar",
            _ => "żadna ręka nie trzymała ściany"
        };
    }
}
