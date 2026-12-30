namespace Dawn
{
    /// <summary>공격을 이어 누르면 다음 타로 넘어가고, 늦으면 1타로 돌아간다.</summary>
    public sealed class ComboTracker
    {
        private readonly int _steps;
        private readonly float _window;
        private float _idle;
        private int _next;

        public ComboTracker(int steps, float window)
        {
            _steps = System.Math.Max(1, steps);
            _window = window;
        }

        public int Next => _next;

        public int Begin()
        {
            int step = _next;
            _next = (_next + 1) % _steps;
            _idle = 0;
            return step;
        }

        public void TickIdle(float dt)
        {
            _idle += dt;
            if (_idle > _window) _next = 0;
        }

        public void Reset()
        {
            _next = 0;
            _idle = 0;
        }
    }
}
