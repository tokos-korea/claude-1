using UnityEngine;

namespace Dawn
{
    /// <summary>
    /// 패링 뒤 보스에게 날아가는 검격. 닿을 때마다 가는 빛줄기가 남고, 한 박자 뒤에 한꺼번에 터진다.
    /// 플레이어가 다시 움직이는 동안에도 스스로 이어진다.
    /// </summary>
    public sealed class CounterSlash
    {
        private sealed class Wave
        {
            public GameObject Object;
            public Material Material;
            public Vector3 Position;
            public float Turn, Size;
            public bool Active, Last;
        }

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int CoreId = Shader.PropertyToID("_CoreColor");
        private static readonly Color Steel = new Color(0.55f, 0.85f, 1);

        private readonly PlayerStats _stats;
        private readonly Wave[] _waves;
        private readonly Mesh _mesh = MeshKit.SlashArc(150, 0.5f, 1);
        private readonly GameObject _root;
        private BossEnemy _boss;
        private Vector3 _direction;
        private float _finish;

        public bool Running { get; private set; }

        public CounterSlash(PlayerStats stats, Material source, Transform parent)
        {
            _stats = stats;
            _root = new GameObject("CounterSlash");
            _root.transform.SetParent(parent, false);
            _waves = new Wave[stats.parryCuts];
            for (int i = 0; i < _waves.Length; i++)
            {
                var wave = new Wave { Object = new GameObject("Wave"), Material = new Material(source) };
                wave.Object.transform.SetParent(_root.transform, false);
                wave.Object.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var renderer = wave.Object.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = wave.Material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                wave.Material.SetColor(ColorId, new Color(1.1f, 2.6f, 5));
                wave.Material.SetColor(CoreId, new Color(6, 7.4f, 9));
                // 궤적 셰이더에서 초승달이 가장 꽉 차 보이는 순간에 멈춰 둔다.
                wave.Material.SetFloat(ProgressId, 0.3f);
                wave.Object.SetActive(false);
                _waves[i] = wave;
            }
        }

        public void Launch(BossEnemy boss, Vector3 from, int index, bool last)
        {
            _boss = boss;
            Running = true;
            Wave wave = _waves[index];
            wave.Position = from;
            wave.Last = last;
            wave.Turn = last ? 0 : index % 2 == 0 ? 52 : -52;
            wave.Size = _stats.parryWaveSize * (last ? 1.35f : 1);
            wave.Active = true;
            Place(wave, CombatMath.FlatDirection(boss.Position - from, Vector3.forward));
            wave.Object.SetActive(true);
        }

        private static void Place(Wave wave, Vector3 direction)
        {
            Transform t = wave.Object.transform;
            t.SetPositionAndRotation(wave.Position - direction * (wave.Size * 0.8f), Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, wave.Turn));
            t.localScale = Vector3.one * wave.Size;
        }

        public void Tick(float dt)
        {
            if (!Running) return;
            foreach (Wave wave in _waves)
            {
                if (!wave.Active) continue;
                Vector3 to = CombatMath.Flat(_boss.Position - wave.Position);
                Vector3 direction = CombatMath.FlatDirection(to, _direction);
                float step = _stats.parryWaveSpeed * dt;
                wave.Position += direction * Mathf.Min(step, to.magnitude);
                Place(wave, direction);
                Game.Fx.Trail(wave.Position + Vector3.Cross(Vector3.up, direction) * (wave.Size * 0.6f), Steel * 0.6f, 0.45f, 0.16f);
                Game.Fx.Trail(wave.Position - Vector3.Cross(Vector3.up, direction) * (wave.Size * 0.6f), Steel * 0.6f, 0.45f, 0.16f);
                if (to.magnitude > step + _boss.Radius * 0.5f) continue;
                wave.Active = false;
                wave.Object.SetActive(false);
                _direction = direction;
                Land(wave);
            }
            if (_finish <= 0) return;
            _finish -= dt;
            if (_finish <= 0) Finish();
        }

        private float Damage => _stats.parryDamage + _boss.Health.Max * _stats.parryBossShare;

        private void Land(Wave wave)
        {
            Game.Fx.Cut(_boss.Center, wave.Turn * 0.7f + (wave.Last ? 4 : 0), _stats.parryLineLength, 0.16f, _stats.parryFinishDelay * 2.2f, Steel);
            if (_boss.Targetable)
            {
                _boss.TakeHit(Hit.Sword(Damage * (1 - _stats.parryFinishShare) / _waves.Length, _direction, 0, false));
                Game.Audio.Play(Sfx.Hit, 0.9f, 0.12f);
                Game.Time.HitStop(0.035f, Game.Feel.hitStopScale);
            }
            if (wave.Last) _finish = _stats.parryFinishDelay;
        }

        private void Finish()
        {
            Running = false;
            if (!_boss.Targetable) return;
            Vector3 center = _boss.Center;
            for (int i = 0; i < _stats.parryFinishLines; i++)
                Game.Fx.Cut(center + Random.insideUnitSphere * (_boss.Radius * 0.5f), i * 180f / _stats.parryFinishLines + Random.Range(-14f, 14f),
                    _stats.parryLineLength * Random.Range(1.1f, 1.7f), 0.3f, 0.3f, Steel);
            Game.Fx.Blast(CombatMath.Flat(_boss.Position), _stats.parryWaveSize, Steel);
            Game.Camera.Shake(Game.Feel.parryShake);
            Game.Camera.Punch(1.6f);
            Game.Camera.Kick(_direction, 1.6f);
            Game.Screen.Pulse(1.1f);
            Game.Ui.Flash(Game.Feel.parryFlash * 0.3f);
            Game.Audio.Play(Sfx.Sever, 1, 0.04f);
            Game.Director.OnPlayerHit(true);
            Game.Time.HitStop(Game.Feel.parryFinishStop, Game.Feel.hitStopScale);
            _boss.TakeHit(Hit.Sword(Damage * _stats.parryFinishShare, _direction, 0, true));
        }

        public void Clear()
        {
            Running = false;
            _finish = 0;
            foreach (Wave wave in _waves)
            {
                wave.Active = false;
                wave.Object.SetActive(false);
            }
        }

        public void Destroy()
        {
            foreach (Wave wave in _waves) Object.Destroy(wave.Material);
            Object.Destroy(_mesh);
            Object.Destroy(_root);
        }
    }
}
