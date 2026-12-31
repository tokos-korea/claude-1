using UnityEngine;

namespace Dawn
{
    /// <summary>벤 탄이 빛으로 바뀌어 적에게 날아간다. count는 탄 하나에서 나오는 빛의 수다.</summary>
    public sealed class ReflectAbility : Ability
    {
        private static readonly Color Light = new Color(1, 0.86f, 0.45f);

        public ReflectAbility() : base(UpgradeKind.Reflect) { }

        public override void OnCut(int shots)
        {
            int count = Mathf.Min(shots * Level.count, Stats.reflectLimit);
            Vector3 from = Game.Player.Position + Game.Player.Facing * 1.4f;
            for (int i = 0; i < count; i++)
                Game.Magic.Bolts.Fire(from, Quaternion.Euler(0, (i - (count - 1) * 0.5f) * 18, 0) * Game.Player.Facing, Level.damage, Light);
            Game.Fx.Ring(from, 3, 0.25f, Light);
            Game.Audio.Play(Sfx.Block, 0.7f, 0.1f);
        }
    }
}
