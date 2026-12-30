using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    public sealed class EnemySystem
    {
        private readonly List<Enemy> _corpses = new List<Enemy>();
        private const int SafeDirections = 16;
        private readonly Transform _root;
        private int _safeFrame = -1;
        private bool _crowded;

        public int Alive => Game.Enemies.Count;

        public EnemySystem(Transform parent)
        {
            _root = new GameObject("Enemies").transform;
            _root.SetParent(parent, false);
        }

        public Enemy Spawn(EnemyKind kind, Vector3 position)
        {
            EnemyDefinition data = Game.Config.Enemy(kind);
            Enemy enemy = kind switch
            {
                EnemyKind.Shade => new ShadeEnemy(data, position, _root),
                EnemyKind.Lancer => new LancerEnemy(data, position, _root),
                EnemyKind.Watcher => new WatcherEnemy(data, position, _root),
                EnemyKind.Brute => new BruteEnemy(data, position, _root),
                EnemyKind.Bomber => new BomberEnemy(data, position, _root),
                EnemyKind.Raven => new RavenEnemy(data, position, _root),
                EnemyKind.Splitter => new SplitterEnemy(data, position, _root),
                EnemyKind.Splitling => new SplitterEnemy(data, position, _root),
                EnemyKind.Guard => new GuardEnemy(data, position, _root),
                EnemyKind.Hexer => new HexerEnemy(data, position, _root),
                EnemyKind.Obelisk => new ObeliskEnemy(data, position, _root),
                _ => new BossEnemy(data, position, _root)
            };
            Game.Enemies.Add(enemy);
            return enemy;
        }

        /// <summary>예고가 겹쳐 걸어서 피할 자리가 모자란지. 예고가 있어도 피할 곳이 없으면 억울하다.</summary>
        private bool Crowded()
        {
            if (_safeFrame == Time.frameCount) return _crowded;
            _safeFrame = Time.frameCount;
            PlayerController player = Game.Player;
            float reach = Game.Config.player.moveSpeed * Game.Feel.safeWalk;
            int safe = 0;
            for (int i = 0; i < SafeDirections * 2; i++)
            {
                float a = i * Mathf.PI * 2 / SafeDirections;
                Vector3 step = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (i < SafeDirections ? reach * 0.5f : reach);
                if (Game.Telegraphs.Danger(Game.Arena.Resolve(player.Position + step, player.Radius), player.HurtRadius) <= 0) safe++;
            }
            _crowded = safe < SafeDirections * 2 * Game.Feel.safeShare;
            return _crowded;
        }

        /// <summary>한꺼번에 몰아치지 않도록 동시에 공격하는 적 수를 제한한다.</summary>
        public bool TryTakeTurn(Enemy enemy)
        {
            int busy = 0, same = 0;
            foreach (Enemy other in Game.Enemies)
            {
                if (!other.Attacking) continue;
                if (other.UsesAttackTurn) busy++;
                if (other.Data == enemy.Data) same++;
            }
            if (enemy.Data.maxTogether > 0 && same >= enemy.Data.maxTogether) return false;
            if (enemy.UsesAttackTurn && busy >= Game.Director.MaxAttackers) return false;
            return !Crowded();
        }

        public void Tick(float dt)
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                // 폭발이 여러 적을 한꺼번에 쓰러뜨리면 목록이 줄어든다.
                if (i < Game.Enemies.Count) Game.Enemies[i].Tick(dt);
            }
            for (int i = _corpses.Count - 1; i >= 0; i--)
            {
                _corpses[i].Tick(dt);
                if (!_corpses[i].Finished) continue;
                _corpses[i].Destroy();
                _corpses.RemoveAt(i);
            }
        }

        public void Bury(Enemy enemy)
        {
            Game.Enemies.Remove(enemy);
            _corpses.Add(enemy);
        }

        public void KillAll()
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                if (enemy.Health.Dead) continue;
                enemy.TakeHit(Hit.Spell(enemy.Health.Max * 2, Vector3.forward, 6));
                if (Game.Enemies.Contains(enemy)) Remove(enemy);
            }
        }

        private static void Remove(Enemy enemy)
        {
            enemy.Remove();
            enemy.Destroy();
            Game.Enemies.Remove(enemy);
        }

        public void Clear()
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--) Remove(Game.Enemies[i]);
            foreach (Enemy corpse in _corpses) corpse.Destroy();
            _corpses.Clear();
        }
    }
}
