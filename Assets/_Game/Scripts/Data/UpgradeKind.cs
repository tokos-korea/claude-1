namespace Dawn
{
    public enum UpgradeKind
    {
        Meteor, Frost, Storm, Vortex,
        Crescent, Thunder, Ember,
        Afterimage, Gale,
        Orbit, Swords, Shield,
        Inferno, Shatter, StormBlade,
        // 아래 16개의 순서는 그림 파일 Sigils2의 칸 순서와 같다.
        Ray, Whirl, Mark, Reflect,
        Counter, Flamestep, Echo, Noon,
        Sun, Phoenix, Stardust, Overcast,
        Execute, Whim, SwordStorm, Supernova,
        // 여기부터는 그림 파일에 칸이 없어 SigilPainter가 그린다.
        Reach, Edge
    }

    /// <summary>능력이 언제 나가는지. 카드에 적어 준다.</summary>
    public enum UpgradeSlot { Spell, Attack, Dash, Aura, Fusion, Burst, Passive }
}
