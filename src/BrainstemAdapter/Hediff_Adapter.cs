using Verse;

namespace BrainstemAdapter
{
    /// <summary>The game's own label of a level is a text of Royalty: without the DLC it shows as garbage.</summary>
    public class Hediff_Adapter : Hediff_Level
    {
        public override string Label => $"{def.label} ({"BrainstemAdapter_Level".Translate(level)})";
    }
}
