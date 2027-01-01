using UnityEngine;

namespace Dawn.Tests
{
    /// <summary>
    /// 회피 없이 걷기만 해서 지금 보이는 예고를 모두 피할 길이 있는지 계산한다.
    /// 갈 수 있는 칸을 시간 순서로 넓혀 가며, 예고가 터지는 순간 그 안에 있는 칸을 지운다.
    /// </summary>
    public sealed class EscapeCheck
    {
        private const int Half = 12;
        private const int Size = Half * 2 + 1;
        private bool[] _now = new bool[Size * Size], _next = new bool[Size * Size];
        private readonly bool[] _floor = new bool[Size * Size];
        private readonly Vector3[] _place = new Vector3[Size * Size];
        private bool _couldWalkOut = true;

        /// <summary>예고가 새로 뜬 횟수.</summary>
        public int Warnings { get; private set; }
        /// <summary>새 예고 때문에 걸어서는 살 길이 없어진 횟수.</summary>
        public int Unfair { get; private set; }

        public void Look()
        {
            if (Game.Director.State != GameState.Fighting || !Game.Player.Alive)
            {
                _couldWalkOut = true;
                return;
            }
            bool fresh = false;
            foreach (Telegraph item in Game.Telegraphs.Items)
                if (item.Active && item.Time <= Time.deltaTime * 1.5f) fresh = true;
            if (Game.Telegraphs.Danger(Game.Player.Position, Game.Player.HurtRadius) <= 0)
            {
                if (fresh) Warnings++;
                _couldWalkOut = true;
                return;
            }
            bool can = CanWalkOut();
            if (fresh)
            {
                Warnings++;
                if (_couldWalkOut && !can) Unfair++;
            }
            _couldWalkOut = can;
        }

        private bool CanWalkOut()
        {
            const float cell = 0.5f;
            float tick = cell / Game.Config.player.moveSpeed;
            Vector3 center = Game.Player.Position;
            float last = 0;
            foreach (Telegraph item in Game.Telegraphs.Items)
                if (item.Active) last = Mathf.Max(last, item.Left);
            for (int i = 0; i < _place.Length; i++)
            {
                _place[i] = center + new Vector3(i % Size - Half, 0, i / Size - Half) * cell;
                _floor[i] = CombatMath.Flat(Game.Arena.Resolve(_place[i], Game.Player.Radius) - _place[i]).magnitude < 0.1f;
                _now[i] = false;
            }
            _now[Half * Size + Half] = true;
            BossEnemy body = null;
            foreach (Enemy enemy in Game.Enemies)
                if (enemy is BossEnemy boss && boss.TouchHurts) body = boss;
            for (float t = 0; t <= last + tick; t += tick)
            {
                bool any = false;
                for (int i = 0; i < _now.Length; i++)
                {
                    int x = i % Size, y = i / Size;
                    // 대각선은 두 걸음으로 친다. 실제보다 느리게 잡아 넉넉하게 판단하지 않는다.
                    bool here = _now[i] || x > 0 && _now[i - 1] || x < Size - 1 && _now[i + 1] || y > 0 && _now[i - Size] || y < Size - 1 && _now[i + Size];
                    if (here && !_floor[i] && i != Half * Size + Half) here = false;
                    if (here && body != null && i != Half * Size + Half && body.Touches(_place[i], Game.Player.HurtRadius)) here = false;
                    if (here)
                        foreach (Telegraph item in Game.Telegraphs.Items)
                            if (item.Active && item.Left > t - tick && item.Left <= t && item.Shape.Contains(_place[i], Game.Player.HurtRadius))
                            {
                                here = false;
                                break;
                            }
                    _next[i] = here;
                    any |= here;
                }
                (_now, _next) = (_next, _now);
                if (!any) return false;
            }
            return true;
        }
    }
}
