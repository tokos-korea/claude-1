using System;
using UnityEngine;

namespace Dawn
{
    [Serializable]
    public sealed class SkyPalette
    {
        public Color top = Color.black;
        public Color horizon = Color.blue;
        public Color cloud = Color.gray;
        public Color cloudDeep = Color.black;
        public Color cloudCrest = Color.white;
        public Color fog = Color.gray;
        public Color light = Color.white;
        [Min(0)] public float lightIntensity = 1.5f;
        public Vector2 lightAngles = new Vector2(50, -35);
        public Color ambientSky = Color.gray;
        public Color ambientGround = Color.black;
        [ColorUsage(false, true)] public Color orb = Color.white;
        [Range(0.005f, 0.2f)] public float orbSize = 0.05f;
        [Range(0, 1)] public float eclipse;
        [Range(0, 1)] public float stars = 1;
        [Range(0, 1)] public float aurora = 0.6f;
        [ColorUsage(false, true), Tooltip("바닥 문양과 장식의 빛")] public Color accent = Color.cyan;
        public Color stone = Color.gray;
        public Color foliage = Color.green;
        [Range(-100, 100)] public float saturation;
        [Range(-2, 2)] public float exposure;
    }
}
