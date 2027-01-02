using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>
    /// 보스의 새 공격. 모두 예고를 먼저 그리고 같은 자리만 때린다. 예고 시간은 걸어서 벗어날 수 있어야 한다.
    /// </summary>
    public sealed partial class BossEnemy
    {
        private static Vector3 Aim(float angle) => Quaternion.Euler(0, angle, 0) * Vector3.forward;

        private float AngleToPlayer => Vector3.SignedAngle(Vector3.forward, CombatMath.FlatDirection(Game.Player.Position - Position, Facing), Vector3.up);

        /// <summary>한자리에서 베기만 하지 못하게 발밑을 터뜨린다. 피할 자리가 모자라면 미룬다.</summary>
        private void Press(float dt)
        {
            if (_stats.pressureInterval <= 0 || _calm || _shielded) return;
            _pressure -= dt * Pace;
            if (_pressure > 0 || Game.Horde.Crowded()) return;
            _pressure = _stats.pressureInterval;
            Game.Hazards.Add(Game.Telegraphs.Circle(Game.Player.Position, _stats.pressureRadius, _stats.pressureWindup), HazardStyle.Slam, _color, this);
        }

        /// <summary>돌면서 쏘는 탄. 탄 사이의 틈을 따라 같이 돌아야 한다. 2단계에서는 중간에 방향이 바뀐다.</summary>
        private IEnumerator<float> Spiral()
        {
            IEnumerator<float> rise = RiseToCenter();
            while (rise.MoveNext()) yield return rise.Current;
            int shots = _stats.spiralShots;
            int delay = Mathf.CeilToInt(_stats.volleyWindup / _stats.spiralInterval);
            float reach = Game.Arena.Radius + 2;
            float turn = Random.value < 0.5f ? -1 : 1;
            float start = AngleToPlayer + 180f / _stats.spiralArms;
            Vector3 center = Position;
            Vector3 Lane(int shot, int arm)
            {
                int half = shots / 2;
                int steps = _phaseTwo && shot > half ? half - (shot - half) : shot;
                return Aim(start + arm * 360f / _stats.spiralArms + turn * steps * _stats.spiralStep);
            }
            for (int i = 0; i < shots + delay; i++)
            {
                for (int arm = 0; arm < _stats.spiralArms; arm++)
                {
                    if (i < shots)
                    {
                        Vector3 next = Lane(i, arm);
                        Game.Telegraphs.Line(center + next * 1.4f, next, reach, ProjectileSystem.LaneWidth, delay * _stats.spiralInterval / Pace);
                    }
                    if (i < delay) continue;
                    Vector3 direction = Lane(i - delay, arm);
                    Game.Projectiles.Fire(center + direction * 1.4f, direction * _stats.orbSpeed, reach, this);
                }
                Game.Audio.Play(i < delay ? Sfx.Warn : Sfx.Shoot, 0.3f, 0.08f);
                yield return _stats.spiralInterval;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>섬 끝까지의 거리.</summary>
        private static float Rim(Vector3 from, Vector3 direction)
        {
            float along = Vector3.Dot(from, direction);
            float r = Game.Arena.Radius;
            return Mathf.Max(1, -along + Mathf.Sqrt(Mathf.Max(0, along * along - from.sqrMagnitude + r * r)));
        }

        /// <summary>부채꼴로 나간 칼날이 비어 있던 사이사이로 되돌아온다.</summary>
        private IEnumerator<float> Boomerang()
        {
            for (int w = 0; w < _stats.boomerangWaves + (_phaseTwo ? 1 : 0); w++)
            {
                _pose = Pose.Aim;
                _tracking = true;
                yield return 0.25f;
                _tracking = false;
                Vector3 center = Position;
                float middle = AngleToPlayer;
                int lanes = _stats.boomerangLanes;
                float longest = 0;
                for (int i = 0; i < lanes; i++)
                {
                    Vector3 d = Aim(middle + (i - (lanes - 1) * 0.5f) * _stats.boomerangAngle);
                    float reach = Rim(center, d);
                    longest = Mathf.Max(longest, reach);
                    Game.Telegraphs.Line(center + d, d, reach, ProjectileSystem.LaneWidth, _stats.boomerangWindup / Pace);
                }
                Game.Audio.Play(Sfx.Warn, 0.7f, 0.05f);
                yield return _stats.boomerangWindup;
                _pose = Pose.Slam;
                for (int i = 0; i < lanes; i++)
                {
                    Vector3 d = Aim(middle + (i - (lanes - 1) * 0.5f) * _stats.boomerangAngle);
                    Game.Projectiles.Fire(center + d, d * _stats.boomerangSpeed, Rim(center, d), this);
                }
                Game.Audio.Play(Sfx.EnemySwing, 1, 0.05f);
                yield return Mathf.Max(0.05f, longest / _stats.boomerangSpeed * Pace - _stats.boomerangWindup * 0.5f);
                for (int i = 0; i < lanes + 1; i++)
                {
                    Vector3 d = Aim(middle + (i - lanes * 0.5f) * _stats.boomerangAngle);
                    float reach = Rim(center, d);
                    Game.Telegraphs.Line(center + d * reach, -d, reach - 1, ProjectileSystem.LaneWidth, _stats.boomerangWindup / Pace);
                }
                Game.Audio.Play(Sfx.Warn, 0.5f, 0.05f);
                yield return _stats.boomerangWindup;
                for (int i = 0; i < lanes + 1; i++)
                {
                    Vector3 d = Aim(middle + (i - lanes * 0.5f) * _stats.boomerangAngle);
                    float reach = Rim(center, d);
                    Game.Projectiles.Fire(center + d * reach, -d * _stats.boomerangSpeed, reach - 1, this);
                }
                _pose = Pose.Cast;
                Game.Audio.Play(Sfx.EnemySwing, 0.8f, 0.05f);
                yield return 0.5f;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>섬 전체를 덮는 빛에 틈이 하나만 있다. 가로와 세로를 번갈아 덮는다.</summary>
        private IEnumerator<float> Curtain()
        {
            _calm = true;
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            float reach = Game.Arena.Radius + 1;
            float angle = Random.value * 90;
            Game.Audio.Play(Sfx.Roar, 0.5f, 0.1f);
            yield return 0.35f;
            for (int w = 0; w < _stats.curtainWaves + (_phaseTwo ? 2 : 0); w++)
            {
                Vector3 along = Aim(angle + w * 90), side = Vector3.Cross(Vector3.up, along);
                float me = Vector3.Dot(Game.Player.Position, side);
                float shift = me > 0 == Random.value < 0.7f ? -_stats.curtainShift : _stats.curtainShift;
                float edge = Game.Arena.Radius * 0.75f;
                if (Mathf.Abs(me + shift) > edge) shift = -shift;
                float gap = Mathf.Clamp(me + shift, -edge, edge);
                Strip(-reach, gap - _stats.curtainGap);
                Strip(gap + _stats.curtainGap, reach);
                Game.Audio.Play(Sfx.Warn, 0.9f, 0.04f);
                yield return _stats.curtainInterval;

                void Strip(float from, float to)
                {
                    if (to <= from) return;
                    Vector3 origin = side * ((from + to) / 2) - along * reach;
                    Game.Hazards.Add(Game.Telegraphs.Line(origin, along, reach * 2, (to - from) / 2, _stats.curtainWindup / Pace), HazardStyle.Curtain, _color, this);
                }
            }
            yield return Mathf.Max(0.05f, _stats.curtainWindup - _stats.curtainInterval + 0.2f);
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>작은 원 하나만 남기고 섬 전체가 터진다. 원을 따라 옮겨 다녀야 한다.</summary>
        private IEnumerator<float> SafeLight()
        {
            IEnumerator<float> rise = RiseToCenter();
            while (rise.MoveNext()) yield return rise.Current;
            _calm = true;
            float inside = Game.Arena.Radius - _stats.safeRadius;
            for (int w = 0; w < _stats.safeWaves + (_phaseTwo ? 1 : 0); w++)
            {
                Vector3 spot = Game.Player.Position;
                for (int i = 0; i < 12; i++)
                {
                    // 기둥에 막힌 자리나 섬 밖은 다시 고른다.
                    // 화면 아래쪽은 카메라에 덜 보여서 뒤로 멀리 두지 않는다.
                    Vector3 wish = Game.Player.Position + Aim(Random.Range(-115f, 115f)) * _stats.safeStep;
                    spot = wish;
                    if (wish.magnitude <= inside && !Game.Arena.Hits(wish, 1)) break;
                    spot = Game.Arena.Resolve(Game.Player.Position * 0.5f, 1);
                }
                float time = _stats.safeWindup / Pace;
                Game.Hazards.Add(Game.Telegraphs.Ring(spot, _stats.safeRadius, Game.Arena.Radius * 2, time), HazardStyle.Flood, _color, this);
                Game.Fx.Glow(spot, _stats.safeRadius * 2.4f, time, new Color(1, 0.86f, 0.5f, 0.7f));
                Game.Audio.Play(Sfx.Bell, 0.7f, 0.04f);
                yield return _stats.safeWindup + 0.25f;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>사라졌다가 플레이어 머리 위에서 나타나 벤다. 벤 자리에서 빛줄기가 뻗는다.</summary>
        private IEnumerator<float> Blink()
        {
            const int steps = 20;
            for (int n = 0; n < _stats.blinks + (_phaseTwo ? 2 : 0); n++)
            {
                Vector3 start = Position;
                Vector3 landing = Game.Arena.Resolve(Game.Player.Position, Radius);
                _tracking = false;
                _passing = true;
                _pose = Pose.Raise;
                Danger.Clear();
                Warn(Game.Telegraphs.Circle(landing, _stats.blinkRadius, _stats.blinkWindup / Pace));
                Game.Audio.Play(Sfx.Warn, 0.7f, 0.08f);
                Game.Fx.Dash(start, CombatMath.FlatDirection(landing - start, Facing));
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    if (t > 0.45f) Position = landing;
                    Model.SetDissolve(1.1f * Mathf.Clamp01(t < 0.45f ? t / 0.35f : (0.85f - t) / 0.35f));
                    yield return _stats.blinkWindup / steps;
                }
                Model.SetDissolve(0);
                _passing = false;
                _pose = Pose.Slam;
                HurtInDanger();
                Game.Fx.Slam(landing, _stats.blinkRadius, _color);
                Game.Camera.Shake(Game.Feel.slamShake);
                Game.Audio.Play(Sfx.Slam, 0.8f, 0.1f);
                float angle = AngleToPlayer;
                for (int i = 0; i < _stats.blinkRays; i++)
                {
                    Vector3 d = Aim(angle + i * 360f / _stats.blinkRays);
                    Game.Hazards.Add(Game.Telegraphs.Line(landing + d, d, Rim(landing, d), _stats.pinWidth, _stats.pinWindup / Pace), HazardStyle.Sweep, _color, this);
                }
                yield return 0.32f;
            }
            yield return 0.4f;
            IEnumerator<float> rest = Rest();
            while (rest.MoveNext()) yield return rest.Current;
        }

        /// <summary>땅에서 솟는 가시가 플레이어 쪽으로 꺾으며 쫓아온다. 급하게 방향을 바꾸면 지나친다.</summary>
        private IEnumerator<float> Chase()
        {
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            int heads = _stats.chaseHeads + (_phaseTwo ? 1 : 0);
            var places = new Vector3[heads];
            var angles = new float[heads];
            for (int h = 0; h < heads; h++)
            {
                places[h] = Position;
                angles[h] = AngleToPlayer + (h - (heads - 1) * 0.5f) * 70;
            }
            Game.Audio.Play(Sfx.Roar, 0.5f, 0.1f);
            yield return 0.3f;
            for (int i = 0; i < _stats.chaseSteps; i++)
            {
                for (int h = 0; h < heads; h++)
                {
                    Vector3 to = CombatMath.Flat(Game.Player.Position - places[h]);
                    float wish = Vector3.SignedAngle(Vector3.forward, CombatMath.FlatDirection(to, Vector3.forward), Vector3.up);
                    angles[h] = Mathf.MoveTowardsAngle(angles[h], wish, _stats.chaseTurn);
                    places[h] = Vector3.ClampMagnitude(places[h] + Aim(angles[h]) * _stats.chaseGap, Game.Arena.Radius);
                    Game.Hazards.Add(Game.Telegraphs.Circle(places[h], _stats.chaseRadius, _stats.chaseWindup / Pace), HazardStyle.Slam, _color, this);
                }
                yield return _stats.chaseInterval;
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>빛줄기가 바람개비처럼 돈다. 도는 쪽으로 같이 걸어야 한다. 2단계에서는 중간에 거꾸로 돈다.</summary>
        private IEnumerator<float> Pinwheel()
        {
            IEnumerator<float> rise = RiseToCenter();
            while (rise.MoveNext()) yield return rise.Current;
            float reach = Game.Arena.Radius;
            float turn = Random.value < 0.5f ? -1 : 1;
            float angle = AngleToPlayer + 180f / _stats.pinArms;
            for (int i = 0; i < _stats.pinSteps; i++)
            {
                for (int arm = 0; arm < _stats.pinArms; arm++)
                {
                    Vector3 d = Aim(angle + arm * 360f / _stats.pinArms);
                    Game.Hazards.Add(Game.Telegraphs.Line(Position + d * 0.8f, d, reach, _stats.pinWidth, _stats.pinWindup / Pace), HazardStyle.Sweep, _color, this);
                }
                if (_phaseTwo && i == _stats.pinSteps / 2) turn = -turn;
                angle += turn * _stats.pinStep;
                yield return _stats.pinInterval;
            }
            yield return _stats.pinWindup;
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }

        /// <summary>바닥이 바둑판처럼 번갈아 터진다. 방금 터진 칸으로 옮겨야 한다.</summary>
        private IEnumerator<float> Checker()
        {
            _calm = true;
            _pose = Pose.Cast;
            _tracking = false;
            Velocity = Vector3.zero;
            float gap = _stats.checkerSpacing;
            int half = Mathf.CeilToInt(Game.Arena.Radius / gap) + 1;
            var offset = new Vector3(Random.value * gap, 0, Random.value * gap);
            for (int b = 0; b < _stats.checkerBeats + (_phaseTwo ? 2 : 0); b++)
            {
                for (int x = -half; x <= half; x++)
                    for (int z = -half; z <= half; z++)
                    {
                        if (((x + z + b) & 1) != 0) continue;
                        Vector3 spot = offset + new Vector3(x * gap, 0, z * gap);
                        if (spot.magnitude > Game.Arena.Radius) continue;
                        Game.Hazards.Add(Game.Telegraphs.Circle(spot, _stats.checkerRadius, _stats.checkerWindup / Pace), HazardStyle.Tile, _color, this);
                    }
                Game.Audio.Play(Sfx.Toll, 0.7f, 0.03f);
                yield return _stats.checkerWindup;
                Game.Audio.Play(Sfx.Slam, 0.8f, 0.08f);
                Game.Camera.Shake(0.35f);
                yield return Mathf.Max(0.02f, _stats.checkerInterval - _stats.checkerWindup);
            }
            IEnumerator<float> end = Settle();
            while (end.MoveNext()) yield return end.Current;
        }
    }
}
