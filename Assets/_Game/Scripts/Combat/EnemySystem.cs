using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    public sealed class EnemySystem
    {
        private readonly List<Enemy> _corpses = new List<Enemy>();
        private readonly Transform _root;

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
                _ => new BossEnemy(data, position, _root)
            };
            Game.Enemies.Add(enemy);
            return enemy;
        }

        /// <summary>한꺼번에 몰아치지 않도록 동시에 공격하는 적 수를 제한한다.</summary>
        public bool TryTakeTurn(Enemy enemy)
        {
            if (!enemy.UsesAttackTurn) return true;
            int busy = 0;
            foreach (Enemy other in Game.Enemies)
                if (other.Attacking && other.UsesAttackTurn) busy++;
            return busy < Game.Feel.maxAttackers;
        }

        public void Tick(float dt)
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--) Game.Enemies[i].Tick(dt);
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
                Enemy enemy = Game.Enemies[i];
                if (enemy.Health.Dead) continue;
                enemy.TakeHit(enemy.Health.Max * 2, Vector3.forward, 6, false);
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
